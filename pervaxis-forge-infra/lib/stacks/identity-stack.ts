import { createHash } from 'node:crypto';
import * as path from 'node:path';
import { CfnOutput, CustomResource, Duration, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import {
  AccountRecovery,
  CfnUserPoolGroup,
  ClientAttributes,
  FeaturePlan,
  LambdaVersion,
  Mfa,
  OAuthScope,
  StringAttribute,
  UserPool,
  UserPoolClient,
  UserPoolClientIdentityProvider,
  UserPoolDomain,
  UserPoolOperation,
} from 'aws-cdk-lib/aws-cognito';
import { PolicyStatement, Role, ServicePrincipal } from 'aws-cdk-lib/aws-iam';
import { Architecture, Code, Function, Runtime } from 'aws-cdk-lib/aws-lambda';
import { LogGroup, RetentionDays } from 'aws-cdk-lib/aws-logs';
import { Secret } from 'aws-cdk-lib/aws-secretsmanager';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import type { OnboardingInputs } from '../config/inputs';
import { parameterPath, resourceName } from '../config/naming';
import { ENVIRONMENT_SETTINGS, IDENTITY } from '../config/settings';
import { classifyData } from '../config/tags';
import { PublishedParameter } from '../constructs/published-parameter';

/** The one copy of the pre-token handler, shared with the Token Enrichment print (spec R4.2.3, D3). */
export const TOKEN_HANDLER_DIR = path.join(__dirname, '..', '..', '..', '..', 'pervaxis-cognito-token-generation', 'handler');

// Fixed namespace for platform tenant IDs, so the same domain, environment and account always get the same ID.
const PLATFORM_TENANT_NAMESPACE = Buffer.from('7a1c4e2f9b3d4c6e8f0a1b2c3d4e5f60', 'hex');

/**
 * The platform tenant: the tenant the PlatformAdmin belongs to. A UUID v5 derived from the account, domain and
 * environment, so it is stable across deploys without stored state, never all zeros, and published to SSM.
 */
export function platformTenantId(inputs: Pick<OnboardingInputs, 'account' | 'domain' | 'environment'>): string {
  const hash = createHash('sha1')
    .update(PLATFORM_TENANT_NAMESPACE)
    .update(`${inputs.account}:${inputs.domain}:${inputs.environment}:platform`)
    .digest();
  const bytes = Buffer.from(hash.subarray(0, 16));
  bytes[6] = (bytes[6]! & 0x0f) | 0x50;
  bytes[8] = (bytes[8]! & 0x3f) | 0x80;
  const hex = bytes.toString('hex');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
}

/** `pervaxis-<domain>-<env>`: the Cognito hosted login prefix. Cognito reserves the words aws, amazon and cognito. */
export function hostedLoginPrefix(inputs: Pick<OnboardingInputs, 'domain' | 'environment'>): string {
  const prefix = `pervaxis-${inputs.domain}-${inputs.environment}`;
  if (/aws|amazon|cognito/.test(prefix)) {
    throw new Error(`The hosted login prefix "${prefix}" contains a word Cognito reserves (aws, amazon, cognito).`);
  }
  return prefix;
}

// Runs once when the stack is created (and again only if its inputs change): creates the PlatformAdmin with a
// verified email and the platform tenant, without sending any email. The password comes from Secrets Manager and is
// never logged or returned.
const PLATFORM_ADMIN_SETUP = `
import json
import boto3
import cfnresponse

idp = boto3.client("cognito-idp")
secrets = boto3.client("secretsmanager")

def handler(event, context):
    physical_id = event.get("PhysicalResourceId") or "platform-admin"
    try:
        if event["RequestType"] in ("Create", "Update"):
            p = event["ResourceProperties"]
            pool, email = p["UserPoolId"], p["Email"]
            attributes = [{"Name": "email", "Value": email},
                          {"Name": "email_verified", "Value": "true"},
                          {"Name": "custom:tenant_id", "Value": p["TenantId"]}]
            try:
                idp.admin_get_user(UserPoolId=pool, Username=email)
                idp.admin_update_user_attributes(UserPoolId=pool, Username=email, UserAttributes=attributes)
            except idp.exceptions.UserNotFoundException:
                password = json.loads(secrets.get_secret_value(SecretId=p["SecretArn"])["SecretString"])["password"]
                idp.admin_create_user(UserPoolId=pool, Username=email, UserAttributes=attributes,
                                      TemporaryPassword=password, MessageAction="SUPPRESS")
            idp.admin_add_user_to_group(UserPoolId=pool, Username=email, GroupName=p["Group"])
        cfnresponse.send(event, context, cfnresponse.SUCCESS, {}, physical_id)
    except Exception as error:
        print("Platform admin setup failed: " + type(error).__name__)
        cfnresponse.send(event, context, cfnresponse.FAILED, {}, physical_id, reason=type(error).__name__)
`;

export interface IdentityStackProps extends StackProps {
  readonly inputs: OnboardingInputs;
  /** The hosted UI address (https, no trailing slash) from the Hosting stack: a login return address. */
  readonly uiUrl: string;
}

/**
 * Identity (spec R4.2): the Cognito user pool, the pre-token Lambda that adds `tenant_id` (attached as the V2
 * trigger), the PlatformAdmin / TenantAdmin / TenantUser groups, the first PlatformAdmin, the hosted login and the UI app
 * client. Every ID a print needs is published to SSM.
 */
export class IdentityStack extends Stack {
  readonly userPool: UserPool;
  readonly uiClient: UserPoolClient;
  readonly domain: UserPoolDomain;
  readonly tokenFunction: Function;
  readonly platformTenantId: string;

  constructor(scope: Construct, id: string, props: IdentityStackProps) {
    const { inputs } = props;
    const settings = ENVIRONMENT_SETTINGS[inputs.environment];
    super(scope, id, {
      ...props,
      description: `Press Infra identity for ${inputs.domain} (${inputs.environment}).`,
      terminationProtection: settings.stackTerminationProtection,
    });

    // Pre-token Lambda (R4.2.3): reads only the user's attributes, no network or database, writes only its logs.
    const tokenFunctionName = resourceName(inputs, 'token-enrichment');
    const tokenLogs = new LogGroup(this, 'TokenEnrichmentLogs', {
      logGroupName: `/aws/lambda/${tokenFunctionName}`,
      retention: RetentionDays.ONE_MONTH,
      removalPolicy: RemovalPolicy.DESTROY,
    });
    const tokenRole = new Role(this, 'TokenEnrichmentRole', {
      assumedBy: new ServicePrincipal('lambda.amazonaws.com'),
      description: 'Pre-token Lambda: writes its own logs only.',
    });
    tokenLogs.grantWrite(tokenRole);
    this.tokenFunction = new Function(this, 'TokenEnrichment', {
      functionName: tokenFunctionName,
      description: 'Adds the tenant_id claim from custom:tenant_id to access tokens.',
      runtime: Runtime.PYTHON_3_15,
      architecture: Architecture.ARM_64,
      handler: 'index.handler',
      code: Code.fromAsset(TOKEN_HANDLER_DIR),
      memorySize: 128,
      timeout: Duration.seconds(3),
      role: tokenRole,
      logGroup: tokenLogs,
      // No USER_POOL_ID: the invoke permission names the one pool (the trigger and the environment cannot reference
      // each other). POOL_REGION is still checked.
      environment: { POOL_REGION: inputs.region },
    });

    this.userPool = new UserPool(this, 'UserPool', {
      userPoolName: resourceName(inputs, 'users'),
      // Only a PlatformAdmin creates TenantAdmins, and only a TenantAdmin creates other users.
      selfSignUpEnabled: false,
      signInAliases: { email: true },
      signInCaseSensitive: false,
      standardAttributes: { email: { required: true, mutable: true } },
      // R4.2.1: cannot be renamed or removed after the pool exists. Apps can read it; only admin calls set it.
      customAttributes: { tenant_id: new StringAttribute({ minLen: 36, maxLen: 36, mutable: true }) },
      // Optional now; the app can require it per role later (decided 2026-12-15).
      mfa: Mfa.OPTIONAL,
      mfaSecondFactor: { otp: true, sms: false },
      passwordPolicy: {
        minLength: IDENTITY.passwordMinLength,
        requireLowercase: true,
        requireUppercase: true,
        requireDigits: true,
        requireSymbols: true,
        tempPasswordValidity: Duration.days(7),
      },
      accountRecovery: AccountRecovery.EMAIL_ONLY,
      // Essentials: access-token customization by the V2 pre-token trigger. Free up to 10,000 monthly active users.
      featurePlan: FeaturePlan.ESSENTIALS,
      deletionProtection: settings.userPoolDeletionProtection,
      // Users are data (R5.1): kept when the stack is deleted. Phase 3 removal deletes them explicitly.
      removalPolicy: RemovalPolicy.RETAIN,
    });
    classifyData(this.userPool, 'confidential');
    this.userPool.addTrigger(UserPoolOperation.PRE_TOKEN_GENERATION_CONFIG, this.tokenFunction, LambdaVersion.V2_0);

    const groups = [
      { name: IDENTITY.groups.platformAdmin, precedence: 0, description: 'Runs the platform; creates TenantAdmins.' },
      { name: IDENTITY.groups.tenantAdmin, precedence: 10, description: "Runs one tenant; creates that tenant's users." },
      { name: IDENTITY.groups.tenantUser, precedence: 100, description: 'A user of one tenant.' },
    ].map((group) => new CfnUserPoolGroup(this, `${group.name}Group`, {
      userPoolId: this.userPool.userPoolId,
      groupName: group.name,
      description: group.description,
      precedence: group.precedence,
    }));

    this.domain = this.userPool.addDomain('HostedLogin', {
      cognitoDomain: { domainPrefix: hostedLoginPrefix(inputs) },
    });

    // UI app client: public, PKCE, no secret. Login return addresses are the hosted UI, plus localhost in dev only (R4.2).
    const local = `http://localhost:${inputs.localPort}`;
    const returnAddresses = inputs.environment === 'dev' ? [local, props.uiUrl] : [props.uiUrl];
    this.uiClient = this.userPool.addClient('UiClient', {
      userPoolClientName: resourceName(inputs, 'ui'),
      generateSecret: false,
      authFlows: { userSrp: true },
      preventUserExistenceErrors: true,
      supportedIdentityProviders: [UserPoolClientIdentityProvider.COGNITO],
      readAttributes: new ClientAttributes()
        .withStandardAttributes({ email: true, emailVerified: true })
        .withCustomAttributes('tenant_id'),
      // The app may not write custom:tenant_id (R4.2.1).
      writeAttributes: new ClientAttributes().withStandardAttributes({ email: true }),
      accessTokenValidity: Duration.hours(1),
      idTokenValidity: Duration.hours(1),
      refreshTokenValidity: Duration.days(30),
      oAuth: {
        flows: { authorizationCodeGrant: true },
        scopes: [OAuthScope.OPENID, OAuthScope.EMAIL, OAuthScope.PROFILE],
        callbackUrls: returnAddresses.map((base) => `${base}/auth/callback`),
        logoutUrls: returnAddresses.map((base) => `${base}/login`),
      },
    });

    // First PlatformAdmin (decided 2026-12-15): always platformadmin@clarivex.tech, email verified, no invite email.
    this.platformTenantId = platformTenantId(inputs);
    const adminPassword = new Secret(this, 'PlatformAdminPassword', {
      secretName: `pervaxis/${inputs.domain}/${inputs.environment}/cognito/platform-admin`,
      description: `Temporary password for ${IDENTITY.platformAdminEmail}. Cognito asks for a new one at first sign-in.`,
      generateSecretString: {
        secretStringTemplate: JSON.stringify({ username: IDENTITY.platformAdminEmail }),
        generateStringKey: 'password',
        passwordLength: 24,
        requireEachIncludedType: true,
        excludeCharacters: `"'\`\\/@ `,
      },
    });
    const setupLogs = new LogGroup(this, 'PlatformAdminSetupLogs', {
      logGroupName: `/aws/lambda/${resourceName(inputs, 'platform-admin-setup')}`,
      retention: RetentionDays.ONE_MONTH,
      removalPolicy: RemovalPolicy.DESTROY,
    });
    const setupRole = new Role(this, 'PlatformAdminSetupRole', {
      assumedBy: new ServicePrincipal('lambda.amazonaws.com'),
      description: 'Creates the first PlatformAdmin in this pool.',
    });
    setupLogs.grantWrite(setupRole);
    adminPassword.grantRead(setupRole);
    setupRole.addToPolicy(new PolicyStatement({
      actions: [
        'cognito-idp:AdminGetUser',
        'cognito-idp:AdminCreateUser',
        'cognito-idp:AdminUpdateUserAttributes',
        'cognito-idp:AdminAddUserToGroup',
      ],
      resources: [this.userPool.userPoolArn],
    }));
    const setupFunction = new Function(this, 'PlatformAdminSetup', {
      functionName: resourceName(inputs, 'platform-admin-setup'),
      description: 'Creates the first PlatformAdmin (runs during deployment only).',
      runtime: Runtime.PYTHON_3_15,
      architecture: Architecture.ARM_64,
      handler: 'index.handler',
      code: Code.fromInline(PLATFORM_ADMIN_SETUP),
      memorySize: 128,
      timeout: Duration.seconds(30),
      role: setupRole,
      logGroup: setupLogs,
    });
    const platformAdmin = new CustomResource(this, 'PlatformAdmin', {
      serviceToken: setupFunction.functionArn,
      resourceType: 'Custom::PlatformAdmin',
      properties: {
        UserPoolId: this.userPool.userPoolId,
        Email: IDENTITY.platformAdminEmail,
        TenantId: this.platformTenantId,
        Group: IDENTITY.groups.platformAdmin,
        SecretArn: adminPassword.secretArn,
      },
    });
    for (const group of groups) {
      platformAdmin.node.addDependency(group);
    }

    // Published values (R7). IDs and ARNs only, never the password.
    const publish = (idName: string, segments: string[], value: string, description: string) =>
      new PublishedParameter(this, idName, { path: parameterPath(inputs, ...segments), value, description });
    publish('UserPoolIdParameter', ['cognito', 'user-pool-id'], this.userPool.userPoolId, 'Cognito user pool ID.');
    publish('UiClientIdParameter', ['cognito', 'ui-client-id'], this.uiClient.userPoolClientId, 'Public UI app client (PKCE, no secret).');
    publish('DomainParameter', ['cognito', 'domain'], this.domain.baseUrl(), 'Cognito hosted login base URL.');
    publish('AdminGroupParameter', ['cognito', 'admin-group'], IDENTITY.groups.platformAdmin, 'Platform administrators group.');
    publish('TenantAdminGroupParameter', ['cognito', 'tenant-admin-group'], IDENTITY.groups.tenantAdmin, 'Tenant administrators group.');
    publish('TenantUserGroupParameter', ['cognito', 'tenant-user-group'], IDENTITY.groups.tenantUser, 'Tenant users group.');
    publish('PlatformAdminSecretParameter', ['cognito', 'platform-admin-secret-arn'], adminPassword.secretArn,
      `ARN of the secret holding ${IDENTITY.platformAdminEmail}'s temporary password (not the password).`);
    publish('PlatformTenantParameter', ['tenancy', 'platform-tenant-id'], this.platformTenantId,
      "The platform tenant: the PlatformAdmin's tenant and the print's initial tenant.");

    new CfnOutput(this, 'UserPoolIdOutput', { value: this.userPool.userPoolId });
    new CfnOutput(this, 'UiClientIdOutput', { value: this.uiClient.userPoolClientId });
    new CfnOutput(this, 'HostedLoginOutput', { value: this.domain.baseUrl() });
    new CfnOutput(this, 'PlatformTenantIdOutput', { value: this.platformTenantId });

    NagSuppressions.addResourceSuppressions(this.userPool, [
      { id: 'AwsSolutions-COG2', reason: 'MFA is optional by decision (2026-12-15); the app can require it per role later.' },
      { id: 'AwsSolutions-COG3', reason: 'Advanced security needs the Plus plan (paid per user); left off to keep cost at the minimum.' },
      { id: 'AwsSolutions-COG8', reason: 'Plus plan threat protection is not used, to keep cost at the minimum (Essentials plan).' },
    ], true);
    NagSuppressions.addResourceSuppressions([tokenRole, setupRole], [
      { id: 'AwsSolutions-IAM5', reason: "Log stream names are not known in advance; access is limited to the function's own log group." },
    ], true);
    NagSuppressions.addResourceSuppressions(adminPassword, [
      { id: 'AwsSolutions-SMG4', reason: 'A one-time temporary password; Cognito forces a new password at first sign-in.' },
    ]);
  }
}
