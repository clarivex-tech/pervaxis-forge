import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Match, Template } from 'aws-cdk-lib/assertions';
import { USAGE_TABLE_KEYS } from '../lib/stacks/chat-stack';
import { build, ENVIRONMENTS } from './support';

const chatTemplate = (environment: (typeof ENVIRONMENTS)[number]): Template => {
  const { stacks } = build(environment);
  return Template.fromStack(stacks.chat);
};

test('usage table has the keys Genesis requires, on-demand billing and encryption', () => {
  const template = chatTemplate('dev');
  template.resourceCountIs('AWS::DynamoDB::Table', 1);
  template.hasResourceProperties('AWS::DynamoDB::Table', {
    TableName: 'loanlytic-dev-usage',
    BillingMode: 'PAY_PER_REQUEST',
    KeySchema: [
      { AttributeName: USAGE_TABLE_KEYS.partitionKey, KeyType: 'HASH' },
      { AttributeName: USAGE_TABLE_KEYS.sortKey, KeyType: 'RANGE' },
    ],
    AttributeDefinitions: Match.arrayWith([
      { AttributeName: 'tenantId', AttributeType: 'S' },
      { AttributeName: 'meterMonth', AttributeType: 'S' },
    ]),
    // SSEEnabled true without a key ID means the AWS-managed KMS key (aws/dynamodb).
    SSESpecification: { SSEEnabled: true, KMSMasterKeyId: Match.absent() },
    PointInTimeRecoverySpecification: { PointInTimeRecoveryEnabled: true },
  });
});

for (const environment of ENVIRONMENTS) {
  test(`${environment}: usage table is retained when the stack is deleted or the table is replaced`, () => {
    chatTemplate(environment).hasResource('AWS::DynamoDB::Table', {
      DeletionPolicy: 'Retain',
      UpdateReplacePolicy: 'Retain',
    });
  });
}

test('deletion protection is off in dev and on in stage and prod', () => {
  const protection = (environment: (typeof ENVIRONMENTS)[number]) => {
    const tables = chatTemplate(environment).findResources('AWS::DynamoDB::Table');
    return Object.values(tables)[0]?.['Properties']?.['DeletionProtectionEnabled'] === true;
  };
  assert.equal(protection('dev'), false);
  assert.equal(protection('stage'), true);
  assert.equal(protection('prod'), true);
});

test('stack termination protection is on only in prod', () => {
  for (const environment of ENVIRONMENTS) {
    assert.equal(build(environment).stacks.chat.terminationProtection, environment === 'prod', environment);
  }
});

test('table name is published to SSM under the domain and environment', () => {
  const template = chatTemplate('stage');
  template.resourceCountIs('AWS::SSM::Parameter', 1);
  template.hasResourceProperties('AWS::SSM::Parameter', {
    Name: '/pervaxis/loanlytic/stage/chat/usage-table',
    Type: 'String',
    Tier: 'Standard',
    Value: { Ref: Match.stringLikeRegexp('^UsageTable') },
  });
});

test('stack name and target account come from the inputs', () => {
  const { stacks } = build('prod');
  assert.equal(stacks.chat.stackName, 'PressInfra-loanlytic-prod-Chat');
  assert.equal(stacks.chat.account, '123456789012');
  assert.equal(stacks.chat.region, 'us-east-1');
});
