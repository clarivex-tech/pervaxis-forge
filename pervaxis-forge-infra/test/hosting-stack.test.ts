import assert from 'node:assert/strict';
import { test } from 'node:test';
import { App } from 'aws-cdk-lib';
import { Annotations, Match, Template } from 'aws-cdk-lib/assertions';
import { parameterPath } from '../lib/config/naming';
import { CHAT } from '../lib/config/settings';
import { buildPressInfra } from '../lib/press-infra';
import { printRepositories, trustedSubjects } from '../lib/stacks/hosting-stack';
import { build, ENVIRONMENTS, sampleInputs } from './support';

const hosting = (environment: 'dev' | 'stage' | 'prod' = 'dev') => {
  const built = build(environment);
  const found = built.templates.find((t) => t.name.endsWith('-Hosting'));
  assert.ok(found, 'hosting stack');
  return { template: found.template, inputs: built.inputs };
};

/** IAM StringLike: `*` matches any characters, everything else must match exactly. */
const likeMatches = (pattern: string, value: string) =>
  new RegExp('^' + pattern.split('*').map((part) => part.replace(/[.+?^${}()|[\]\\]/g, '\\$&')).join('.*') + '$').test(value);

const roleByName = (template: Template, roleName: string) => {
  const roles = Object.values(template.findResources('AWS::IAM::Role')) as Array<{
    Properties: { RoleName?: string; AssumeRolePolicyDocument: { Statement: Array<Record<string, unknown>> } };
  }>;
  const role = roles.find((r) => r.Properties.RoleName === roleName);
  assert.ok(role, `role ${roleName}`);
  return role;
};

test('UI bucket: private, encrypted, HTTPS only, kept when the stack is deleted', () => {
  const { template } = hosting();
  template.hasResourceProperties('AWS::S3::Bucket', {
    PublicAccessBlockConfiguration: {
      BlockPublicAcls: true,
      BlockPublicPolicy: true,
      IgnorePublicAcls: true,
      RestrictPublicBuckets: true,
    },
    BucketEncryption: Match.objectLike({
      ServerSideEncryptionConfiguration: [Match.objectLike({ ServerSideEncryptionByDefault: { SSEAlgorithm: 'AES256' } })],
    }),
  });
  template.hasResource('AWS::S3::Bucket', { DeletionPolicy: 'Retain', UpdateReplacePolicy: 'Retain' });
  template.hasResourceProperties('AWS::S3::BucketPolicy', {
    PolicyDocument: Match.objectLike({
      Statement: Match.arrayWith([
        Match.objectLike({ Effect: 'Deny', Condition: { Bool: { 'aws:SecureTransport': 'false' } } }),
      ]),
    }),
  });
});

test('CloudFront: reads the bucket through origin access control, HTTPS only, single-page app fallback', () => {
  const { template } = hosting();
  template.resourceCountIs('AWS::CloudFront::OriginAccessControl', 1);
  template.hasResourceProperties('AWS::CloudFront::Distribution', {
    DistributionConfig: Match.objectLike({
      DefaultRootObject: 'index.html',
      PriceClass: 'PriceClass_100',
      DefaultCacheBehavior: Match.objectLike({ ViewerProtocolPolicy: 'redirect-to-https' }),
      CustomErrorResponses: [
        Match.objectLike({ ErrorCode: 403, ResponseCode: 200, ResponsePagePath: '/index.html' }),
        Match.objectLike({ ErrorCode: 404, ResponseCode: 200, ResponsePagePath: '/index.html' }),
      ],
    }),
  });
});

test('BFF: .NET 10 on arm64, no VPC, own logs only, Function URL that allows only the UI address', () => {
  const { template } = hosting();
  template.hasResourceProperties('AWS::Lambda::Function', {
    FunctionName: 'loanlytic-dev-bff',
    Runtime: 'dotnet10',
    Architectures: ['arm64'],
    MemorySize: 512,
    Timeout: 30,
    VpcConfig: Match.absent(),
  });
  // The BFF owns CORS. CORS on the URL as well adds a second Access-Control-Allow-Origin header (#412).
  template.hasResourceProperties('AWS::Lambda::Url', {
    AuthType: 'NONE',
    Cors: Match.absent(),
  });
  const fn = Object.values(template.findResources('AWS::Lambda::Function'))
    .find((resource) => (resource as { Properties: { FunctionName?: string } }).Properties.FunctionName === 'loanlytic-dev-bff') as {
    Properties: { Environment: { Variables: Record<string, unknown> } };
  };
  const origins = JSON.stringify(fn.Properties.Environment.Variables['Forge__Cors__AllowedOrigins__0']);
  assert.ok(origins.includes('https://') && origins.includes('UiDistribution') && origins.includes('DomainName'), 'the allowed origin is the CloudFront address');
  assert.ok(!origins.includes('*'), 'no wildcard origin');
  assert.equal(fn.Properties.Environment.Variables['Forge__Cors__AllowedOrigins__1'], undefined, 'exactly one allowed origin');
});

test('BFF monitoring: alarms on failed invocations and 5xx, emailed to the owner; saved queries on the BFF log group', () => {
  const { template, inputs } = hosting();
  template.hasResourceProperties('AWS::SNS::Topic', { TopicName: 'loanlytic-dev-bff-alarms' });
  template.hasResourceProperties('AWS::SNS::Subscription', { Protocol: 'email', Endpoint: inputs.owner });
  template.hasResourceProperties('AWS::CloudWatch::Alarm', {
    AlarmName: 'loanlytic-dev-bff-errors',
    MetricName: 'Errors',
    Namespace: 'AWS/Lambda',
    Threshold: 1,
    Period: 300,
    TreatMissingData: 'notBreaching',
    AlarmActions: [Match.anyValue()],
    OKActions: [Match.anyValue()],
  });
  template.hasResourceProperties('AWS::CloudWatch::Alarm', {
    AlarmName: 'loanlytic-dev-bff-5xx',
    MetricName: 'Url5xxCount',
    Namespace: 'AWS/Lambda',
    // The only dimension Lambda publishes Function URL metrics with on their own.
    Dimensions: [{ Name: 'FunctionName', Value: Match.anyValue() }],
    Threshold: 5,
    AlarmActions: [Match.anyValue()],
  });
  const queries = Object.values(template.findResources('AWS::Logs::QueryDefinition')) as Array<{
    Properties: { Name: string; QueryString: string; LogGroupNames: unknown[] };
  }>;
  assert.deepEqual(queries.map((q) => q.Properties.Name).sort(), [
    'pervaxis/loanlytic-dev/bff/by-correlation-id',
    'pervaxis/loanlytic-dev/bff/by-user',
    'pervaxis/loanlytic-dev/bff/errors-and-exceptions',
    'pervaxis/loanlytic-dev/bff/failed-requests',
    'pervaxis/loanlytic-dev/bff/slow-requests',
  ]);
  for (const query of queries) {
    assert.equal(query.Properties.LogGroupNames.length, 1, `${query.Properties.Name} reads only the BFF log group`);
  }
  assert.ok(queries.some((q) => q.Properties.QueryString.includes('CorrelationId = ')), 'correlation ID query');
});

test('no logical ID in any stack contains the owner email (plan artifacts are public)', () => {
  const { inputs, templates } = build('dev', { monthlyBudget: '50' }, true, true);
  const compact = (value: string) => value.toLowerCase().replace(/[^a-z0-9]/g, '');
  const local = compact(inputs.owner.split('@')[0] ?? inputs.owner);
  for (const { name, template } of templates) {
    for (const logicalId of Object.keys(template.toJSON().Resources ?? {})) {
      assert.ok(!compact(logicalId).includes(local), `${name}/${logicalId} contains the owner email`);
    }
  }
});

test('deploy roles: each trusts one repository and the GitHub environment named like the environment', () => {
  for (const environment of ENVIRONMENTS) {
    const { template, inputs } = hosting(environment);
    const repositories = printRepositories(inputs);
    for (const [name, repository] of [
      [`loanlytic-${environment}-bff-deploy`, repositories.bff],
      [`loanlytic-${environment}-ui-deploy`, repositories.ui],
    ] as const) {
      const [statement] = roleByName(template, name).Properties.AssumeRolePolicyDocument.Statement;
      assert.equal(statement!['Action'], 'sts:AssumeRoleWithWebIdentity');
      const repoName = repository.split('/')[1];
      // Both GitHub subject forms (issue #380): the old name-only one and the immutable one with the org ID pinned.
      assert.deepEqual(statement!['Condition'], {
        StringEquals: { 'token.actions.githubusercontent.com:aud': 'sts.amazonaws.com' },
        StringLike: {
          'token.actions.githubusercontent.com:sub': [
            `repo:${repository}:environment:${environment}`,
            `repo:clarivex-studio@369545393/${repoName}@*:environment:${environment}`,
          ],
        },
      });
    }
  }
  // The wildcard covers only the repository ID: another repository name, organization or environment does not match.
  const [bffLegacy, bffImmutable] = trustedSubjects('clarivex-studio/loanlytic-bff', 'dev');
  assert.equal(bffLegacy, 'repo:clarivex-studio/loanlytic-bff:environment:dev');
  assert.ok(likeMatches(bffImmutable!, 'repo:clarivex-studio@369545393/loanlytic-bff@1503945316:environment:dev'));
  assert.ok(!likeMatches(bffImmutable!, 'repo:clarivex-studio@369545393/loanlytic-ui@1503945316:environment:dev'));
  assert.ok(!likeMatches(bffImmutable!, 'repo:clarivex-studio@999/loanlytic-bff@1503945316:environment:dev'));
  assert.ok(!likeMatches(bffImmutable!, 'repo:clarivex-studio@369545393/loanlytic-bff@1503945316:environment:prod'));
  assert.ok(!likeMatches(bffImmutable!, 'repo:clarivex-studio@369545393/loanlytic-bff@1:environment:dev:x'));
  assert.deepEqual(printRepositories({ domain: 'loanlytic' }), {
    bff: 'clarivex-studio/loanlytic-bff',
    ui: 'clarivex-studio/loanlytic-ui',
  });
});

test('deploy role permissions: the BFF role updates one function; the UI role writes one bucket and invalidates one distribution; both read only their own SSM values', () => {
  const { template } = hosting();
  const policies = Object.values(template.findResources('AWS::IAM::Policy')) as Array<{
    Properties: { Roles: Array<{ Ref: string }>; PolicyDocument: { Statement: Array<{ Action: string | string[]; Resource: unknown }> } };
  }>;
  const forRole = (prefix: string) => {
    const found = policies.filter((p) => p.Properties.Roles.some((r) => r.Ref.startsWith(prefix)));
    assert.equal(found.length, 1, `${prefix} has one policy`);
    return found[0]!.Properties.PolicyDocument.Statement;
  };
  const actionsOf = (statements: Array<{ Action: string | string[] }>) =>
    statements.flatMap((s) => (Array.isArray(s.Action) ? s.Action : [s.Action])).sort();

  assert.deepEqual(actionsOf(forRole('BffDeployRole')), [
    'lambda:GetFunction',
    'lambda:GetFunctionConfiguration',
    'lambda:PublishVersion',
    'lambda:UpdateFunctionCode',
    'lambda:UpdateFunctionConfiguration',
    'ssm:GetParameter',
    'ssm:GetParameters',
  ]);
  assert.deepEqual(actionsOf(forRole('UiDeployRole')), [
    'cloudfront:CreateInvalidation',
    'cloudfront:GetInvalidation',
    's3:DeleteObject',
    's3:GetObject',
    's3:ListBucket',
    's3:PutObject',
    'ssm:GetParameter',
    'ssm:GetParameters',
  ]);
  for (const prefix of ['BffDeployRole', 'UiDeployRole']) {
    for (const statement of forRole(prefix)) {
      assert.notEqual(statement.Resource, '*', `${prefix} never uses a wildcard resource`);
    }
  }
});

test('SSM parameters: the hosting contract the pipelines and Forge read', () => {
  const { template, inputs } = hosting();
  for (const name of [
    'ui-url',
    'ui-bucket',
    'ui-distribution-id',
    'bff-url',
    'bff-function-name',
    'bff-deploy-role-arn',
    'ui-deploy-role-arn',
  ]) {
    template.hasResourceProperties('AWS::SSM::Parameter', { Name: parameterPath(inputs, 'hosting', name) });
  }
});

test('the Hosting stack has termination protection in prod only', () => {
  for (const environment of ENVIRONMENTS) {
    const built = build(environment);
    assert.equal(built.stacks.hosting.terminationProtection, environment === 'prod');
  }
});

test('deploy roles read SSM only under their own domain and environment', () => {
  const { template, inputs } = hosting();
  const policies = Object.values(template.findResources('AWS::IAM::Policy')) as Array<{
    Properties: { Roles: Array<{ Ref: string }>; PolicyDocument: { Statement: Array<{ Action: string | string[]; Resource: unknown }> } };
  }>;
  for (const prefix of ['BffDeployRole', 'UiDeployRole']) {
    const policy = policies.find((p) => p.Properties.Roles.some((r) => r.Ref.startsWith(prefix)))!;
    const ssm = policy.Properties.PolicyDocument.Statement.filter((s) => JSON.stringify(s.Action).includes('ssm:'));
    assert.equal(ssm.length, 1, `${prefix} has one SSM statement`);
    const resource = JSON.stringify(ssm[0]!.Resource);
    assert.ok(resource.includes(`:parameter${parameterPath(inputs, '*')}`), `${prefix} reads only ${parameterPath(inputs, '*')}`);
    assert.ok(!JSON.stringify(ssm[0]!.Action).includes('Put'), `${prefix} cannot write SSM`);
  }
});

test('BFF Lambda: Press Infra owns the handler and settings; no database settings without a database', () => {
  const { template } = hosting();
  const fn = Object.values(template.findResources('AWS::Lambda::Function')).find(
    (resource) => resource['Properties']['FunctionName'] === 'loanlytic-dev-bff',
  );
  assert.ok(fn, 'BFF function');
  assert.equal(fn['Properties']['Handler'], 'Pervaxis.Bff');
  const variables = fn['Properties']['Environment']['Variables'] as Record<string, unknown>;
  assert.equal(variables['ASPNETCORE_ENVIRONMENT'], 'Production');
  assert.equal(variables['Forge__Secrets__UseSecretsManager'], 'false');
  assert.equal(variables['OpenTelemetry__Enabled'], 'false');
  // Lambda already ships stdout to the log group; the in-process sink failed on every request without extra rights.
  assert.equal(variables['Serilog__CloudWatch__Enabled'], 'false');
  assert.ok(JSON.stringify(variables['Forge__Cors__AllowedOrigins__0']).includes('UiDistribution'), 'CORS is the hosted UI');
  assert.ok(variables['Usage__TableName'], 'usage table name');
  assert.equal(variables['Chat__ModelId'], CHAT.modelId, 'the BFF calls the model it is allowed to call');
  for (const key of ['ConnectionStrings__Default', 'Forge__Database__SecretId', 'Forge__Database__MigrateOnStartup']) {
    assert.equal(variables[key], undefined, `${key} only with a database`);
  }
});

test('BFF Lambda with the dev database: connection without a password, its secret, startup migrations', () => {
  const stacks = buildPressInfra(new App(), sampleInputs('dev'), undefined, { allowedSourceCidrs: [], publicAccess: true });
  const template = Template.fromStack(stacks.hosting);
  const fn = Object.values(template.findResources('AWS::Lambda::Function')).find(
    (resource) => resource['Properties']['FunctionName'] === 'loanlytic-dev-bff',
  );
  assert.ok(fn, 'BFF function');
  const variables = fn['Properties']['Environment']['Variables'] as Record<string, unknown>;
  const connection = JSON.stringify(variables['ConnectionStrings__Default']);
  assert.ok(connection.includes('SSL Mode=Require'), 'TLS');
  assert.ok(!/password/i.test(connection), 'no password in the connection string');
  assert.ok(JSON.stringify(variables['Forge__Database__SecretId']).includes('MasterUserSecret'), 'the RDS-managed secret');
  assert.equal(variables['Forge__Database__MigrateOnStartup'], 'true');

  const policies = JSON.stringify(template.findResources('AWS::IAM::Policy'));
  assert.ok(policies.includes('secretsmanager:GetSecretValue'), 'reads the database secret');
  assert.ok(policies.includes('dynamodb:PutItem'), 'writes the usage table');
  const findings = [
    ...Annotations.fromStack(stacks.hosting).findError('*', Match.stringLikeRegexp('AwsSolutions-.*')),
    ...Annotations.fromStack(stacks.hosting).findWarning('*', Match.stringLikeRegexp('AwsSolutions-.*')),
  ];
  assert.deepEqual(findings, []);
});

test('BFF role: invokes only the chat model, through its inference profile, with no wildcards', () => {
  const { template } = hosting();
  const policies = Object.values(template.findResources('AWS::IAM::Policy')) as Array<{
    Properties: {
      Roles: Array<{ Ref: string }>;
      PolicyDocument: { Statement: Array<{ Action: string | string[]; Resource: unknown; Condition?: Record<string, Record<string, unknown>> }> };
    };
  }>;
  const bff = policies.filter((p) => p.Properties.Roles.some((r) => r.Ref.startsWith('BffRole')));
  assert.equal(bff.length, 1, 'the BFF role has one policy');
  const bedrock = bff[0]!.Properties.PolicyDocument.Statement.filter((s) =>
    (Array.isArray(s.Action) ? s.Action : [s.Action]).some((a) => a.startsWith('bedrock:')));
  assert.equal(bedrock.length, 2, 'profile statement and foundation-model statement');
  for (const statement of bedrock) {
    assert.equal(statement.Action, 'bedrock:InvokeModel', 'only InvokeModel (Converse)');
  }

  const resources = (statement: { Resource: unknown }) => {
    const list = Array.isArray(statement.Resource) ? statement.Resource : [statement.Resource];
    return list.map((r) => JSON.stringify(r));
  };
  const [profile, models] = bedrock[0]!.Condition ? [bedrock[1]!, bedrock[0]!] : [bedrock[0]!, bedrock[1]!];
  const profileArn = resources(profile);
  assert.equal(profileArn.length, 1, 'one inference profile');
  assert.ok(profileArn[0]!.includes(`:inference-profile/${CHAT.modelId}`), 'the configured profile');

  const modelArns = resources(models);
  assert.deepEqual(
    modelArns.map((arn) => /bedrock:([a-z0-9-]+)::foundation-model\/(.+?)"/.exec(arn)?.slice(1).join(' ')).sort(),
    CHAT.modelRegions.map((region) => `${region} ${CHAT.foundationModelId}`).sort(),
    'the foundation model in each region the profile routes to',
  );
  const condition = JSON.stringify(models.Condition?.['StringEquals']?.['bedrock:InferenceProfileArn']);
  assert.ok(condition.includes(`:inference-profile/${CHAT.modelId}`), 'foundation models only through the profile');

  for (const arn of [...profileArn, ...modelArns]) {
    assert.ok(!arn.replace(/"Ref":"AWS::[A-Za-z]+"/g, '').includes('*'), `no wildcard in ${arn}`);
  }
});