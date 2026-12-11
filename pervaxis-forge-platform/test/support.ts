import { App } from 'aws-cdk-lib';
import { Template } from 'aws-cdk-lib/assertions';
import { buildForgePlatform, type ForgePlatformStacks } from '../lib/forge-platform';

export interface Built {
  readonly stacks: ForgePlatformStacks;
  readonly templates: ReadonlyArray<{ readonly name: string; readonly template: Template }>;
}

let cached: Built | undefined;

/** Builds all stacks exactly as the CDK app does, including tags and cdk-nag checks. Built once per test run. */
export function build(): Built {
  if (!cached) {
    const stacks = buildForgePlatform(new App());
    cached = {
      stacks,
      templates: Object.values(stacks).map((stack) => ({ name: stack.stackName, template: Template.fromStack(stack) })),
    };
  }
  return cached;
}
