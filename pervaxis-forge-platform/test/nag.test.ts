import assert from 'node:assert/strict';
import { test } from 'node:test';
import { App, Aspects, Stack } from 'aws-cdk-lib';
import { Annotations, Match } from 'aws-cdk-lib/assertions';
import { Bucket } from 'aws-cdk-lib/aws-s3';
import { AwsSolutionsChecks } from 'cdk-nag';
import { build } from './support';

test('cdk-nag is active: a bucket without TLS enforcement is reported', () => {
  const app = new App();
  const stack = new Stack(app, 'Unsafe');
  new Bucket(stack, 'Unsafe');
  Aspects.of(app).add(new AwsSolutionsChecks());
  const annotations = Annotations.fromStack(stack);
  const findings = [
    ...annotations.findError('*', Match.stringLikeRegexp('AwsSolutions-S10.*')),
    ...annotations.findWarning('*', Match.stringLikeRegexp('AwsSolutions-S10.*')),
  ];
  assert.ok(findings.length > 0, 'Expected cdk-nag to report AwsSolutions-S10.');
});

/** cdk-nag (AWS Solutions rules) runs on every stack. Accepted exceptions are in code with a written reason. */
test('no cdk-nag errors or warnings', () => {
  for (const stack of Object.values(build().stacks)) {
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
});
