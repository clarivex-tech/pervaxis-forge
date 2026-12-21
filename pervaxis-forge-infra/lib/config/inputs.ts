/**
 * Onboarding inputs (spec R1). Every name and tag is built only from these validated values (R3.6).
 */
import { isIPv4 } from 'node:net';

export const ENVIRONMENTS = ['dev', 'stage', 'prod'] as const;
export type EnvironmentName = (typeof ENVIRONMENTS)[number];

export interface OnboardingInputs {
  /** The AWS account that holds exactly this domain and environment (decision D1). */
  readonly account: string;
  readonly region: string;
  /** Lowercase domain slug, for example `loanlytic`. */
  readonly domain: string;
  readonly environment: EnvironmentName;
  /** Owner email, used for the owner tag. */
  readonly owner: string;
  readonly costCenter: string;
  /**
   * The vertical's local UI port. In `dev` the login return addresses are `http://localhost:<port>/auth/callback` and
   * `/login`. Each vertical has its own port so local apps do not clash. Defaults to 4201.
   */
  readonly localPort: number;
}

/** The CDK context keys the inputs are read from, for example `-c domain=loanlytic`. */
export const INPUT_KEYS = ['account', 'region', 'domain', 'environment', 'owner', 'costCenter', 'localPort'] as const;
export const DEFAULT_LOCAL_PORT = 4201;
export type InputKey = (typeof INPUT_KEYS)[number];

export const DEFAULT_REGION = 'us-east-1';

export function parseIntegrationsOptIn(value: unknown): boolean {
  if (value !== undefined && value !== 'true' && value !== 'false') {
    throw new InputValidationError(['integrations must be true or false.']);
  }
  return value === 'true';
}

export interface DatabaseOptions {
  readonly allowedSourceCidrs: readonly string[];
  /**
   * Accept TLS connections from any IPv4 address. The hosted BFF is a Lambda outside any VPC with no fixed address,
   * so it cannot be allowed by CIDR (the same choice as the Forge platform database, issue #372).
   */
  readonly publicAccess?: boolean;
}

export function parseDatabasePublicAccess(value: unknown, database: boolean): boolean {
  if (value !== undefined && value !== 'true' && value !== 'false') {
    throw new InputValidationError(['databasePublicAccess must be true or false.']);
  }
  if (value === 'true' && !database) {
    throw new InputValidationError(['databasePublicAccess requires database=true.']);
  }
  return value === 'true';
}

export function parseDatabaseCidrs(value: unknown): readonly string[] {
  if (value === undefined || value === '') {
    return [];
  }
  if (typeof value !== 'string') {
    throw new InputValidationError(['databaseCidrs must be a comma-separated list of up to five IPv4 CIDRs.']);
  }
  const cidrs = value.split(',');
  if (cidrs.length > 5 || cidrs.some((cidr) => {
    const parts = cidr.split('/');
    return parts.length !== 2 || !isIPv4(parts[0] ?? '') || !/^(?:[1-9]|[12][0-9]|3[0-2])$/.test(parts[1] ?? '');
  })) {
    throw new InputValidationError(['databaseCidrs must contain at most five valid IPv4 CIDRs with prefix lengths 1 to 32.']);
  }
  return cidrs;
}

export function parseDatabaseOptIn(value: unknown, environment: EnvironmentName): boolean {
  if (value !== undefined && value !== 'true' && value !== 'false') {
    throw new InputValidationError(['database must be true or false.']);
  }
  if (value === 'true' && environment !== 'dev') {
    throw new InputValidationError(['database is currently supported only in dev.']);
  }
  return value === 'true';
}

export interface FoundationOptions {
  readonly monthlyBudget: string;
}

export function parseFoundationOptions(read: (key: 'foundation' | 'monthlyBudget') => unknown): FoundationOptions | undefined {
  const enabled = read('foundation');
  const budget = read('monthlyBudget');
  if (enabled !== undefined && enabled !== 'true' && enabled !== 'false') {
    throw new InputValidationError(['foundation must be true or false.']);
  }
  if (enabled !== 'true') {
    if (budget !== undefined) {
      throw new InputValidationError(['monthlyBudget requires foundation=true.']);
    }
    return undefined;
  }
  const monthlyBudget = budget === undefined ? '50' : budget;
  if (typeof monthlyBudget !== 'string' || !/^\d{1,12}(\.\d{1,2})?$/.test(monthlyBudget) || Number(monthlyBudget) <= 0) {
    throw new InputValidationError(['monthlyBudget must be a positive USD amount with at most two decimal places.']);
  }
  return { monthlyBudget };
}

/** Raised when one or more inputs are invalid. Lists every problem, not only the first. */
export class InputValidationError extends Error {
  readonly problems: readonly string[];

  constructor(problems: readonly string[]) {
    super(`Invalid onboarding inputs:\n- ${problems.join('\n- ')}`);
    this.name = 'InputValidationError';
    this.problems = problems;
  }
}

const ACCOUNT = /^\d{12}$/;
const REGION = /^[a-z]{2}(-[a-z]+)+-\d$/;
// 3–30 characters: starts with a letter, ends with a letter or digit, no consecutive hyphens.
const DOMAIN = /^[a-z](?!.*--)[a-z0-9-]{1,28}[a-z0-9]$/;
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
// Characters allowed in AWS tag values that are also safe in names.
const COST_CENTER = /^[A-Za-z0-9][A-Za-z0-9_-]{0,31}$/;

/**
 * Validates raw input values. `read` returns the raw value for a key, for example from CDK context.
 * Region defaults to `us-east-1`; every other input is required.
 */
export function parseInputs(read: (key: InputKey) => unknown): OnboardingInputs {
  const problems: string[] = [];
  const text = (key: InputKey): string => {
    const value = read(key);
    return typeof value === 'string' ? value.trim() : '';
  };

  const account = text('account');
  const region = text('region') || DEFAULT_REGION;
  const domain = text('domain');
  const environment = text('environment');
  const owner = text('owner');
  const costCenter = text('costCenter');

  if (!ACCOUNT.test(account)) {
    problems.push(`account must be a 12-digit AWS account ID (got "${account}").`);
  }
  if (!REGION.test(region)) {
    problems.push(`region must be an AWS region such as us-east-1 (got "${region}").`);
  }
  if (!DOMAIN.test(domain)) {
    problems.push(
      `domain must be 3–30 lowercase letters, digits or single hyphens, starting with a letter (got "${domain}").`,
    );
  }
  if (!isEnvironment(environment)) {
    problems.push(`environment must be one of ${ENVIRONMENTS.join(', ')} (got "${environment}").`);
  }
  if (owner.length > 254 || !EMAIL.test(owner)) {
    problems.push(`owner must be an email address (got "${owner}").`);
  }
  if (!COST_CENTER.test(costCenter)) {
    problems.push(
      `costCenter must be 1–32 letters, digits, hyphens or underscores, starting with a letter or digit (got "${costCenter}").`,
    );
  }

  const localPortText = text('localPort') || String(DEFAULT_LOCAL_PORT);
  const localPort = /^\d{4,5}$/.test(localPortText) ? Number(localPortText) : Number.NaN;
  if (!(localPort >= 1024 && localPort <= 65535)) {
    problems.push(`localPort must be a port number from 1024 to 65535 (got "${localPortText}").`);
  }

  if (problems.length > 0 || !isEnvironment(environment)) {
    throw new InputValidationError(problems);
  }

  return { account, region, domain, environment, owner, costCenter, localPort };
}

function isEnvironment(value: string): value is EnvironmentName {
  return (ENVIRONMENTS as readonly string[]).includes(value);
}
