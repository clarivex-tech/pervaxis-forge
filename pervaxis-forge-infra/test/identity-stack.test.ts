import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import * as path from 'node:path';
import { test } from 'node:test';
import { App } from 'aws-cdk-lib';
import { Match, Template } from 'aws-cdk-lib/assertions';
import { parameterPath } from '../lib/config/naming';
import { hostedLoginPrefix, platformTenantId, TOKEN_HANDLER_DIR } from '../lib/stacks/identity-stack';
import { buildPressInfra } from '../lib/press-infra';
import { build, ENVIRONMENTS, sampleInputs } from './support';

const identity = (environment: 'dev' | 'stage' | 'prod' = 'dev') => {
  const built = build(environment);
  const found = built.templates.find((t) => t.name.endsWith('-Identity'));
  assert.ok(found, 'identity stack');
  return { template: found.template, inputs: built.inputs };
};

test('user pool: admin-created users only, email sign-in, optional MFA, Essentials plan, tenant_id attribute', () => {
  identity().template.hasResourceProperties('AWS::Cognito::UserPool', {
    UserPoolName: 'loanlytic-dev-users',
    AdminCreateUserConfig: { AllowAdminCreateUserOnly: true },
    UsernameAttributes: ['email'],
    MfaConfiguration: 'OPTIONAL',
    EnabledMfas: ['SOFTWARE_TOKEN_MFA'],
    UserPoolTier: 'ESSENTIALS',
    Schema: Match.arrayWith([Match.objectLike({ Name: 'tenant_id', AttributeDataType: 'String', Mutable: true })]),
    Policies: { PasswordPolicy: Match.objectLike({ MinimumLength: 12, RequireSymbols: true }) },
  });
});

test('pre-token Lambda is attached as the V2 trigger and may be invoked only by this pool', () => {
  const { template } = identity();
  template.hasResourceProperties('AWS::Cognito::UserPool', {
    LambdaConfig: { PreTokenGenerationConfig: { LambdaVersion: 'V2_0', LambdaArn: Match.anyValue() } },
  });
  template.hasResourceProperties('AWS::Lambda::Permission', {
    Action: 'lambda:InvokeFunction',
    Principal: 'cognito-idp.amazonaws.com',
    SourceArn: Match.anyValue(),
  });
});

test('pre-token Lambda: no VPC, no pool ID setting, only its own logs, handler from the shared folder', () => {
  const { template } = identity();
  template.hasResourceProperties('AWS::Lambda::Function', {
    FunctionName: 'loanlytic-dev-token-enrichment',
    Handler: 'index.handler',
    VpcConfig: Match.absent(),
    Environment: { Variables: { POOL_REGION: 'us-east-1' } },
  });
  const functions = Object.values(template.findResources('AWS::Lambda::Function')) as Array<{
    Properties: { FunctionName?: string; Environment?: { Variables?: Record<string, unknown> } };
  }>;
  const token = functions.find((f) => f.Properties.FunctionName === 'loanlytic-dev-token-enrichment')!;
  assert.equal(token.Properties.Environment?.Variables?.['USER_POOL_ID'], undefined, 'USER_POOL_ID would loop with the trigger');

  // The role may only write its own log group: no database, network or other service access.
  const policies = Object.values(template.findResources('AWS::IAM::Policy')) as Array<{
    Properties: { Roles: Array<{ Ref: string }>; PolicyDocument: { Statement: Array<{ Action: string | string[] }> } };
  }>;
  const tokenPolicies = policies.filter((p) => p.Properties.Roles.some((r) => r.Ref.startsWith('TokenEnrichmentRole')));
  assert.equal(tokenPolicies.length, 1, 'the token role has exactly one policy');
  const actions = tokenPolicies[0]!.Properties.PolicyDocument.Statement.flatMap((s) => (Array.isArray(s.Action) ? s.Action : [s.Action]));
  assert.deepEqual([...actions].sort(), ['logs:CreateLogStream', 'logs:PutLogEvents']);

  const source = readFileSync(path.join(TOKEN_HANDLER_DIR, 'index.py'), 'utf8');
  assert.ok(source.includes('custom:tenant_id') && source.includes('def handler('), 'shared handler is the tenant_id one');
});

test('app client: public PKCE client that can read but never write custom:tenant_id', () => {
  const { template } = identity();
  template.hasResourceProperties('AWS::Cognito::UserPoolClient', {
    ClientName: 'loanlytic-dev-ui',
    GenerateSecret: false,
    PreventUserExistenceErrors: 'ENABLED',
    ReadAttributes: Match.arrayWith(['custom:tenant_id', 'email']),
    WriteAttributes: Match.not(Match.arrayWith(['custom:tenant_id'])),
  });
});

test('groups: PlatformAdmin, TenantAdmin and TenantUser', () => {
  const { template } = identity();
  for (const [name, precedence] of [['PlatformAdmin', 0], ['TenantAdmin', 10], ['TenantUser', 100]] as const) {
    template.hasResourceProperties('AWS::Cognito::UserPoolGroup', { GroupName: name, Precedence: precedence });
  }
});

test('first PlatformAdmin: fixed email, verified, in the platform tenant, password only in Secrets Manager', () => {
  const { template, inputs } = identity();
  template.hasResourceProperties('Custom::PlatformAdmin', {
    Email: 'platformadmin@clarivex.tech',
    Group: 'PlatformAdmin',
    TenantId: platformTenantId(inputs),
    SecretArn: Match.anyValue(),
  });
  template.hasResourceProperties('AWS::SecretsManager::Secret', {
    Name: 'pervaxis/loanlytic/dev/cognito/platform-admin',
  });
  const everything = JSON.stringify(template.toJSON());
  assert.ok(everything.includes('MessageAction'), 'no invitation email is sent');
  assert.ok(everything.includes('email_verified'), 'the email is marked verified');
});

test('platform tenant ID is a stable, non-zero UUID that differs per domain, environment and account', () => {
  const dev = sampleInputs('dev');
  const id = platformTenantId(dev);
  assert.match(id, /^[0-9a-f]{8}-[0-9a-f]{4}-5[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
  assert.notEqual(id, '00000000-0000-0000-0000-000000000000');
  assert.equal(platformTenantId(dev), id, 'stable across calls');
  assert.notEqual(platformTenantId(sampleInputs('prod')), id);
  assert.notEqual(platformTenantId({ ...dev, domain: 'other' }), id);
  assert.notEqual(platformTenantId({ ...dev, account: '999999999999' }), id);
});

test('hosted login prefix avoids the words Cognito reserves', () => {
  assert.equal(hostedLoginPrefix({ domain: 'loanlytic', environment: 'dev' }), 'pervaxis-loanlytic-dev');
  assert.throws(() => hostedLoginPrefix({ domain: 'amazonia', environment: 'dev' }), /reserves/);
});

test('login return addresses: the hosted UI in every environment, localhost on the vertical port in dev only', () => {
  const dev = identity('dev').template;
  dev.hasResourceProperties('AWS::Cognito::UserPoolClient', {
    AllowedOAuthFlows: ['code'],
    CallbackURLs: [Match.exact('http://localhost:4201/auth/callback'), Match.anyValue()],
    LogoutURLs: [Match.exact('http://localhost:4201/login'), Match.anyValue()],
  });

  for (const environment of ['stage', 'prod'] as const) {
    const { template } = identity(environment);
    const client = Object.values(template.findResources('AWS::Cognito::UserPoolClient'))[0] as {
      Properties: { CallbackURLs: unknown[]; LogoutURLs: unknown[]; AllowedOAuthFlows: string[] };
    };
    assert.deepEqual(client.Properties.AllowedOAuthFlows, ['code']);
    assert.equal(client.Properties.CallbackURLs.length, 1, `${environment} has only the hosted UI return address`);
    assert.equal(client.Properties.LogoutURLs.length, 1);
    assert.ok(!JSON.stringify(client.Properties).includes('localhost'), `${environment} has no localhost return address`);
  }

  const app = new App();
  const custom = buildPressInfra(app, { ...sampleInputs('dev'), localPort: 4315 });
  Template.fromStack(custom.identity).hasResourceProperties('AWS::Cognito::UserPoolClient', {
    CallbackURLs: [Match.exact('http://localhost:4315/auth/callback'), Match.anyValue()],
  });
});
test('deletion protection: prod only', () => {
  for (const environment of ENVIRONMENTS) {
    identity(environment).template.hasResourceProperties('AWS::Cognito::UserPool', {
      DeletionProtection: environment === 'prod' ? 'ACTIVE' : 'INACTIVE',
    });
  }
});

test('the user pool is kept when the stack is deleted (users are data)', () => {
  identity().template.hasResource('AWS::Cognito::UserPool', { DeletionPolicy: 'Retain', UpdateReplacePolicy: 'Retain' });
});

test('SSM parameters: the contract Forge reads', () => {
  const { template, inputs } = identity();
  for (const segments of [
    ['cognito', 'user-pool-id'],
    ['cognito', 'ui-client-id'],
    ['cognito', 'domain'],
    ['cognito', 'admin-group'],
    ['cognito', 'tenant-admin-group'],
    ['cognito', 'tenant-user-group'],
    ['cognito', 'platform-admin-secret-arn'],
    ['tenancy', 'platform-tenant-id'],
  ]) {
    template.hasResourceProperties('AWS::SSM::Parameter', { Name: parameterPath(inputs, ...segments) });
  }
  template.hasResourceProperties('AWS::SSM::Parameter', {
    Name: parameterPath(inputs, 'tenancy', 'platform-tenant-id'),
    Value: platformTenantId(inputs),
  });
  // Only the secret's ARN is published, never its value (R7.2): nothing resolves the secret's contents.
  const parameters = JSON.stringify(template.findResources('AWS::SSM::Parameter'));
  assert.ok(!parameters.includes('resolve:secretsmanager'), 'no parameter resolves a secret value');
  assert.ok(!parameters.includes('SecretString'), 'no parameter reads a secret value');
  assert.ok(!parameters.includes('SecureString'), 'no parameter is a secure string');
});
