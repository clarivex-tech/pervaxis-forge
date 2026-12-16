import assert from 'node:assert/strict';
import { test } from 'node:test';
import { checkPlan, summarize } from '../lib/plan/plan-check';

// Real first-deploy diff from PressInfra-onboardtest-dev-Chat (account 083901560490).
const FIRST_DEPLOY = `
Stack PressInfra-onboardtest-dev-Chat (aws://083901560490/us-east-1)
[+] Description Description: Press Infra chat resources for onboardtest (dev).
Parameters
[+] Parameter BootstrapVersion BootstrapVersion: {"Type":"AWS::SSM::Parameter::Value<String>"}
Resources
[+] AWS::DynamoDB::Table UsageTable UsageTable28300137
[+] AWS::SSM::Parameter UsageTableName/Parameter UsageTableNameParameter0093BAD7
Outputs
[+] Output UsageTableNameOutput UsageTableNameOutput: {"Value":{"Ref":"UsageTable28300137"}}
✨  Number of stacks with differences: 1
`;

test('first deploy: changes, nothing at risk', () => {
  const plan = checkPlan(FIRST_DEPLOY);
  assert.equal(plan.hasChanges, true);
  assert.equal(plan.dataRisk, false);
  assert.deepEqual(plan.summary, { add: 2, modify: 0, remove: 0, replace: 0 });
  assert.deepEqual(
    plan.resources.map((r) => [r.change, r.type, r.logicalId, r.dataResource]),
    [
      ['add', 'AWS::DynamoDB::Table', 'UsageTable28300137', true],
      ['add', 'AWS::SSM::Parameter', 'UsageTableNameParameter0093BAD7', false],
    ],
  );
});

test('no differences', () => {
  const plan = checkPlan('Stack PressInfra-x-dev-Chat\nThere were no differences\n✨  Number of stacks with differences: 0');
  assert.equal(plan.hasChanges, false);
  assert.equal(plan.dataRisk, false);
  assert.equal(summarize(plan), 'No changes.');
});

test('a table replaced by a property change is a data risk', () => {
  const plan = checkPlan(`
Resources
[~] AWS::DynamoDB::Table UsageTable UsageTable28300137 replace
 └─ [~] TableName (requires replacement)
     ├─ [-] onboardtest-dev-usage
     └─ [+] onboardtest-dev-ledger
`);
  assert.equal(plan.dataRisk, true);
  assert.equal(plan.summary.replace, 1);
});

test('a property marked "requires replacement" sets replacement even without the resource marker', () => {
  const plan = checkPlan(`
[~] AWS::DynamoDB::Table UsageTable UsageTable28300137
 └─ [~] KeySchema (requires replacement)
`);
  assert.equal(plan.resources[0]?.replacement, true);
  assert.equal(plan.dataRisk, true);
});

test('removing a table is a data risk', () => {
  const plan = checkPlan('[-] AWS::DynamoDB::Table UsageTable UsageTable28300137 destroy');
  assert.equal(plan.dataRisk, true);
  assert.equal(plan.summary.remove, 1);
});

test('replacing a non-data resource is not a data risk', () => {
  const plan = checkPlan(`
[~] AWS::SSM::Parameter UsageTableName/Parameter UsageTableNameParameter0093BAD7 replace
 └─ [~] Name (requires replacement)
`);
  assert.equal(plan.dataRisk, false);
  assert.equal(plan.summary.replace, 1);
});

test('a plain table modification is not a data risk', () => {
  const plan = checkPlan(`
[~] AWS::DynamoDB::Table UsageTable UsageTable28300137
 └─ [~] Tags
`);
  assert.equal(plan.dataRisk, false);
  assert.deepEqual(plan.summary, { add: 0, modify: 1, remove: 0, replace: 0 });
});

test('colour codes are ignored', () => {
  const plan = checkPlan('\u001b[32m[+]\u001b[39m AWS::DynamoDB::Table UsageTable UsageTable28300137');
  assert.equal(plan.resources.length, 1);
});

test('the summary has counts only, no names', () => {
  const text = summarize(checkPlan(FIRST_DEPLOY));
  assert.equal(text, '2 to add, 0 to modify, 0 to replace, 0 to remove; no data at risk.');
  assert.ok(!text.includes('UsageTable'));
});

test('replacing a user pool is a data risk, but replacing its app client is not', () => {
  const pool = checkPlan(`
[~] AWS::Cognito::UserPool UserPool UserPool6BA7E5F2 replace
 └─ [~] Schema (requires replacement)
`);
  assert.equal(pool.dataRisk, true, 'every user would be deleted');
  assert.equal(pool.resources[0]?.dataResource, true);

  const client = checkPlan(`
[~] AWS::Cognito::UserPoolClient UserPool/UiClient UserPoolUiClientA1B2C3D4 replace
 └─ [~] ClientName (requires replacement)
`);
  assert.equal(client.dataRisk, false);
  assert.equal(client.resources[0]?.dataResource, false);

  assert.equal(checkPlan('[-] AWS::Cognito::UserPool UserPool UserPool6BA7E5F2 destroy').dataRisk, true);
});
