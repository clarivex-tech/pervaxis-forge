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

/**
 * The chat model the BFF calls (issue #428). Press Infra sets it on the BFF and grants exactly this model, so the
 * model called and the model allowed cannot drift apart. It is a cross-region inference profile: Bedrock may serve a
 * call from any of the regions below, and each needs the foundation model allowed. Read them with
 * `aws bedrock get-inference-profile --inference-profile-identifier <modelId>` when the model changes.
 */
export const CHAT = {
  modelId: 'us.amazon.nova-micro-v1:0',
  foundationModelId: 'amazon.nova-micro-v1:0',
  modelRegions: ['us-east-1', 'us-east-2', 'us-west-2'],
} as const;