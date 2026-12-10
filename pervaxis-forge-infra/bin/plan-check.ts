#!/usr/bin/env node
/**
 * Usage: node dist/bin/plan-check.js <cdk-diff-output-file> [<plan-json-output-file>]
 * Writes the plan as JSON (to the second argument, or stdout) and prints a one-line summary to stderr.
 * Exit code 0 when the plan was read, 2 when the input file is missing.
 */
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { checkPlan, summarize } from '../lib/plan/plan-check';

const [diffFile, outFile] = process.argv.slice(2);
if (!diffFile || !existsSync(diffFile)) {
  console.error(`Usage: plan-check <cdk-diff-output-file> [<plan-json-output-file>] (file not found: ${diffFile ?? ''})`);
  process.exit(2);
}

const plan = checkPlan(readFileSync(diffFile, 'utf8'));
const json = JSON.stringify(plan, null, 2);
if (outFile) {
  writeFileSync(outFile, json + '\n', 'utf8');
} else {
  process.stdout.write(json + '\n');
}
console.error(summarize(plan));
