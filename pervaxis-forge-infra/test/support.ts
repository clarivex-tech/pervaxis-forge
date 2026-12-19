import { App } from 'aws-cdk-lib';
import { Template } from 'aws-cdk-lib/assertions';
import { ENVIRONMENTS, type EnvironmentName, type FoundationOptions, type OnboardingInputs } from '../lib/config/inputs';
import { buildPressInfra, type PressInfraStacks } from '../lib/press-infra';

export { ENVIRONMENTS };

export function sampleInputs(environment: EnvironmentName = 'dev'): OnboardingInputs {
  return {
    account: '123456789012',
    region: 'us-east-1',
    domain: 'loanlytic',
    environment,
    owner: 'ops@clarivex.tech',
    costCenter: 'CLV-LOAN',
    localPort: 4201,
  };
}

export interface Built {
  readonly inputs: OnboardingInputs;
  readonly stacks: PressInfraStacks;
  /** Every stack with its synthesized template. */
  readonly templates: ReadonlyArray<{ readonly name: string; readonly template: Template }>;
}

/** Builds all stacks exactly as the CDK app does, including tags and cdk-nag checks. */
export function build(environment: EnvironmentName = 'dev', foundation?: FoundationOptions, database = false, integrations = false): Built {
  const inputs = sampleInputs(environment);
  const stacks = buildPressInfra(new App(), inputs, foundation, database ? { allowedSourceCidrs: [] } : undefined, integrations);
  const templates = Object.values(stacks).map((stack) => ({
    name: stack.stackName,
    template: Template.fromStack(stack),
  }));
  return { inputs, stacks, templates };
}
