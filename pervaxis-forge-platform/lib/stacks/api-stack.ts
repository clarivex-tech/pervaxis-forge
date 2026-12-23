import * as path from 'node:path';
import { CfnOutput, Duration, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import { CfnStage, HttpApi } from 'aws-cdk-lib/aws-apigatewayv2';
import { HttpLambdaIntegration } from 'aws-cdk-lib/aws-apigatewayv2-integrations';
import { PolicyStatement, Role, ServicePrincipal } from 'aws-cdk-lib/aws-iam';
import { Architecture, Code, Function, Runtime } from 'aws-cdk-lib/aws-lambda';
import { LogGroup, RetentionDays } from 'aws-cdk-lib/aws-logs';
import { Secret } from 'aws-cdk-lib/aws-secretsmanager';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import { StringParameter } from 'aws-cdk-lib/aws-ssm';
import { ACCOUNT_CREATION_PARAMETERS, ACCOUNT_CREATOR_ROLE_NAME, API, DATABASE, DOMAIN_READ_ROLE_NAME, IDENTITY, PLATFORM } from '../config';

export interface ApiStackProps extends StackProps {
  readonly databaseHost: string;
  readonly databaseSecretArn: string;
  /** The Launchpad URL, allowed by CORS. */
  readonly launchpadOrigin: string;
  /** The Launchpad's own domain (https://forge.pervaxis.io), allowed by CORS too. */
  readonly launchpadCustomOrigin: string;
  /** Issuer of the Forge user pool's tokens (Identity stack). */
  readonly issuer: string;
  /** The Launchpad app client: access tokens must carry this client_id. */
  readonly launchpadClientId: string;
}

/**
 * Forge API: a .NET 10 Lambda outside a VPC (F5) behind an HTTP API Gateway.
 * CDK owns the function's settings; the forge-deploy workflow uploads the code. The function starts with placeholder
 * code, and later `cdk deploy` runs do not replace the uploaded code because the placeholder never changes.
 */
export class ApiStack extends Stack {
  readonly function: Function;
  readonly apiUrl: string;
  readonly apiKey: Secret;

  constructor(scope: Construct, id: string, props: ApiStackProps) {
    super(scope, id, props);

    const apiKey = (this.apiKey = new Secret(this, 'ApiKey', {
      secretName: `${PLATFORM.prefix}/api-key`,
      description: 'Forge API key. JSON key Forge:Authentication:ApiKey.',
      generateSecretString: {
        secretStringTemplate: '{}',
        generateStringKey: 'Forge:Authentication:ApiKey',
        excludePunctuation: true,
        passwordLength: 48,
      },
    }));

    const pressInfraToken = new Secret(this, 'PressInfraGitHubToken', {
      secretName: `${PLATFORM.prefix}/press-infra-github-token`,
      description: 'GitHub token that starts press-infra-deploy runs (Actions read and write on pervaxis-forge). Set by hand.',
      // A placeholder: the real token is put in with the AWS CLI, never through code.
      generateSecretString: { passwordLength: 32, excludePunctuation: true },
    });

    const studioToken = new Secret(this, 'GitHubStudioToken', {
      secretName: `${PLATFORM.prefix}/github-studio-token`,
      description: `GitHub token that creates print repositories in ${API.githubOrganization} (Administration, Contents, Workflows). Set by hand.`,
      // A placeholder: the real token is put in with the AWS CLI, never through code.
      generateSecretString: { passwordLength: 32, excludePunctuation: true },
    });

    const logGroup = new LogGroup(this, 'ApiLogs', {
      logGroupName: `/aws/lambda/${API.functionName}`,
      retention: RetentionDays.ONE_WEEK,
      removalPolicy: RemovalPolicy.DESTROY,
    });

    const role = new Role(this, 'ApiRole', {
      roleName: `${API.functionName}-role`,
      assumedBy: new ServicePrincipal('lambda.amazonaws.com'),
      description: 'Forge API Lambda: write its logs, read its secrets, assume the Forge read role in domain accounts.',
    });
    logGroup.grantWrite(role);
    apiKey.grantRead(role);
    pressInfraToken.grantRead(role);
    studioToken.grantRead(role);
    role.addToPolicy(new PolicyStatement({
      actions: ['secretsmanager:GetSecretValue', 'secretsmanager:DescribeSecret'],
      resources: [props.databaseSecretArn],
    }));
    role.addToPolicy(new PolicyStatement({
      actions: ['sts:AssumeRole'],
      resources: [`arn:aws:iam::*:role/${DOMAIN_READ_ROLE_NAME}`],
    }));
    // Vertical Setup creates the vertical's AWS account (issue #393). The role's trust policy in the management account
    // names this API role, so only Forge can use it; the account ID is not known to this repository.
    role.addToPolicy(new PolicyStatement({
      actions: ['sts:AssumeRole'],
      resources: [`arn:aws:iam::*:role/${ACCOUNT_CREATOR_ROLE_NAME}`],
    }));

    this.function = new Function(this, 'Api', {
      functionName: API.functionName,
      description: 'Pervaxis Forge API',
      runtime: Runtime.DOTNET_10,
      architecture: Architecture.X86_64,
      handler: 'Pervaxis.Forge.Api',
      code: Code.fromAsset(path.join(__dirname, '..', '..', '..', 'lambda-placeholder')),
      memorySize: API.memoryMb,
      timeout: Duration.seconds(API.timeoutSeconds),
      role,
      logGroup,
      environment: {
        ASPNETCORE_ENVIRONMENT: 'Production',
        // Host and user only: the password comes from the RDS-managed secret (F7).
        ConnectionStrings__ForgeDb:
          `Host=${props.databaseHost};Port=${DATABASE.port};Database=${DATABASE.name};` +
          `Username=${DATABASE.masterUsername};SSL Mode=Require`,
        Database__CredentialsSecretId: props.databaseSecretArn,
        // Clears the dev key in appsettings.json (public repo), so only the Secrets Manager key is accepted.
        Forge__Authentication__ApiKey: '',
        Forge__Secrets__UseSecretsManager: 'true',
        Forge__Secrets__SecretId: apiKey.secretArn,
        // People sign in with Cognito and send their access token; agents and automation keep the API key (#441).
        Forge__Authentication__Scheme: 'Both',
        Forge__Oidc__Provider: 'Cognito',
        Forge__Oidc__Authority: props.issuer,
        Forge__Oidc__Audience: props.launchpadClientId,
        Forge__Oidc__AdminGroup: IDENTITY.adminGroup,
        Forge__Cors__AllowedOrigins__0: props.launchpadOrigin,
        Forge__Cors__AllowedOrigins__1: 'http://localhost:4200',
        Forge__Cors__AllowedOrigins__2: props.launchpadCustomOrigin,
        PressInfra__GitHub__TokenSecretId: pressInfraToken.secretArn,
        PressInfra__GitHub__Ref: API.pressInfraRef,
        // Print repositories (docs/FORGE_GITHUB_STUDIO_SPEC.md).
        Forge__GitHub__Organization: API.githubOrganization,
        Forge__GitHub__TokenSecretId: studioToken.secretArn,
        // Vertical account creation (issue #394); values come from SSM so they stay out of this repository.
        Forge__AccountCreation__RoleArn: StringParameter.valueForStringParameter(this, ACCOUNT_CREATION_PARAMETERS.roleArn),
        Forge__AccountEmail__LocalPart: StringParameter.valueForStringParameter(this, ACCOUNT_CREATION_PARAMETERS.emailLocalPart),
        Forge__AccountEmail__Domain: StringParameter.valueForStringParameter(this, ACCOUNT_CREATION_PARAMETERS.emailDomain),
        Forge__AccountCreation__VerticalsOuId: StringParameter.valueForStringParameter(this, ACCOUNT_CREATION_PARAMETERS.verticalsOuId),
      },
    });

    const api = new HttpApi(this, 'HttpApi', {
      apiName: `${PLATFORM.prefix}-api`,
      description: 'Pervaxis Forge API',
      defaultIntegration: new HttpLambdaIntegration('ApiIntegration', this.function),
    });

    const accessLogs = new LogGroup(this, 'ApiAccessLogs', {
      logGroupName: `/aws/apigateway/${PLATFORM.prefix}-api`,
      retention: RetentionDays.ONE_WEEK,
      removalPolicy: RemovalPolicy.DESTROY,
    });
    const stage = api.defaultStage!.node.defaultChild as CfnStage;
    stage.accessLogSettings = {
      destinationArn: accessLogs.logGroupArn,
      format: JSON.stringify({
        requestId: '$context.requestId',
        ip: '$context.identity.sourceIp',
        method: '$context.httpMethod',
        path: '$context.path',
        status: '$context.status',
        latencyMs: '$context.responseLatency',
      }),
    };
    stage.defaultRouteSettings = { throttlingRateLimit: 20, throttlingBurstLimit: 40 };

    this.apiUrl = api.apiEndpoint;
    new CfnOutput(this, 'ApiUrl', { value: `${api.apiEndpoint}/api/v1` });
    new CfnOutput(this, 'ApiFunctionName', { value: this.function.functionName });
    new CfnOutput(this, 'ApiKeySecretArn', { value: apiKey.secretArn });
    new CfnOutput(this, 'PressInfraTokenSecretArn', { value: pressInfraToken.secretArn });
    new CfnOutput(this, 'GitHubStudioTokenSecretArn', { value: studioToken.secretArn });

    NagSuppressions.addResourceSuppressions(role, [
      {
        id: 'AwsSolutions-IAM5',
        reason: `Forge reads domain accounts it does not know in advance; it may assume only the role named ${DOMAIN_READ_ROLE_NAME}.`,
        appliesTo: [`Resource::arn:aws:iam::*:role/${DOMAIN_READ_ROLE_NAME}`],
      },
      {
        id: 'AwsSolutions-IAM5',
        reason: `The management account ID is not stored in this public repository; Forge may assume only the role named ${ACCOUNT_CREATOR_ROLE_NAME}, whose trust policy names this API role.`,
        appliesTo: [`Resource::arn:aws:iam::*:role/${ACCOUNT_CREATOR_ROLE_NAME}`],
      },
    ], true);
    NagSuppressions.addResourceSuppressions([apiKey, pressInfraToken, studioToken], [
      { id: 'AwsSolutions-SMG4', reason: 'Rotated by hand: the API key is for agents and automation only, and the GitHub tokens are created in GitHub.' },
    ]);
    NagSuppressions.addResourceSuppressions(api, [
      { id: 'AwsSolutions-APIG4', reason: 'The Forge API authenticates every request itself: Cognito access tokens for people, API keys for automation.' },
    ], true);
  }
}
