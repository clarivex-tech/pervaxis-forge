// Copyright © Clarivex Technologies. All rights reserved.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Template } from 'aws-cdk-lib/assertions';
import { InputValidationError, parseFoundationOptions } from '../lib/config/inputs';
import { CONTRACT_VERSION, parameterPath, resourceName } from '../lib/config/naming';
import { build, ENVIRONMENTS } from './support';

const parse = (foundation?: unknown, monthlyBudget?: unknown) =>
  parseFoundationOptions((key) => key === 'foundation' ? foundation : monthlyBudget);

test('Foundation is absent by default and rejects a budget without opt-in', () => {
  assert.equal(parse(), undefined);
  assert.equal(parse('false'), undefined);
  assert.equal(build().stacks.foundation, undefined);
  assert.throws(() => parse(undefined, '75'), InputValidationError);
  assert.throws(() => parse('false', '75'), InputValidationError);
  assert.throws(() => parse('yes'), InputValidationError);
});

test('Foundation budget defaults to 50 USD and validates explicit amounts', () => {
  assert.deepEqual(parse('true'), { monthlyBudget: '50' });
  assert.deepEqual(parse('true', '75.25'), { monthlyBudget: '75.25' });
  for (const invalid of ['', '0', '-1', '1.001', '1e3', 'abc', '1234567890123', null]) {
    assert.throws(() => parse('true', invalid), InputValidationError);
  }
});

test('opt-in Foundation has a monthly cost budget with both owner email alerts', () => {
  const { inputs, stacks } = build('dev', parse('true'));
  assert.ok(stacks.foundation);
  const template = Template.fromStack(stacks.foundation);
  template.resourceCountIs('AWS::Budgets::Budget', 1);
  template.hasResourceProperties('AWS::Budgets::Budget', {
    Budget: {
      BudgetName: resourceName(inputs, 'budget'),
      BudgetType: 'COST',
      TimeUnit: 'MONTHLY',
      BudgetLimit: { Amount: 50, Unit: 'USD' },
    },
    NotificationsWithSubscribers: [80, 100].map((threshold) => ({
      Notification: {
        NotificationType: 'ACTUAL',
        ComparisonOperator: 'GREATER_THAN',
        Threshold: threshold,
        ThresholdType: 'PERCENTAGE',
      },
      Subscribers: [{ SubscriptionType: 'EMAIL', Address: inputs.owner }],
    })),
  });
  const custom = build('dev', parse('true', '75.25')).stacks.foundation;
  assert.ok(custom);
  Template.fromStack(custom).hasResourceProperties('AWS::Budgets::Budget', {
    Budget: { BudgetLimit: { Amount: 75.25, Unit: 'USD' } },
  });
});

for (const environment of ENVIRONMENTS) {
  test(`${environment}: Foundation publishes the contract version and region and follows termination protection`, () => {
    const { inputs, stacks } = build(environment, parse('true'));
    assert.ok(stacks.foundation);
    assert.equal(stacks.foundation.terminationProtection, environment === 'prod');
    const template = Template.fromStack(stacks.foundation);
    template.resourceCountIs('AWS::SSM::Parameter', 2);
    template.hasResourceProperties('AWS::SSM::Parameter', {
      Name: parameterPath(inputs, 'contract-version'),
      Value: CONTRACT_VERSION,
    });
    template.hasResourceProperties('AWS::SSM::Parameter', {
      Name: parameterPath(inputs, 'region'),
      Value: inputs.region,
    });
  });
}
