import assert from 'node:assert/strict';
import { test } from 'node:test';
import { App, Aspects, Stack } from 'aws-cdk-lib';
import { Annotations, Match } from 'aws-cdk-lib/assertions';
import { AttributeType, Table } from 'aws-cdk-lib/aws-dynamodb';
import { AwsSolutionsChecks } from 'cdk-nag';
import { build, ENVIRONMENTS } from './support';

test('cdk-nag is active: a table without point-in-time recovery is reported', () => {
  const app = new App();
  const stack = new Stack(app, 'Unsafe');
  new Table(stack, 'Unsafe', { partitionKey: { name: 'id', type: AttributeType.STRING } });
  Aspects.of(app).add(new AwsSolutionsChecks());
  const annotations = Annotations.fromStack(stack);
  const findings = [
    ...annotations.findError('*', Match.stringLikeRegexp('AwsSolutions-DDB3.*')),
    ...annotations.findWarning('*', Match.stringLikeRegexp('AwsSolutions-DDB3.*')),
  ];
  assert.ok(findings.length > 0, 'Expected cdk-nag to report AwsSolutions-DDB3.');
});

/**
 * cdk-nag (AWS Solutions rules) runs on every stack (spec R11.2). Any error or warning fails the build. An accepted
 * exception must be added in code with `NagSuppressions` and a written reason.
 */
for (const environment of ENVIRONMENTS) {
  test(`${environment}: no cdk-nag errors or warnings`, () => {
    for (const options of [undefined, { monthlyBudget: '50' }]) {
      const { stacks } = build(environment, options, environment === 'dev' && !!options, !!options);
      for (const stack of Object.values(stacks)) {
        const annotations = Annotations.fromStack(stack);
        const findings = [
          ...annotations.findError('*', Match.stringLikeRegexp('AwsSolutions-.*')),
          ...annotations.findWarning('*', Match.stringLikeRegexp('AwsSolutions-.*')),
        ];
        assert.deepEqual(
          findings.map((finding) => `${finding.id}: ${String(finding.entry.data)}`),
          [],
          `${stack.stackName} has cdk-nag findings.`,
        );
      }
    }
  });
}
