// Copyright © Clarivex Technologies. All rights reserved.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { App } from 'aws-cdk-lib';
import { Annotations, Match, Template } from 'aws-cdk-lib/assertions';
import { InputValidationError, parseDatabaseCidrs, parseDatabaseOptIn, parseDatabasePublicAccess } from '../lib/config/inputs';
import { buildPressInfra } from '../lib/press-infra';
import { build, sampleInputs } from './support';

test('database is opt-in and limited to dev', () => {
  assert.equal(parseDatabaseOptIn(undefined, 'dev'), false);
  assert.equal(parseDatabaseOptIn('false', 'dev'), false);
  assert.equal(parseDatabaseOptIn('true', 'dev'), true);
  assert.throws(() => parseDatabaseOptIn('yes', 'dev'), InputValidationError);
  for (const environment of ['stage', 'prod'] as const) {
    assert.throws(() => parseDatabaseOptIn('true', environment), InputValidationError);
    assert.throws(() => buildPressInfra(new App(), sampleInputs(environment), undefined, { allowedSourceCidrs: [] }));
  }
  assert.equal(build().stacks.database, undefined);
});

test('database uses protected single-AZ PostgreSQL and publishes only the secret ARN', () => {
  const { stacks } = build('dev', undefined, true);
  assert.ok(stacks.database);
  const template = Template.fromStack(stacks.database);
  template.hasResource('AWS::RDS::DBInstance', {
    DeletionPolicy: 'Snapshot',
    UpdateReplacePolicy: 'Snapshot',
    Properties: {
      Engine: 'postgres',
      DBInstanceClass: { Ref: 'InstanceClass' },
      MultiAZ: false,
      PubliclyAccessible: true,
      ManageMasterUserPassword: true,
      MasterUserPassword: Match.absent(),
      StorageEncrypted: true,
      DeletionProtection: true,
      BackupRetentionPeriod: 7,
    },
  });
  template.hasResourceProperties('AWS::RDS::DBParameterGroup', {
    Parameters: { 'rds.force_ssl': '1' },
  });
  template.hasResourceProperties('AWS::SSM::Parameter', {
    Name: '/pervaxis/loanlytic/dev/db/secret-arn',
    Value: { 'Fn::GetAtt': [Match.stringLikeRegexp('^Database'), 'MasterUserSecret.SecretArn'] },
  });
  for (const name of ['endpoint', 'port', 'name']) {
    template.hasResourceProperties('AWS::SSM::Parameter', { Name: `/pervaxis/loanlytic/dev/db/${name}` });
  }
  const findings = [
    ...Annotations.fromStack(stacks.database).findError('*', Match.stringLikeRegexp('AwsSolutions-.*')),
    ...Annotations.fromStack(stacks.database).findWarning('*', Match.stringLikeRegexp('AwsSolutions-.*')),
  ];
  assert.deepEqual(findings, []);
});

test('synthesis CIDRs default to no ingress and reject invalid or excessive lists', () => {
  const { stacks } = build('dev', undefined, true);
  assert.ok(stacks.database);
  const template = Template.fromStack(stacks.database);
  assert.deepEqual(parseDatabaseCidrs(undefined), []);
  for (const value of ['', '192.0.2.0/24', '192.0.2.1/32,198.51.100.0/24', Array(5).fill('192.0.2.0/24').join(',')]) {
    assert.doesNotThrow(() => parseDatabaseCidrs(value));
  }
  for (const value of ['0.0.0.0/0', '192.0.2.0/0', '::/0', '256.0.0.1/24', '192.0.2.0/33',
    '192.0.2.0/24,', Array(6).fill('192.0.2.0/24').join(',')]) {
    assert.throws(() => parseDatabaseCidrs(value), InputValidationError);
  }
  template.resourceCountIs('AWS::EC2::SecurityGroupIngress', 0);
  const app = new App();
  const configured = buildPressInfra(app, sampleInputs(), undefined, {
    allowedSourceCidrs: ['192.0.2.0/24', '198.51.100.0/24'],
  }).database;
  assert.ok(configured);
  const ingress = Template.fromStack(configured).findResources('AWS::EC2::SecurityGroupIngress');
  assert.equal(Object.keys(ingress).length, 2);
  for (const rule of Object.values(ingress)) {
    assert.equal(rule['Properties']['FromPort'], 15432);
    assert.equal(rule['Properties']['ToPort'], 15432);
  }
  assert.deepEqual(Object.values(ingress).map((rule) => rule['Properties']['CidrIp']),
    ['192.0.2.0/24', '198.51.100.0/24']);
  const findings = [
    ...Annotations.fromStack(configured).findError('*', Match.stringLikeRegexp('AwsSolutions-.*')),
    ...Annotations.fromStack(configured).findWarning('*', Match.stringLikeRegexp('AwsSolutions-.*')),
  ];
  assert.deepEqual(findings, []);
  template.hasResourceProperties('AWS::EC2::SecurityGroup', { SecurityGroupIngress: Match.absent() });
});

test('public access for the hosted BFF: one TLS-only port open to any IPv4 address, and only when asked', () => {
  assert.equal(parseDatabasePublicAccess(undefined, true), false);
  assert.equal(parseDatabasePublicAccess('true', true), true);
  assert.throws(() => parseDatabasePublicAccess('true', false), InputValidationError);
  assert.throws(() => parseDatabasePublicAccess('yes', true), InputValidationError);

  const open = buildPressInfra(new App(), sampleInputs(), undefined, { allowedSourceCidrs: [], publicAccess: true }).database;
  assert.ok(open);
  const ingress = Object.values(Template.fromStack(open).findResources('AWS::EC2::SecurityGroupIngress'));
  assert.equal(ingress.length, 1);
  assert.equal(ingress[0]!['Properties']['CidrIp'], '0.0.0.0/0');
  assert.equal(ingress[0]!['Properties']['FromPort'], 15432);
  assert.equal(ingress[0]!['Properties']['ToPort'], 15432);
  Template.fromStack(open).hasResourceProperties('AWS::RDS::DBParameterGroup', { Parameters: { 'rds.force_ssl': '1' } });
  const findings = [
    ...Annotations.fromStack(open).findError('*', Match.stringLikeRegexp('AwsSolutions-.*')),
    ...Annotations.fromStack(open).findWarning('*', Match.stringLikeRegexp('AwsSolutions-.*')),
  ];
  assert.deepEqual(findings, []);
});
