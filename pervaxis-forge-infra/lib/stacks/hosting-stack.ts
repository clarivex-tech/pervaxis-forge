import * as path from 'node:path';
import { CfnOutput, Duration, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import {
  Distribution,
  HttpVersion,
  PriceClass,
  ResponseHeadersPolicy,
  ViewerProtocolPolicy,
} from 'aws-cdk-lib/aws-cloudfront';
import { S3BucketOrigin } from 'aws-cdk-lib/aws-cloudfront-origins';
import { OpenIdConnectProvider, PolicyStatement, Role, ServicePrincipal, WebIdentityPrincipal } from 'aws-cdk-lib/aws-iam';
import { Architecture, Code, Function, FunctionUrlAuthType, Runtime } from 'aws-cdk-lib/aws-lambda';
import { LogGroup, RetentionDays } from 'aws-cdk-lib/aws-logs';
import { BlockPublicAccess, Bucket, BucketEncryption, type IBucket } from 'aws-cdk-lib/aws-s3';
import type { ITable } from 'aws-cdk-lib/aws-dynamodb';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import type { OnboardingInputs } from '../config/inputs';
import { parameterPath, resourceName } from '../config/naming';
import { CHAT, ENVIRONMENT_SETTINGS, HOSTING } from '../config/settings';
import { BffMonitoring } from '../constructs/bff-monitoring';
import { PublishedParameter } from '../constructs/published-parameter';
import type { DatabaseConnection } from './database-stack';

/** The folder with the placeholder function code, replaced by the print's pipeline (issue #292). Runs from dist/. */
export const BFF_PLACEHOLDER_DIR = path.join(__dirname, '..', '..', '..', 'assets', 'bff-placeholder');

/** The GitHub repositories that deploy to this account: `<domain>-bff` and `<domain>-ui`. */
export function printRepositories(inputs: Pick<OnboardingInputs, 'domain'>): { bff: string; ui: string } {
  return {
    bff: `${HOSTING.githubOrganization}/${inputs.domain}-bff`,
    ui: `${HOSTING.githubOrganization}/${inputs.domain}-ui`,
  };
}

/**
 * The OIDC subjects a print repository's deploy job may present. GitHub gives repositories created after its
 * change the immutable form `repo:<org>@<org-id>/<repo>@<repo-id>`, older ones `repo:<org>/<repo>`. The organization ID
 * is pinned; the repository ID is only known after Forge creates the repository, so it is a wildcard.
 */
export function trustedSubjects(repository: string, environment: string): string[] {
  const name = repository.slice(repository.indexOf('/') + 1);
  return [
    `repo:${repository}:environment:${environment}`,
    `repo:${HOSTING.githubOrganization}@${HOSTING.githubOrganizationId}/${name}@*:environment:${environment}`,
  ];
}

/**
 * The BFF's settings (issue #372). Production mode, CORS for the hosted UI, and, with a database, the connection
 * (no password: the BFF reads it from the RDS-managed secret) and startup migrations, which the BFF owns.
 * API-key sign-in and telemetry export are off: the hosted BFF signs users in with Cognito and has no collector.
 * The BFF's own CloudWatch sink is off: Lambda already sends its output to the function's log group, and the sink
 * would need extra log permissions and store every event twice (#412).
 * Chat runs on the one model Press Infra grants (#428).
 */
export function bffEnvironment(uiUrl: string, props: Pick<HostingStackProps, 'usageTable' | 'database'>): Record<string, string> {
  const environment: Record<string, string> = {
    ASPNETCORE_ENVIRONMENT: 'Production',
    Forge__Cors__AllowedOrigins__0: uiUrl,
    Forge__Secrets__UseSecretsManager: 'false',
    OpenTelemetry__Enabled: 'false',
    Serilog__CloudWatch__Enabled: 'false',
    Chat__ModelId: CHAT.modelId,
  };
  if (props.usageTable) {
    environment['Usage__TableName'] = props.usageTable.tableName;
  }
  if (props.database) {
    const { endpoint, port, name, secretArn } = props.database;
    environment['ConnectionStrings__Default'] = `Host=${endpoint};Port=${port};Database=${name};SSL Mode=Require`;
    environment['Forge__Database__SecretId'] = secretArn;
    environment['Forge__Database__MigrateOnStartup'] = 'true';
  }
  return environment;
}

export interface HostingStackProps extends StackProps {
  readonly inputs: OnboardingInputs;
  /** The chat usage table the BFF meters tenant usage in (Chat stack). */
  readonly usageTable?: ITable;
  /** The dev database the BFF connects to (Database stack), when it is deployed. */
  readonly database?: DatabaseConnection;
}

/**
 * Hosting (issue #291): where a print runs. The UI is a private S3 bucket behind CloudFront; the BFF is a Lambda
 * function with a Function URL that only accepts browser calls from the UI address. Two deploy roles let the print's
 * GitHub Actions deploy, each limited to one repository, one GitHub environment and the resources it updates.
 * Every address a pipeline or Cognito needs is published to SSM.
 */
export class HostingStack extends Stack {
  readonly uiBucket: Bucket;
  readonly distribution: Distribution;
  readonly bffFunction: Function;
  readonly bffUrl: string;
  /** `https://<id>.cloudfront.net`, no trailing slash. */
  readonly uiUrl: string;
  readonly bffDeployRole: Role;
  readonly uiDeployRole: Role;

  constructor(scope: Construct, id: string, props: HostingStackProps) {
    const { inputs } = props;
    const settings = ENVIRONMENT_SETTINGS[inputs.environment];
    super(scope, id, {
      ...props,
      description: `Press Infra hosting for ${inputs.domain} (${inputs.environment}).`,
      terminationProtection: settings.stackTerminationProtection,
    });

    // UI: only build output, so it is not a data resource. Retained anyway so deleting the stack never fails on a
    // bucket that still has files. The name is generated because bucket names are global.
    this.uiBucket = new Bucket(this, 'UiBucket', {
      blockPublicAccess: BlockPublicAccess.BLOCK_ALL,
      encryption: BucketEncryption.S3_MANAGED,
      enforceSSL: true,
      removalPolicy: RemovalPolicy.RETAIN,
    });
    this.distribution = new Distribution(this, 'UiDistribution', {
      comment: `${resourceName(inputs, 'ui')}`,
      defaultRootObject: 'index.html',
      defaultBehavior: {
        origin: S3BucketOrigin.withOriginAccessControl(this.uiBucket as IBucket),
        viewerProtocolPolicy: ViewerProtocolPolicy.REDIRECT_TO_HTTPS,
        responseHeadersPolicy: ResponseHeadersPolicy.SECURITY_HEADERS,
        compress: true,
      },
      // Angular routes are client-side: a deep link is served the app and the router takes over.
      errorResponses: [403, 404].map((httpStatus) => ({
        httpStatus,
        responseHttpStatus: 200,
        responsePagePath: '/index.html',
        ttl: Duration.seconds(10),
      })),
      httpVersion: HttpVersion.HTTP2_AND_3,
      priceClass: PriceClass.PRICE_CLASS_100,
    });
    this.uiUrl = `https://${this.distribution.distributionDomainName}`;

    // BFF: no VPC and no network setup. Press Infra owns its runtime configuration (handler, settings, access); the
    // print's pipeline uploads only the code (issue #372). Until the first deploy the code is a placeholder.
    const bffName = resourceName(inputs, 'bff');
    const bffLogs = new LogGroup(this, 'BffLogs', {
      logGroupName: `/aws/lambda/${bffName}`,
      retention: RetentionDays.ONE_MONTH,
      removalPolicy: RemovalPolicy.DESTROY,
    });
    const bffRole = new Role(this, 'BffRole', {
      assumedBy: new ServicePrincipal('lambda.amazonaws.com'),
      description: 'The BFF function: its own logs, the usage table, the database credential and the chat model.',
    });
    bffLogs.grantWrite(bffRole);
    props.usageTable?.grantReadWriteData(bffRole);
    // Chat (#428): the inference profile, and the foundation model in each region it routes to, only through it.
    const inferenceProfileArn = `arn:${this.partition}:bedrock:${this.region}:${this.account}:inference-profile/${CHAT.modelId}`;
    bffRole.addToPolicy(new PolicyStatement({
      actions: ['bedrock:InvokeModel'],
      resources: [inferenceProfileArn],
    }));
    bffRole.addToPolicy(new PolicyStatement({
      actions: ['bedrock:InvokeModel'],
      resources: CHAT.modelRegions.map((region) => `arn:${this.partition}:bedrock:${region}::foundation-model/${CHAT.foundationModelId}`),
      conditions: { StringEquals: { 'bedrock:InferenceProfileArn': inferenceProfileArn } },
    }));
    if (props.database) {
      bffRole.addToPolicy(new PolicyStatement({
        actions: ['secretsmanager:GetSecretValue', 'secretsmanager:DescribeSecret'],
        resources: [props.database.secretArn],
      }));
    }
    this.bffFunction = new Function(this, 'Bff', {
      functionName: bffName,
      description: 'The vertical BFF. Press Infra sets its runtime configuration; its pipeline uploads the code.',
      runtime: Runtime.DOTNET_10,
      architecture: Architecture.ARM_64,
      handler: HOSTING.bffHandler,
      environment: bffEnvironment(this.uiUrl, props),
      code: Code.fromAsset(BFF_PLACEHOLDER_DIR),
      memorySize: HOSTING.bffMemoryMb,
      timeout: Duration.seconds(HOSTING.bffTimeoutSeconds),
      role: bffRole,
      logGroup: bffLogs,
    });
    // Public address: the BFF validates the Cognito token itself. The BFF also owns CORS (Forge__Cors__AllowedOrigins__0,
    // the UI address) and answers preflights; CORS here too would add a second Access-Control-Allow-Origin header,
    // which browsers reject.
    const url = this.bffFunction.addFunctionUrl({
      authType: FunctionUrlAuthType.NONE,
    });
    this.bffUrl = url.url;
    new BffMonitoring(this, 'BffMonitoring', {
      name: `${inputs.domain}-${inputs.environment}`,
      bffFunction: this.bffFunction,
      bffLogs,
      ownerEmail: inputs.owner,
    });

    // Deploy roles (GitHub OIDC). The provider is created once per account by the account bootstrap.
    const provider = OpenIdConnectProvider.fromOpenIdConnectProviderArn(
      this,
      'GitHubOidcProvider',
      `arn:${this.partition}:iam::${this.account}:oidc-provider/token.actions.githubusercontent.com`,
    );
    const repositories = printRepositories(inputs);
    const githubRole = (idName: string, roleName: string, repository: string, description: string) =>
      new Role(this, idName, {
        roleName,
        description,
        maxSessionDuration: Duration.hours(1),
        assumedBy: new WebIdentityPrincipal(provider.openIdConnectProviderArn, {
          StringEquals: { 'token.actions.githubusercontent.com:aud': 'sts.amazonaws.com' },
          StringLike: { 'token.actions.githubusercontent.com:sub': trustedSubjects(repository, inputs.environment) },
        }),
      });

    this.bffDeployRole = githubRole('BffDeployRole', resourceName(inputs, 'bff-deploy'), repositories.bff,
      `GitHub Actions of ${repositories.bff} (environment ${inputs.environment}): updates the BFF function only.`);
    this.bffDeployRole.addToPolicy(new PolicyStatement({
      actions: [
        'lambda:GetFunction',
        'lambda:GetFunctionConfiguration',
        'lambda:UpdateFunctionCode',
        'lambda:UpdateFunctionConfiguration',
        'lambda:PublishVersion',
      ],
      resources: [this.bffFunction.functionArn],
    }));

    this.uiDeployRole = githubRole('UiDeployRole', resourceName(inputs, 'ui-deploy'), repositories.ui,
      `GitHub Actions of ${repositories.ui} (environment ${inputs.environment}): publishes the UI files only.`);
    this.uiDeployRole.addToPolicy(new PolicyStatement({
      actions: ['s3:ListBucket'],
      resources: [this.uiBucket.bucketArn],
    }));
    this.uiDeployRole.addToPolicy(new PolicyStatement({
      actions: ['s3:PutObject', 's3:DeleteObject', 's3:GetObject'],
      resources: [this.uiBucket.arnForObjects('*')],
    }));
    this.uiDeployRole.addToPolicy(new PolicyStatement({
      actions: ['cloudfront:CreateInvalidation', 'cloudfront:GetInvalidation'],
      resources: [`arn:${this.partition}:cloudfront::${this.account}:distribution/${this.distribution.distributionId}`],
    }));

    // The pipelines read the values Press Infra publishes for this domain and environment (names, addresses, ARNs).
    for (const role of [this.bffDeployRole, this.uiDeployRole]) {
      role.addToPolicy(new PolicyStatement({
        actions: ['ssm:GetParameter', 'ssm:GetParameters'],
        resources: [`arn:${this.partition}:ssm:${this.region}:${this.account}:parameter${parameterPath(inputs, '*')}`],
      }));
    }
    // Published values (R7). Names, addresses and ARNs only.
    const publish = (idName: string, segments: string[], value: string, description: string) =>
      new PublishedParameter(this, idName, { path: parameterPath(inputs, ...segments), value, description });
    publish('UiUrlParameter', ['hosting', 'ui-url'], this.uiUrl, 'Address of the hosted UI (CloudFront).');
    publish('UiBucketParameter', ['hosting', 'ui-bucket'], this.uiBucket.bucketName, 'S3 bucket the UI files are published to.');
    publish('UiDistributionParameter', ['hosting', 'ui-distribution-id'], this.distribution.distributionId, 'CloudFront distribution ID, for cache invalidation.');
    publish('BffUrlParameter', ['hosting', 'bff-url'], this.bffUrl, 'Address of the hosted BFF (Lambda Function URL).');
    publish('BffFunctionParameter', ['hosting', 'bff-function-name'], this.bffFunction.functionName, 'Name of the BFF Lambda function.');
    publish('BffDeployRoleParameter', ['hosting', 'bff-deploy-role-arn'], this.bffDeployRole.roleArn, `Role the ${repositories.bff} pipeline assumes.`);
    publish('UiDeployRoleParameter', ['hosting', 'ui-deploy-role-arn'], this.uiDeployRole.roleArn, `Role the ${repositories.ui} pipeline assumes.`);

    new CfnOutput(this, 'UiUrlOutput', { value: this.uiUrl });
    new CfnOutput(this, 'BffUrlOutput', { value: this.bffUrl });

    NagSuppressions.addResourceSuppressions(this.uiBucket, [
      { id: 'AwsSolutions-S1', reason: 'Server access logs are not kept, to keep cost at the minimum; the bucket holds only public build output.' },
    ], true);
    NagSuppressions.addResourceSuppressions(this.distribution, [
      { id: 'AwsSolutions-CFR1', reason: 'No geo restriction: the audience is not limited to a region.' },
      { id: 'AwsSolutions-CFR2', reason: 'WAF is paid per month; left off to keep cost at the minimum. The UI is static files.' },
      { id: 'AwsSolutions-CFR3', reason: 'Access logging is left off to keep cost at the minimum.' },
      { id: 'AwsSolutions-CFR4', reason: 'The default CloudFront certificate cannot enforce a TLS minimum; a custom domain certificate will.' },
    ], true);
    NagSuppressions.addResourceSuppressions(this.bffDeployRole, [
      { id: 'AwsSolutions-IAM5', reason: 'The pipeline reads the values published for its own domain and environment (/pervaxis/<domain>/<env>/*), read-only.' },
    ], true);
    NagSuppressions.addResourceSuppressions(bffRole, [
      { id: 'AwsSolutions-IAM5', reason: "Log stream names are not known in advance (access is limited to the function's own log group); the usage table grant covers its own indexes only." },
    ], true);
    NagSuppressions.addResourceSuppressions(this.uiDeployRole, [
      { id: 'AwsSolutions-IAM5', reason: 'The pipeline must write any file in the one UI bucket and read the values published for its own domain and environment; the bucket and distribution are named exactly.' },
    ], true);
  }
}
