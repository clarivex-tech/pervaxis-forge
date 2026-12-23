import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Match } from 'aws-cdk-lib/assertions';
import { ACCOUNT_BOOTSTRAP, ACCOUNT_CREATION_PARAMETERS, DATABASE, DOMAIN, IDENTITY, PLATFORM, standardTags, TAG_KEYS, type StackArea } from '../lib/config';
import { existsSync, readFileSync } from 'node:fs';
import * as path from 'node:path';
import type { Template } from 'aws-cdk-lib/assertions';
import { SITE_CONTENT_SECURITY_POLICY, SITE_DIR } from '../lib/stacks/site-stack';
import { LAUNCHPAD_HOST_REDIRECT } from '../lib/stacks/ui-stack';
import * as vm from 'node:vm';
import { build } from './support';

function template(area: string) {
  const found = build().templates.find((t) => t.name.toLowerCase() === `pervaxisforge-${area}`);
  assert.ok(found, `stack for ${area}`);
  return found.template;
}

test('database: micro, single zone, public, no backups, deletion protection, managed password, retained', () => {
  const data = template('data');
  data.hasResource('AWS::RDS::DBInstance', {
    DeletionPolicy: 'Retain',
    UpdateReplacePolicy: 'Retain',
    Properties: Match.objectLike({
      DBInstanceIdentifier: DATABASE.identifier,
      DBInstanceClass: 'db.t4g.micro',
      AllocatedStorage: '20',
      MultiAZ: false,
      PubliclyAccessible: true,
      BackupRetentionPeriod: 0,
      DeletionProtection: true,
      StorageEncrypted: true,
      ManageMasterUserPassword: true,
      MasterUserPassword: Match.absent(),
    }),
  });
  data.hasResourceProperties('AWS::RDS::DBParameterGroup', {
    Parameters: Match.objectLike({ 'rds.force_ssl': '1' }),
  });
});

test('network: no NAT gateways and no NAT instances', () => {
  const data = template('data');
  data.resourceCountIs('AWS::EC2::NatGateway', 0);
  data.resourceCountIs('AWS::EC2::Instance', 0);
});

test('API Lambda: outside a VPC, .NET 10, password from the RDS secret, never in settings', () => {
  const api = template('api');
  api.hasResourceProperties('AWS::Lambda::Function', {
    FunctionName: 'pervaxis-forge-api',
    Runtime: 'dotnet10',
    VpcConfig: Match.absent(),
    Environment: {
      Variables: Match.objectLike({
        Database__CredentialsSecretId: Match.anyValue(),
        PressInfra__GitHub__Ref: 'develop',
        // The dev key in appsettings.json must never be accepted in the deployed API.
        Forge__Authentication__ApiKey: '',
      }),
    },
  });
  const fn = Object.values(api.findResources('AWS::Lambda::Function'))[0] as { Properties: { Environment: { Variables: Record<string, unknown> } } };
  const connection = JSON.stringify(fn.Properties.Environment.Variables['ConnectionStrings__ForgeDb']);
  assert.ok(!/password/i.test(connection), 'the connection string must not contain a password');
  assert.ok(connection.includes('SSL Mode=Require'), 'the connection must require TLS');
});
test('API Lambda: account creation settings come from SSM, never from this repository', () => {
  const api = template('api');
  const fn = Object.values(api.findResources('AWS::Lambda::Function'))[0] as { Properties: { Environment: { Variables: Record<string, unknown> } } };
  const parameters = api.toJSON().Parameters as Record<string, { Type: string; Default: string }>;
  const ssmNames = Object.values(parameters)
    .filter((p) => p.Type === 'AWS::SSM::Parameter::Value<String>')
    .map((p) => p.Default);
  const expected: Array<[string, string]> = [
    ['Forge__AccountCreation__RoleArn', ACCOUNT_CREATION_PARAMETERS.roleArn],
    ['Forge__AccountEmail__LocalPart', ACCOUNT_CREATION_PARAMETERS.emailLocalPart],
    ['Forge__AccountEmail__Domain', ACCOUNT_CREATION_PARAMETERS.emailDomain],
    ['Forge__AccountCreation__VerticalsOuId', ACCOUNT_CREATION_PARAMETERS.verticalsOuId],
  ];
  for (const [variable, name] of expected) {
    assert.ok(ssmNames.includes(name), `SSM parameter ${name}`);
    assert.equal(typeof fn.Properties.Environment.Variables[variable], 'object', `${variable} must be a reference, not a literal`);
  }
});

test('the API may assume only the Forge read role and the account-creator role in other accounts', () => {
  const policies = Object.values(template('api').findResources('AWS::IAM::Policy')) as Array<{
    Properties: { PolicyDocument: { Statement: Array<{ Action: string | string[]; Resource: unknown }> } };
  }>;
  const assumable = policies.flatMap((policy) => policy.Properties.PolicyDocument.Statement)
    .filter((statement) => [statement.Action].flat().includes('sts:AssumeRole'))
    .flatMap((statement) => [statement.Resource].flat());
  assert.deepEqual([...assumable].sort(), [
    'arn:aws:iam::*:role/pervaxis-forge-account-creator',
    'arn:aws:iam::*:role/pervaxis-forge-read',
  ]);
  assert.ok(!JSON.stringify(policies).includes('"Resource":"*"'));
});

test('UI bucket blocks public access; CloudFront reads it through origin access control', () => {
  const ui = template('ui');
  ui.hasResourceProperties('AWS::S3::Bucket', {
    PublicAccessBlockConfiguration: {
      BlockPublicAcls: true,
      BlockPublicPolicy: true,
      IgnorePublicAcls: true,
      RestrictPublicBuckets: true,
    },
  });
  ui.resourceCountIs('AWS::CloudFront::OriginAccessControl', 1);
});

test('Launchpad distribution is on: it signs users in with Cognito and holds no API key (#439, #441)', () => {
  template('ui').hasResourceProperties('AWS::CloudFront::Distribution', {
    DistributionConfig: Match.objectLike({ Enabled: true }),
  });
});

test('deploy role: only this repository in the forge-platform GitHub environment', () => {
  template('access').hasResourceProperties('AWS::IAM::Role', {
    RoleName: 'pervaxis-forge-deploy',
    AssumeRolePolicyDocument: {
      Statement: [Match.objectLike({
        Condition: {
          StringEquals: {
            'token.actions.githubusercontent.com:aud': 'sts.amazonaws.com',
            'token.actions.githubusercontent.com:sub':
              `repo:${PLATFORM.github.owner}/${PLATFORM.github.repository}:environment:${PLATFORM.github.environment}`,
          },
        },
      })],
    },
  });
});

test('account bootstrap role: only the account-bootstrap GitHub environment, and it may assume only the bootstrapper', () => {
  const access = template('access');
  access.hasResourceProperties('AWS::IAM::Role', {
    RoleName: ACCOUNT_BOOTSTRAP.roleName,
    AssumeRolePolicyDocument: {
      Statement: [Match.objectLike({
        Condition: {
          StringEquals: {
            'token.actions.githubusercontent.com:aud': 'sts.amazonaws.com',
            'token.actions.githubusercontent.com:sub':
              `repo:${PLATFORM.github.owner}/${PLATFORM.github.repository}:environment:${ACCOUNT_BOOTSTRAP.githubEnvironment}`,
          },
        },
      })],
    },
  });
  const roles = access.findResources('AWS::IAM::Role', { Properties: { RoleName: ACCOUNT_BOOTSTRAP.roleName } });
  const [roleId] = Object.keys(roles);
  const policies = Object.values(access.findResources('AWS::IAM::Policy')) as Array<{
    Properties: { Roles: Array<{ Ref: string }>; PolicyDocument: { Statement: Array<{ Action: string | string[]; Resource: unknown }> } };
  }>;
  const statements = policies
    .filter((policy) => policy.Properties.Roles.some((role) => role.Ref === roleId))
    .flatMap((policy) => policy.Properties.PolicyDocument.Statement);
  assert.deepEqual(statements.map((s) => [[s.Action].flat(), s.Resource]), [
    [['sts:AssumeRole'], `arn:aws:iam::*:role/${ACCOUNT_BOOTSTRAP.managementRoleName}`],
  ]);
});
/** Resource types whose CloudFormation tags are a list of { Key, Value }. Types not listed here cannot be tagged. */
const TAG_LIST_TYPES: ReadonlySet<string> = new Set([
  'AWS::EC2::VPC', 'AWS::EC2::Subnet', 'AWS::EC2::RouteTable', 'AWS::EC2::InternetGateway', 'AWS::EC2::SecurityGroup',
  'AWS::RDS::DBInstance', 'AWS::RDS::DBSubnetGroup', 'AWS::RDS::DBParameterGroup',
  'AWS::S3::Bucket', 'AWS::CloudFront::Distribution', 'AWS::SecretsManager::Secret', 'AWS::Logs::LogGroup',
  'AWS::IAM::Role', 'AWS::IAM::OIDCProvider', 'AWS::Lambda::Function', 'AWS::Route53::HostedZone',
  'AWS::CertificateManager::Certificate',
]);
const TAG_MAP_TYPES: ReadonlySet<string> = new Set(['AWS::ApiGatewayV2::Api', 'AWS::ApiGatewayV2::Stage', 'AWS::Cognito::UserPool']);

test('every taggable resource carries the standard tags', () => {
  let checked = 0;
  for (const { name, template: t } of build().templates) {
    const area = name.replace('PervaxisForge-', '').toLowerCase() as StackArea;
    const resources = t.toJSON()['Resources'] as Record<string, { Type: string; Properties?: { Tags?: unknown; UserPoolTags?: unknown; HostedZoneTags?: unknown } }>;
    for (const [id, resource] of Object.entries(resources)) {
      const isList = TAG_LIST_TYPES.has(resource.Type);
      if (!isList && !TAG_MAP_TYPES.has(resource.Type)) continue;
      const raw = resource.Properties?.Tags ?? resource.Properties?.UserPoolTags ?? resource.Properties?.HostedZoneTags;
      const tags: Record<string, string> = isList
        ? Object.fromEntries(((raw ?? []) as Array<{ Key: string; Value: string }>).map((tag) => [tag.Key, tag.Value]))
        : ((raw ?? {}) as Record<string, string>);
      for (const [key, value] of Object.entries(standardTags(area))) {
        assert.equal(tags[key], value, `${name}/${id} (${resource.Type}): tag ${key}`);
      }
      if (resource.Type === 'AWS::RDS::DBInstance') {
        assert.equal(tags[TAG_KEYS.dataClassification], 'confidential', `${name}/${id}: data classification`);
      }
      checked++;
    }
  }
  assert.ok(checked > 10, `expected to check many resources, checked ${checked}`);
});

test('identity: no self sign-up, MFA required with an authenticator app, strong passwords, retained, deletion protection (#441)', () => {
  const identity = template('identity');
  identity.resourceCountIs('AWS::Cognito::UserPool', 1);
  identity.hasResource('AWS::Cognito::UserPool', {
    DeletionPolicy: 'Retain',
    UpdateReplacePolicy: 'Retain',
    Properties: Match.objectLike({
      UserPoolName: IDENTITY.userPoolName,
      AdminCreateUserConfig: { AllowAdminCreateUserOnly: true },
      MfaConfiguration: 'ON',
      EnabledMfas: ['SOFTWARE_TOKEN_MFA'],
      DeletionProtection: 'ACTIVE',
      UserPoolTier: 'PLUS',
      UserPoolAddOns: { AdvancedSecurityMode: 'ENFORCED' },
      Policies: {
        PasswordPolicy: Match.objectLike({
          MinimumLength: IDENTITY.passwordMinLength,
          RequireLowercase: true,
          RequireUppercase: true,
          RequireNumbers: true,
          RequireSymbols: true,
        }),
      },
    }),
  });
  identity.hasResourceProperties('AWS::Cognito::UserPoolGroup', { GroupName: IDENTITY.adminGroup });
  identity.hasResourceProperties('AWS::Cognito::UserPoolDomain', { Domain: IDENTITY.hostedLoginPrefix, ManagedLoginVersion: 2 });
  identity.resourceCountIs('AWS::Cognito::ManagedLoginBranding', 1);
});

test('identity: the Launchpad client is public, uses the code flow and returns only to forge.pervaxis.io or localhost (#441, #447)', () => {
  const identity = template('identity');
  const clients = Object.values(identity.findResources('AWS::Cognito::UserPoolClient')) as Array<{ Properties: Record<string, unknown> }>;
  assert.equal(clients.length, 1, 'one app client');
  const client = clients[0]!.Properties;
  assert.equal(client['GenerateSecret'], false, 'no client secret in a browser app');
  assert.deepEqual(client['AllowedOAuthFlows'], ['code'], 'authorization code flow only (no implicit flow)');
  assert.equal(client['AllowedOAuthFlowsUserPoolClient'], true);
  assert.deepEqual(client['SupportedIdentityProviders'], ['COGNITO']);
  assert.equal(client['EnableTokenRevocation'], true);
  assert.equal(client['PreventUserExistenceErrors'], 'ENABLED');
  for (const [key, suffix] of [['CallbackURLs', '/auth/callback'], ['LogoutURLs', '/login']] as const) {
    const urls = client[key] as unknown[];
    assert.deepEqual(urls, [`https://${DOMAIN.forge}${suffix}`, `${IDENTITY.localLaunchpadOrigin}${suffix}`], `${key}: forge.pervaxis.io and localhost only`);
  }
});

test('API: people sign in with Cognito, automation keeps the API key (#441)', () => {
  const fn = Object.values(template('api').findResources('AWS::Lambda::Function')).find(
    (resource) => resource['Properties']['FunctionName'] === `${PLATFORM.prefix}-api`,
  );
  assert.ok(fn, 'API function');
  const variables = fn['Properties']['Environment']['Variables'] as Record<string, unknown>;
  assert.equal(variables['Forge__Authentication__Scheme'], 'Both');
  assert.equal(variables['Forge__Oidc__Provider'], 'Cognito');
  assert.equal(variables['Forge__Oidc__AdminGroup'], IDENTITY.adminGroup);
  assert.ok(JSON.stringify(variables['Forge__Oidc__Authority']).includes('Identity'), 'issuer from the Identity stack');
  assert.ok(JSON.stringify(variables['Forge__Oidc__Audience']).includes('Identity'), 'client ID from the Identity stack');
  assert.equal(variables['Forge__Authentication__ApiKey'], '', 'no API key in settings');
  const origins = Object.entries(variables).filter(([name]) => name.startsWith('Forge__Cors__AllowedOrigins__')).map(([, value]) => value);
  assert.deepEqual(origins, [`https://${DOMAIN.forge}`, IDENTITY.localLaunchpadOrigin], 'CORS: forge.pervaxis.io and localhost only (#447)');
});

test('dns: the pervaxis.io zone is kept, only Amazon may issue its certificates, and it sends no mail (#445)', () => {
  const dns = template('dns');
  dns.resourceCountIs('AWS::Route53::HostedZone', 1);
  dns.hasResource('AWS::Route53::HostedZone', {
    DeletionPolicy: 'Retain',
    Properties: Match.objectLike({ Name: `${DOMAIN.apex}.` }),
  });
  const records = Object.values(dns.findResources('AWS::Route53::RecordSet')) as Array<{
    Properties: { Name: string; Type: string; ResourceRecords: string[] };
  }>;
  const record = (type: string, name: string) => records.find((r) => r.Properties.Type === type && r.Properties.Name === name);
  assert.deepEqual(record('CAA', `${DOMAIN.apex}.`)?.Properties.ResourceRecords, ['0 issue "amazon.com"', '0 issuewild ";"']);
  assert.deepEqual(record('MX', `${DOMAIN.apex}.`)?.Properties.ResourceRecords, ['0 .']);
  assert.deepEqual(record('TXT', `${DOMAIN.apex}.`)?.Properties.ResourceRecords, ['"v=spf1 -all"']);
  assert.deepEqual(record('TXT', `_dmarc.${DOMAIN.apex}.`)?.Properties.ResourceRecords, [
    '"v=DMARC1; p=reject; sp=reject; adkim=s; aspf=s"',
  ]);
  assert.ok(dns.toJSON()['Outputs']['NameServers'], 'name servers for Namecheap');
});

/** A and AAAA alias records for a name, pointing at a CloudFront distribution. */
function aliasRecords(t: Template, name: string): string[] {
  const records = Object.values(t.findResources('AWS::Route53::RecordSet')) as Array<{
    Properties: { Name: string; Type: string; AliasTarget?: { DNSName: unknown; HostedZoneId: unknown } };
  }>;
  return records
    .filter((r) => r.Properties.Name === `${name}.` && r.Properties.AliasTarget)
    .map((r) => {
      const dnsName = JSON.stringify(r.Properties.AliasTarget!.DNSName);
      assert.ok(dnsName.includes('Distribution') && dnsName.includes('DomainName'), `${name} ${r.Properties.Type} points at the CloudFront distribution`);
      return r.Properties.Type;
    })
    .sort();
}

test('dns: one certificate for pervaxis.io, www and forge, validated through the zone (#445)', () => {
  template('dns').hasResourceProperties('AWS::CertificateManager::Certificate', {
    DomainName: DOMAIN.apex,
    SubjectAlternativeNames: [DOMAIN.www, DOMAIN.forge],
    ValidationMethod: 'DNS',
    DomainValidationOptions: Match.arrayWith([Match.objectLike({ DomainName: DOMAIN.apex, HostedZoneId: Match.anyValue() })]),
  });
});

test('Launchpad: served at forge.pervaxis.io with the certificate and TLS 1.2 or later (#445)', () => {
  const ui = template('ui');
  ui.hasResourceProperties('AWS::CloudFront::Distribution', {
    DistributionConfig: Match.objectLike({
      Aliases: [DOMAIN.forge],
      ViewerCertificate: Match.objectLike({ MinimumProtocolVersion: 'TLSv1.2_2021', SslSupportMethod: 'sni-only' }),
    }),
  });
  assert.deepEqual(aliasRecords(ui, DOMAIN.forge), ['A', 'AAAA']);
});

test('landing page: pervaxis.io and www, private bucket, TLS 1.2 or later, strict CSP, uploaded by CDK (#445)', () => {
  const site = template('site');
  site.hasResourceProperties('AWS::S3::Bucket', {
    PublicAccessBlockConfiguration: { BlockPublicAcls: true, BlockPublicPolicy: true, IgnorePublicAcls: true, RestrictPublicBuckets: true },
  });
  site.resourceCountIs('AWS::CloudFront::OriginAccessControl', 1);
  site.hasResourceProperties('AWS::CloudFront::Distribution', {
    DistributionConfig: Match.objectLike({
      Aliases: [DOMAIN.apex, DOMAIN.www],
      DefaultRootObject: 'index.html',
      ViewerCertificate: Match.objectLike({ MinimumProtocolVersion: 'TLSv1.2_2021', SslSupportMethod: 'sni-only' }),
      DefaultCacheBehavior: Match.objectLike({ ViewerProtocolPolicy: 'redirect-to-https' }),
    }),
  });
  site.hasResourceProperties('AWS::CloudFront::ResponseHeadersPolicy', {
    ResponseHeadersPolicyConfig: Match.objectLike({
      SecurityHeadersConfig: Match.objectLike({
        ContentSecurityPolicy: { ContentSecurityPolicy: SITE_CONTENT_SECURITY_POLICY, Override: true },
        FrameOptions: { FrameOption: 'DENY', Override: true },
      }),
    }),
  });
  assert.deepEqual(aliasRecords(site, DOMAIN.apex), ['A', 'AAAA']);
  assert.deepEqual(aliasRecords(site, DOMAIN.www), ['A', 'AAAA']);
  site.hasResourceProperties('Custom::CDKBucketDeployment', { DistributionPaths: ['/*'], Prune: true });
});

test('landing page files: no scripts, the CSP allows only same-origin styles, and the button opens forge.pervaxis.io (#445)', () => {
  const html = readFileSync(path.join(SITE_DIR, 'index.html'), 'utf8');
  assert.ok(!/<script/i.test(html), 'no scripts');
  assert.ok(!/\sstyle=/i.test(html) && !/<style/i.test(html), 'no inline styles (the CSP blocks them)');
  assert.ok(!/https?:\/\/(?!forge\.pervaxis\.io)/i.test(html), 'no third-party content');
  assert.ok(html.includes(`href="https://${DOMAIN.forge}"`), 'sign-in button');
  assert.ok(existsSync(path.join(SITE_DIR, 'styles.css')), 'the stylesheet');
  assert.ok(SITE_CONTENT_SECURITY_POLICY.startsWith("default-src 'none'"));
});

test('Launchpad: the cloudfront.net address redirects to forge.pervaxis.io; forge.pervaxis.io is served (#447)', () => {
  const ui = template('ui');
  ui.hasResourceProperties('AWS::CloudFront::Function', {
    FunctionCode: LAUNCHPAD_HOST_REDIRECT,
    FunctionConfig: Match.objectLike({ Runtime: 'cloudfront-js-2.0' }),
  });
  ui.hasResourceProperties('AWS::CloudFront::Distribution', {
    DistributionConfig: Match.objectLike({
      DefaultCacheBehavior: Match.objectLike({
        FunctionAssociations: [Match.objectLike({ EventType: 'viewer-request' })],
      }),
    }),
  });
  assert.equal(ui.toJSON()['Outputs']['LaunchpadUrl']['Value'], `https://${DOMAIN.forge}`);

  // Runs the function as CloudFront would.
  const run = (host: string | null, uri: string) =>
    vm.runInNewContext(`${LAUNCHPAD_HOST_REDIRECT}\nhandler(event);`, {
      event: { request: { uri, headers: host ? { host: { value: host } } : {}, querystring: {} } },
    }) as { statusCode?: number; headers?: { location: { value: string } }; uri?: string };

  const passed = run(DOMAIN.forge, '/verticals/acme');
  assert.equal(passed.statusCode, undefined, 'forge.pervaxis.io is served');
  assert.equal(passed.uri, '/verticals/acme');
  for (const host of ['d3jzygeabspw8d.cloudfront.net', 'forge.pervaxis.io.evil.test', null]) {
    const redirected = run(host, '/verticals/acme');
    assert.equal(redirected.statusCode, 301, `${host}: redirected`);
    assert.equal(redirected.headers?.location.value, `https://${DOMAIN.forge}/verticals/acme`, `${host}: same path on forge.pervaxis.io`);
  }
  assert.equal(run('x.cloudfront.net', '//evil.test/x').headers?.location.value, `https://${DOMAIN.forge}//evil.test/x`, 'the target host never changes');
});