/**
 * Fixed settings per environment (spec R5, R6). Values come only from this table, never from free-form inputs.
 */
import type { EnvironmentName } from './inputs';

export interface EnvironmentSettings {
  /** CloudFormation stack termination protection (R5.2). */
  readonly stackTerminationProtection: boolean;
  /** DynamoDB table deletion protection: the table cannot be deleted until this is turned off. */
  readonly tableDeletionProtection: boolean;
  /** Cognito user pool deletion protection (decided 2026-12-15: prod only). */
  readonly userPoolDeletionProtection: boolean;
}

export const ENVIRONMENT_SETTINGS: Readonly<Record<EnvironmentName, EnvironmentSettings>> = {
  dev: { stackTerminationProtection: false, tableDeletionProtection: false, userPoolDeletionProtection: false },
  stage: { stackTerminationProtection: false, tableDeletionProtection: true, userPoolDeletionProtection: false },
  prod: { stackTerminationProtection: true, tableDeletionProtection: true, userPoolDeletionProtection: true },
};

/**
 * Identity settings (spec R4.2, decided 2026-12-15). Only a PlatformAdmin creates TenantAdmins, and only a
 * TenantAdmin creates other users: the print's admin backend enforces that. Press Infra creates the groups and the
 * first PlatformAdmin, with no self sign-up.
 */
export const IDENTITY = {
  groups: { platformAdmin: 'PlatformAdmin', tenantAdmin: 'TenantAdmin', tenantUser: 'TenantUser' },
  platformAdminEmail: 'platformadmin@clarivex.tech',
  passwordMinLength: 12,
} as const;

/**
 * Hosting settings (issue #291). Sizes are the minimum; the print repos live in the GitHub organization below, named
 * <domain>-bff and <domain>-ui, and deploy from the GitHub environment named like the Press Infra environment.
 */
export const HOSTING = {
  githubOrganization: 'clarivex-studio',
  /** GitHub's numeric ID of the organization; part of the immutable OIDC subject and never changes. */
  githubOrganizationId: '369545393',
  bffMemoryMb: 512,
  bffTimeoutSeconds: 30,
  /** BFF alarms (issue #422): any failed invocation, and repeated 5xx responses, within 5 minutes. */
  alarmErrorsPer5Minutes: 1,
  alarm5xxPer5Minutes: 5,
  /**
   * The BFF's Lambda handler: the assembly name every REST print builds (issue #382). Press Infra owns it, so an
   * infrastructure update never resets it; the print's pipeline uploads only the code.
   */
  bffHandler: 'Pervaxis.Bff',
} as const;