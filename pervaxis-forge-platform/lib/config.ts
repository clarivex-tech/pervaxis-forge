/**
 * Fixed settings for the Forge platform account (docs/FORGE_PLATFORM_ACCOUNT_PLAN.md). Forge has one account and one
 * environment, so these are constants, not inputs. Sizes are the minimum on purpose; raise them here, in code.
 */
import { Tags } from 'aws-cdk-lib';
import type { IConstruct } from 'constructs';

export const PLATFORM = {
  account: '024711275595',
  region: 'us-east-1',
  owner: 'forge@clarivex.tech',
  costCenter: 'CLV-PLATFORM',
  /** Every name starts with this. */
  prefix: 'pervaxis-forge',
  github: {
    owner: 'clarivex-tech',
    repository: 'pervaxis-forge',
    /** The GitHub environment the deploy workflows run in. Only runs in it can assume the deploy role. */
    environment: 'forge-platform',
  },
} as const;

export const DATABASE = {
  identifier: `${PLATFORM.prefix}-db`,
  name: 'forge',
  masterUsername: 'forge_admin',
  instanceClass: 'db.t4g.micro',
  engineVersion: '17.9',
  parameterGroupFamily: 'postgres17',
  port: 5432,
  storageGb: 20,
} as const;

export const API = {
  functionName: `${PLATFORM.prefix}-api`,
  memoryMb: 512,
  /** API Gateway HTTP APIs stop waiting after 30 seconds, so a longer Lambda timeout would not help. */
  timeoutSeconds: 30,
  /** The branch whose press-infra-deploy workflow Forge starts (PressInfra:GitHub:Ref). */
  pressInfraRef: 'develop',
  /** The GitHub organization that holds every print repository (docs/FORGE_GITHUB_STUDIO_SPEC.md, G1). */
  githubOrganization: 'clarivex-studio',
} as const;

/** The role every domain account creates for Forge (pervaxis-forge-infra/bootstrap). Forge may assume only this. */
export const DOMAIN_READ_ROLE_NAME = `${PLATFORM.prefix}-read`;

/**
 * The role in the AWS Organization's management account that creates a vertical's account
 * (pervaxis-forge-infra/bootstrap/management-account-role.yaml, issue #393). Forge may assume only this one there.
 */
export const ACCOUNT_CREATOR_ROLE_NAME = `${PLATFORM.prefix}-account-creator`;

/**
 * SSM parameters in the Forge account holding the account creation settings (issue #394). They hold the management
 * account ID and the root mailbox, so they are created once by hand and never written to this public repository.
 * CloudFormation reads them at deploy time.
 */
export const ACCOUNT_CREATION_PARAMETERS = {
  roleArn: `/${PLATFORM.prefix}/account-creation/role-arn`,
  emailLocalPart: `/${PLATFORM.prefix}/account-creation/email-local-part`,
  emailDomain: `/${PLATFORM.prefix}/account-creation/email-domain`,
  verticalsOuId: `/${PLATFORM.prefix}/account-creation/verticals-ou-id`,
} as const;

/**
 * Setting up a new vertical account (issue #395). The account-bootstrap workflow signs in to `roleName` here, which may
 * only assume `managementRoleName` in the management account; that role reaches accounts in the forge-verticals OU only
 * (pervaxis-forge-infra/bootstrap/management-account-role.yaml).
 */
export const ACCOUNT_BOOTSTRAP = {
  roleName: `${PLATFORM.prefix}-account-bootstrap`,
  githubEnvironment: 'account-bootstrap',
  managementRoleName: `${PLATFORM.prefix}-account-bootstrapper`,
} as const;

/**
 * Launchpad sign-in (#441): the Forge user pool. The admin group may change Forge; other users may only read.
 * Cognito reserves the words aws, amazon and cognito in the hosted login prefix.
 */
export const IDENTITY = {
  userPoolName: `${PLATFORM.prefix}-users`,
  launchpadClientName: `${PLATFORM.prefix}-launchpad`,
  adminGroup: 'forge-admins',
  hostedLoginPrefix: `${PLATFORM.prefix}-launchpad`,
  /** `npx nx serve launchpad`: the only other address sign-in may return to. */
  localLaunchpadOrigin: 'http://localhost:4200',
  passwordMinLength: 14,
  /** An admin tool: a working day, then sign in again. */
  refreshTokenHours: 12,
} as const;

/** The public domain (#445), registered at Namecheap and delegated to the Route 53 zone in the Dns stack. */
export const DOMAIN = {
  apex: 'pervaxis.io',
  www: 'www.pervaxis.io',
  /** The Forge wizard (Launchpad). */
  forge: 'forge.pervaxis.io',
} as const;

export const STACK_AREAS = ['data', 'dns', 'ui', 'site', 'identity', 'api', 'access'] as const;
export type StackArea = (typeof STACK_AREAS)[number];

export function stackName(area: StackArea): string {
  return `PervaxisForge-${area[0]!.toUpperCase()}${area.slice(1)}`;
}

export const TAG_KEYS = {
  domain: 'pervaxis:domain',
  environment: 'pervaxis:environment',
  owner: 'pervaxis:owner',
  costCenter: 'pervaxis:cost-center',
  managedBy: 'pervaxis:managed-by',
  stack: 'pervaxis:stack',
  dataClassification: 'pervaxis:data-classification',
} as const;

export function standardTags(area: StackArea): Readonly<Record<string, string>> {
  return {
    [TAG_KEYS.domain]: 'forge',
    [TAG_KEYS.environment]: 'prod',
    [TAG_KEYS.owner]: PLATFORM.owner,
    [TAG_KEYS.costCenter]: PLATFORM.costCenter,
    [TAG_KEYS.managedBy]: 'forge-platform',
    [TAG_KEYS.stack]: area,
  };
}

export function applyStandardTags(scope: IConstruct, area: StackArea): void {
  for (const [key, value] of Object.entries(standardTags(area))) {
    Tags.of(scope).add(key, value);
  }
}

/** Vertical records, including GitHub tokens, live in the database. */
export function classifyData(scope: IConstruct): void {
  Tags.of(scope).add(TAG_KEYS.dataClassification, 'confidential');
}
