/**
 * Names for stacks, resources and published parameters (spec R3.1, R3.3, R7.1).
 * Keep every naming rule here so all stacks stay consistent.
 */
import type { OnboardingInputs } from './inputs';

/** The SSM parameter contract version (spec R7.3). Bump it only for a breaking change to a path. */
export const CONTRACT_VERSION = '1';

/** The stack areas. Each area is one CloudFormation stack (spec R4.6). */
export const STACK_AREAS = ['hosting', 'identity', 'chat', 'foundation', 'database', 'integrations'] as const;
export type StackArea = (typeof STACK_AREAS)[number];

/** `<domain>-<env>-<purpose>`, for example `loanlytic-dev-usage`. */
export function resourceName(inputs: OnboardingInputs, purpose: string): string {
  return `${inputs.domain}-${inputs.environment}-${purpose}`;
}

/** `PressInfra-<domain>-<env>-<Area>`, for example `PressInfra-loanlytic-dev-Chat`. */
export function stackName(inputs: OnboardingInputs, area: StackArea): string {
  return `PressInfra-${inputs.domain}-${inputs.environment}-${area.charAt(0).toUpperCase()}${area.slice(1)}`;
}

/** `/pervaxis/<domain>/<env>/<segments...>`, for example `/pervaxis/loanlytic/dev/chat/usage-table`. */
export function parameterPath(inputs: OnboardingInputs, ...segments: readonly string[]): string {
  return `/pervaxis/${inputs.domain}/${inputs.environment}/${segments.join('/')}`;
}
