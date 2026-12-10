/**
 * Fixed settings per environment (spec R5, R6). Values come only from this table, never from free-form inputs.
 */
import type { EnvironmentName } from './inputs';

export interface EnvironmentSettings {
  /** CloudFormation stack termination protection (R5.2). */
  readonly stackTerminationProtection: boolean;
  /** DynamoDB table deletion protection: the table cannot be deleted until this is turned off. */
  readonly tableDeletionProtection: boolean;
}

export const ENVIRONMENT_SETTINGS: Readonly<Record<EnvironmentName, EnvironmentSettings>> = {
  dev: { stackTerminationProtection: false, tableDeletionProtection: false },
  stage: { stackTerminationProtection: false, tableDeletionProtection: true },
  prod: { stackTerminationProtection: true, tableDeletionProtection: true },
};
