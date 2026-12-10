/**
 * Standard tags (spec R3.2–R3.6). Applied once per stack with `Tags.of`, so every resource in the stack,
 * including resources added later, gets them. Resources never set these tags by hand.
 */
import { Tags } from 'aws-cdk-lib';
import type { IConstruct } from 'constructs';
import type { OnboardingInputs } from './inputs';
import { CONTRACT_VERSION, type StackArea } from './naming';

export const TAG_KEYS = {
  domain: 'pervaxis:domain',
  environment: 'pervaxis:environment',
  owner: 'pervaxis:owner',
  costCenter: 'pervaxis:cost-center',
  managedBy: 'pervaxis:managed-by',
  stack: 'pervaxis:stack',
  contractVersion: 'pervaxis:contract-version',
  dataClassification: 'pervaxis:data-classification',
} as const;

export const MANAGED_BY = 'press-infra';

export const DATA_CLASSIFICATIONS = ['internal', 'confidential', 'restricted'] as const;
export type DataClassification = (typeof DATA_CLASSIFICATIONS)[number];

/** The tags every taggable resource carries (R3.2). */
export function standardTags(inputs: OnboardingInputs, area: StackArea): Readonly<Record<string, string>> {
  return {
    [TAG_KEYS.domain]: inputs.domain,
    [TAG_KEYS.environment]: inputs.environment,
    [TAG_KEYS.owner]: inputs.owner,
    [TAG_KEYS.costCenter]: inputs.costCenter,
    [TAG_KEYS.managedBy]: MANAGED_BY,
    [TAG_KEYS.stack]: area,
    [TAG_KEYS.contractVersion]: CONTRACT_VERSION,
  };
}

/** Applies the standard tags to a scope and everything inside it. */
export function applyStandardTags(scope: IConstruct, inputs: OnboardingInputs, area: StackArea): void {
  for (const [key, value] of Object.entries(standardTags(inputs, area))) {
    Tags.of(scope).add(key, value);
  }
}

/** Marks a data resource with its classification (R3.5). Data resources default to `confidential`. */
export function classifyData(scope: IConstruct, classification: DataClassification = 'confidential'): void {
  Tags.of(scope).add(TAG_KEYS.dataClassification, classification);
}
