import { CfnOutput, Duration, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import {
  AccountRecovery,
  CfnManagedLoginBranding,
  CfnUserPoolGroup,
  ClientAttributes,
  FeaturePlan,
  ManagedLoginVersion,
  Mfa,
  OAuthScope,
  StandardThreatProtectionMode,
  UserPool,
  UserPoolClient,
  UserPoolClientIdentityProvider,
  UserPoolDomain,
} from 'aws-cdk-lib/aws-cognito';
import type { Construct } from 'constructs';
import { IDENTITY } from '../config';

export interface IdentityStackProps extends StackProps {
  /** The Launchpad addresses (https, no trailing slash): where sign-in may return to. */
  readonly launchpadOrigins: readonly string[];
}

/**
 * Who may use the Launchpad (#441): a Cognito user pool for Forge people. There is no self sign-up; an admin creates
 * each user and adds administrators to the admin group. The Launchpad signs in through the hosted login page with the
 * authorization code flow and PKCE, and calls the Forge API with the user's access token. API keys stay with agents
 * and automation and never reach browser code (#439).
 */
export class IdentityStack extends Stack {
  readonly userPool: UserPool;
  readonly launchpadClient: UserPoolClient;
  readonly domain: UserPoolDomain;
  /** `https://cognito-idp.<region>.amazonaws.com/<pool id>`: the `iss` of every token, checked by the API. */
  readonly issuer: string;

  constructor(scope: Construct, id: string, props: IdentityStackProps) {
    super(scope, id, props);

    this.userPool = new UserPool(this, 'UserPool', {
      userPoolName: IDENTITY.userPoolName,
      selfSignUpEnabled: false,
      signInAliases: { email: true },
      signInCaseSensitive: false,
      standardAttributes: { email: { required: true, mutable: true } },
      // Forge users can create AWS accounts and deploy, so a second factor is required. Authenticator apps only.
      mfa: Mfa.REQUIRED,
      mfaSecondFactor: { otp: true, sms: false },
      passwordPolicy: {
        minLength: IDENTITY.passwordMinLength,
        requireLowercase: true,
        requireUppercase: true,
        requireDigits: true,
        requireSymbols: true,
        tempPasswordValidity: Duration.days(3),
      },
      accountRecovery: AccountRecovery.EMAIL_ONLY,
      // Plus: managed login and threat protection (blocks risky sign-ins and compromised passwords). Charged per monthly
      // active user; Forge has a few administrators.
      featurePlan: FeaturePlan.PLUS,
      standardThreatProtectionMode: StandardThreatProtectionMode.FULL_FUNCTION,
      deletionProtection: true,
      // Users are data: kept when the stack is deleted.
      removalPolicy: RemovalPolicy.RETAIN,
    });

    new CfnUserPoolGroup(this, 'AdminGroup', {
      userPoolId: this.userPool.userPoolId,
      groupName: IDENTITY.adminGroup,
      description: 'Forge administrators: enroll verticals, create accounts, run Press Infra, generate and deploy.',
      precedence: 0,
    });

    this.domain = this.userPool.addDomain('HostedLogin', {
      cognitoDomain: { domainPrefix: IDENTITY.hostedLoginPrefix },
      managedLoginVersion: ManagedLoginVersion.NEWER_MANAGED_LOGIN,
    });

    const returnAddresses = [...props.launchpadOrigins, IDENTITY.localLaunchpadOrigin];
    this.launchpadClient = this.userPool.addClient('LaunchpadClient', {
      userPoolClientName: IDENTITY.launchpadClientName,
      // A browser app cannot keep a secret: public client, PKCE.
      generateSecret: false,
      authFlows: { userSrp: true },
      preventUserExistenceErrors: true,
      enableTokenRevocation: true,
      supportedIdentityProviders: [UserPoolClientIdentityProvider.COGNITO],
      readAttributes: new ClientAttributes().withStandardAttributes({ email: true, emailVerified: true }),
      writeAttributes: new ClientAttributes().withStandardAttributes({ email: true }),
      accessTokenValidity: Duration.hours(1),
      idTokenValidity: Duration.hours(1),
      refreshTokenValidity: Duration.hours(IDENTITY.refreshTokenHours),
      oAuth: {
        flows: { authorizationCodeGrant: true },
        scopes: [OAuthScope.OPENID, OAuthScope.EMAIL, OAuthScope.PROFILE],
        callbackUrls: returnAddresses.map((origin) => `${origin}/auth/callback`),
        logoutUrls: returnAddresses.map((origin) => `${origin}/login`),
      },
    });

    // Managed login needs a style per client; Cognito's default look is enough.
    new CfnManagedLoginBranding(this, 'LaunchpadLoginBranding', {
      userPoolId: this.userPool.userPoolId,
      clientId: this.launchpadClient.userPoolClientId,
      useCognitoProvidedValues: true,
    });

    this.issuer = this.userPool.userPoolProviderUrl;

    new CfnOutput(this, 'UserPoolId', { value: this.userPool.userPoolId });
    new CfnOutput(this, 'LaunchpadClientId', { value: this.launchpadClient.userPoolClientId });
    new CfnOutput(this, 'HostedLoginUrl', { value: this.domain.baseUrl() });
    new CfnOutput(this, 'Issuer', { value: this.issuer });
    new CfnOutput(this, 'AdminGroupName', { value: IDENTITY.adminGroup });

  }
}
