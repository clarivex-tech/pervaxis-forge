// Copyright © Clarivex Technologies. All rights reserved.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Match, Template } from 'aws-cdk-lib/assertions';
import { InputValidationError, parseIntegrationsOptIn } from '../lib/config/inputs';
import { parameterPath } from '../lib/config/naming';
import { TAG_KEYS } from '../lib/config/tags';
import { build, ENVIRONMENTS } from './support';

test('integrations are opt-in and invalid opt-in values are rejected', () => {
  assert.equal(parseIntegrationsOptIn(undefined), false);
  assert.equal(parseIntegrationsOptIn('false'), false);
  assert.equal(parseIntegrationsOptIn('true'), true);
  assert.throws(() => parseIntegrationsOptIn('yes'), InputValidationError);
  assert.equal(build().stacks.integrations, undefined);
});

for (const environment of ENVIRONMENTS) {
  test(`${environment}: Frappe publishes only an uninitialized retained secret ARN and a parameterized URL`, () => {
    const { inputs, stacks } = build(environment, undefined, false, true);
    assert.ok(stacks.integrations);
    assert.equal(stacks.integrations.terminationProtection, environment === 'prod');
    const template = Template.fromStack(stacks.integrations);
    template.resourceCountIs('AWS::SecretsManager::Secret', 1);
    template.hasResource('AWS::SecretsManager::Secret', {
      DeletionPolicy: 'Retain',
      UpdateReplacePolicy: 'Retain',
      Properties: {
        SecretString: Match.absent(),
        GenerateSecretString: Match.absent(),
        Tags: Match.arrayWith([Match.objectLike({ Key: TAG_KEYS.dataClassification, Value: 'confidential' })]),
      },
    });
    template.resourceCountIs('AWS::SSM::Parameter', 2);
    template.hasResourceProperties('AWS::SSM::Parameter', {
      Name: parameterPath(inputs, 'integrations', 'frappe', 'secret-arn'),
      Value: { Ref: 'FrappeSecret' },
    });
    template.hasResourceProperties('AWS::SSM::Parameter', {
      Name: parameterPath(inputs, 'integrations', 'frappe', 'base-url'),
      Value: { Ref: 'FrappeBaseUrl' },
    });
    assert.equal(template.toJSON()['Parameters']['FrappeBaseUrl']['Default'], 'https://example.invalid');
    template.resourceCountIs('AWS::SecretsManager::RotationSchedule', 0);
  });
}
