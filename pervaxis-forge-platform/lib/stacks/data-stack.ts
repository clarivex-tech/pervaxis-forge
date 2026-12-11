import { CfnOutput, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import { Peer, Port, SecurityGroup, SubnetType, Vpc } from 'aws-cdk-lib/aws-ec2';
import { CfnDBInstance, CfnDBParameterGroup, CfnDBSubnetGroup } from 'aws-cdk-lib/aws-rds';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import { DATABASE, PLATFORM, classifyData } from '../config';

/**
 * Network and database for Forge (plan F2–F4, F7).
 * - A VPC with public subnets only and no NAT: the database is reachable from the internet until Forge earns revenue.
 * - PostgreSQL on db.t4g.micro, single zone, no backups, deletion protection on, TLS required.
 * - RDS creates and rotates the master password in Secrets Manager; Forge reads it at startup.
 */
export class DataStack extends Stack {
  readonly databaseHost: string;
  readonly databaseSecretArn: string;

  constructor(scope: Construct, id: string, props: StackProps) {
    super(scope, id, props);

    const vpc = new Vpc(this, 'Vpc', {
      vpcName: `${PLATFORM.prefix}-vpc`,
      // Named, so synthesis never needs an AWS lookup.
      availabilityZones: [`${PLATFORM.region}a`, `${PLATFORM.region}b`],
      natGateways: 0,
      subnetConfiguration: [{ name: 'public', subnetType: SubnetType.PUBLIC, cidrMask: 24 }],
      // Avoids a custom-resource Lambda; nothing uses the default security group.
      restrictDefaultSecurityGroup: false,
    });

    const securityGroup = new SecurityGroup(this, 'DatabaseSecurityGroup', {
      vpc,
      securityGroupName: `${PLATFORM.prefix}-db`,
      description: 'PostgreSQL for Forge. Open to the internet by decision F4; TLS and a rotated password protect it.',
      allowAllOutbound: false,
    });
    // The Forge Lambda runs outside a VPC (F5), so its addresses are not known in advance.
    securityGroup.addIngressRule(Peer.anyIpv4(), Port.tcp(DATABASE.port), 'PostgreSQL (TLS required)');

    const subnetGroup = new CfnDBSubnetGroup(this, 'DatabaseSubnets', {
      dbSubnetGroupName: `${PLATFORM.prefix}-db`,
      dbSubnetGroupDescription: 'Public subnets for the Forge database',
      subnetIds: vpc.publicSubnets.map((subnet) => subnet.subnetId),
    });

    const parameters = new CfnDBParameterGroup(this, 'DatabaseParameters', {
      dbParameterGroupName: `${PLATFORM.prefix}-db`,
      family: DATABASE.parameterGroupFamily,
      description: 'Forge database settings',
      parameters: { 'rds.force_ssl': '1', log_connections: '1' },
    });

    const database = new CfnDBInstance(this, 'Database', {
      dbInstanceIdentifier: DATABASE.identifier,
      dbName: DATABASE.name,
      engine: 'postgres',
      engineVersion: DATABASE.engineVersion,
      dbInstanceClass: DATABASE.instanceClass,
      allocatedStorage: String(DATABASE.storageGb),
      storageType: 'gp3',
      storageEncrypted: true,
      port: String(DATABASE.port),
      masterUsername: DATABASE.masterUsername,
      // RDS keeps the password in Secrets Manager and rotates it every 7 days (F7).
      manageMasterUserPassword: true,
      enableIamDatabaseAuthentication: true,
      publiclyAccessible: true,
      multiAz: false,
      dbSubnetGroupName: subnetGroup.ref,
      dbParameterGroupName: parameters.ref,
      vpcSecurityGroups: [securityGroup.securityGroupId],
      // No backups and no snapshots (F3).
      backupRetentionPeriod: 0,
      deletionProtection: true,
      autoMinorVersionUpgrade: true,
      copyTagsToSnapshot: true,
    });
    // Stack deletion leaves the database in place (no snapshot is taken, because backups are off).
    database.applyRemovalPolicy(RemovalPolicy.RETAIN);
    classifyData(database);

    this.databaseHost = database.attrEndpointAddress;
    this.databaseSecretArn = database.attrMasterUserSecretSecretArn;

    new CfnOutput(this, 'DatabaseHost', { value: this.databaseHost });
    new CfnOutput(this, 'DatabaseSecretArn', { value: this.databaseSecretArn });

    NagSuppressions.addResourceSuppressions(vpc, [
      { id: 'AwsSolutions-VPC7', reason: 'Flow logs are left off to keep cost at the minimum (plan F2).' },
    ]);
    NagSuppressions.addResourceSuppressions(securityGroup, [
      { id: 'AwsSolutions-EC23', reason: 'Decision F4: the database is reachable from the internet until Forge earns revenue; TLS and a rotated password protect it.' },
    ]);
    NagSuppressions.addResourceSuppressions(database, [
      { id: 'AwsSolutions-RDS3', reason: 'Decision F2: single zone to keep cost at the minimum.' },
      { id: 'AwsSolutions-RDS11', reason: 'The default port is kept; access is controlled by TLS and the rotated password.' },
      { id: 'AwsSolutions-RDS13', reason: 'Decision F3: no backups or snapshots.' },
    ]);
  }
}
