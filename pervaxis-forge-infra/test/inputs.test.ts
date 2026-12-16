import assert from 'node:assert/strict';
import { test } from 'node:test';
import { DEFAULT_REGION, InputValidationError, parseInputs, type InputKey } from '../lib/config/inputs';
import { parameterPath, resourceName, stackName } from '../lib/config/naming';
import { sampleInputs } from './support';

const valid: Record<InputKey, string> = {
  account: '123456789012',
  region: 'us-east-1',
  domain: 'loanlytic',
  environment: 'dev',
  owner: 'ops@clarivex.tech',
  costCenter: 'CLV-LOAN',
  localPort: '4205',
};

const parse = (overrides: Partial<Record<InputKey, unknown>> = {}) =>
  parseInputs((key) => (key in overrides ? overrides[key] : valid[key]));

test('accepts valid inputs and trims spaces', () => {
  assert.deepEqual(parse({ domain: '  loanlytic ' }), { ...valid, domain: 'loanlytic', localPort: 4205 });
});

test('localPort defaults to 4201', () => {
  assert.equal(parse({ localPort: undefined }).localPort, 4201);
});

for (const port of ['80', 'abc', '70000', '4201.5']) {
  test(`rejects localPort "${port}"`, () => {
    assert.throws(() => parse({ localPort: port }), InputValidationError);
  });
}

test('region defaults to us-east-1', () => {
  assert.equal(parse({ region: undefined }).region, DEFAULT_REGION);
});

for (const [key, value] of [
  ['account', '12345'],
  ['account', '12345678901a'],
  ['region', 'useast1'],
  ['domain', 'Loanlytic'],
  ['domain', 'ab'],
  ['domain', '1loan'],
  ['domain', 'loan--lytic'],
  ['domain', 'loanlytic-'],
  ['domain', 'a'.repeat(31)],
  ['environment', 'production'],
  ['owner', 'not-an-email'],
  ['costCenter', 'CLV LOAN'],
  ['costCenter', ''],
] as const) {
  test(`rejects ${key} = "${value}"`, () => {
    assert.throws(
      () => parse({ [key]: value }),
      (error: unknown) => error instanceof InputValidationError && error.problems.some((p) => p.startsWith(key)),
    );
  });
}

test('reports every invalid input at once', () => {
  assert.throws(
    () => parse({ account: 'x', domain: 'X', owner: 'y' }),
    (error: unknown) => error instanceof InputValidationError && error.problems.length === 3,
  );
});

test('a missing required input is rejected', () => {
  assert.throws(() => parse({ costCenter: undefined }), InputValidationError);
});

test('names follow the naming rules', () => {
  const inputs = sampleInputs('dev');
  assert.equal(resourceName(inputs, 'usage'), 'loanlytic-dev-usage');
  assert.equal(stackName(inputs, 'chat'), 'PressInfra-loanlytic-dev-Chat');
  assert.equal(parameterPath(inputs, 'chat', 'usage-table'), '/pervaxis/loanlytic/dev/chat/usage-table');
});
