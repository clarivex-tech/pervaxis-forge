// Copyright © Clarivex Technologies. All rights reserved.

import { CfnParameter, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import { CfnSecurityGroup, CfnSecurityGroupIngress } from 'aws-cdk-lib/aws-ec2';
import { CfnDBInstance, CfnDBParameterGroup, CfnDBSubnetGroup } from 'aws-cdk-lib/aws-rds';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import { parseDatabaseCidrs, type OnboardingInputs } from '../config/inputs';
import { parameterPath, resourceName } from '../config/naming';
import { classifyData } from '../config/tags';
import { PublishedParameter } from '../constructs/published-parameter';

const DATABASE_PORT = 15432;

export interface DatabaseStackProps extends StackProps {
  readonly inputs: OnboardingInputs;
  readonly allowedSourceCidrs: readonly string[];
  readonly publicAccess?: boolean;
}

/** What the hosted BFF needs to connect (issue #372). The password stays in the RDS-managed secret. */
export interface DatabaseConnection {
  readonly endpoint: string;
  readonly port: string;
  readonly name: string;
  readonly secretArn: string;
}

export class DatabaseStack extends Stack {
  readonly connection: DatabaseConnection;

  constructor(scope: Construct, id: string, props: DatabaseStackProps) {
    if (props.inputs.environment !== 'dev') {
      throw new Error('Database is currently supported only in dev.');
    }
    super(scope, id, props);

    const vpc = new CfnParameter(this, 'VpcId', { type: 'AWS::EC2::VPC::Id' });
    const subnetA = new CfnParameter(this, 'PublicSubnetA', { type: 'AWS::EC2::Subnet::Id' });
    const subnetB = new CfnParameter(this, 'PublicSubnetB', { type: 'AWS::EC2::Subnet::Id' });
    const instanceClass = new CfnParameter(this, 'InstanceClass', {
      type: 'String',
      default: 'db.t4g.micro',
      allowedValues: ['db.t4g.micro'],
    });
    const securityGroup = new CfnSecurityGroup(this, 'DatabaseSecurityGroup', {
      groupDescription: 'Database access from explicitly allowed sources only.',
      vpcId: vpc.valueAsString,
      securityGroupEgress: [{ ipProtocol: 'tcp', fromPort: 1, toPort: 1, cidrIp: '127.0.0.1/32' }],
    });
    const cidrs = parseDatabaseCidrs(props.allowedSourceCidrs.join(','));
    cidrs.forEach((source, index) => {
      new CfnSecurityGroupIngress(this, `DatabaseIngress${index + 1}`, {
        groupId: securityGroup.attrGroupId,
        ipProtocol: 'tcp',
        fromPort: DATABASE_PORT,
        toPort: DATABASE_PORT,
        cidrIp: source,
      });
    });
    if (props.publicAccess) {
      const anyIpv4 = new CfnSecurityGroupIngress(this, 'DatabaseIngressAnyIpv4', {
        groupId: securityGroup.attrGroupId,
        description: 'PostgreSQL from the hosted BFF (TLS required, password in Secrets Manager)',
        ipProtocol: 'tcp',
        fromPort: DATABASE_PORT,
        toPort: DATABASE_PORT,
        cidrIp: '0.0.0.0/0',
      });
      NagSuppressions.addResourceSuppressions(anyIpv4, [{
        id: 'AwsSolutions-EC23',
        reason: 'The hosted BFF is a Lambda outside any VPC with no fixed address (no NAT, to keep cost minimal). TLS is '
          + 'forced and the password is RDS-managed in Secrets Manager; same choice as the Forge platform database (#372).',
      }]);
    }

    const subnets = new CfnDBSubnetGroup(this, 'DatabaseSubnets', {
      dbSubnetGroupDescription: 'Existing public subnets for the database.',
      subnetIds: [subnetA.valueAsString, subnetB.valueAsString],
    });
    const parameters = new CfnDBParameterGroup(this, 'DatabaseParameters', {
      description: 'Require TLS for PostgreSQL.',
      family: 'postgres16',
      parameters: { 'rds.force_ssl': '1' },
    });
    const databaseName = props.inputs.domain.replace(/-/g, '');
    const database = new CfnDBInstance(this, 'Database', {
      dbInstanceIdentifier: resourceName(props.inputs, 'db'),
      dbName: databaseName,
      engine: 'postgres',
      engineVersion: '16',
      dbInstanceClass: instanceClass.valueAsString,
      allocatedStorage: '20',
      maxAllocatedStorage: 50,
      storageType: 'gp3',
      storageEncrypted: true,
      port: String(DATABASE_PORT),
      masterUsername: 'forgeadmin',
      manageMasterUserPassword: true,
      publiclyAccessible: true,
      multiAz: false,
      dbSubnetGroupName: subnets.ref,
      dbParameterGroupName: parameters.ref,
      vpcSecurityGroups: [securityGroup.attrGroupId],
      backupRetentionPeriod: 7,
      deletionProtection: true,
      autoMinorVersionUpgrade: true,
      copyTagsToSnapshot: true,
    });
    database.applyRemovalPolicy(RemovalPolicy.SNAPSHOT);
    this.connection = {
      endpoint: database.attrEndpointAddress,
      port: database.attrEndpointPort,
      name: databaseName,
      secretArn: database.attrMasterUserSecretSecretArn,
    };
    classifyData(database);
    NagSuppressions.addResourceSuppressions(database, [{
      id: 'AwsSolutions-RDS3',
      reason: 'Owner approved a single-AZ database for development to limit cost.',
    }]);

    for (const [idName, segment, value, description] of [
      ['Endpoint', 'endpoint', database.attrEndpointAddress, 'PostgreSQL endpoint.'],
      ['Port', 'port', database.attrEndpointPort, 'PostgreSQL port.'],
      ['Name', 'name', databaseName, 'PostgreSQL database name.'],
      ['SecretArn', 'secret-arn', database.attrMasterUserSecretSecretArn, 'RDS-managed credential secret ARN.'],
    ] as const) {
      new PublishedParameter(this, idName, {
        path: parameterPath(props.inputs, 'db', segment),
        value,
        description,
      });
    }
  }
}
