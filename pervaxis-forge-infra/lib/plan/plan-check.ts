/**
 * Reads `cdk diff` output and decides whether a change is safe to apply (spec R8.2). Shared by
 * `scripts/deploy.ps1` and the `press-infra-deploy` GitHub workflow, so both apply the same rule.
 */

export type ChangeKind = 'add' | 'modify' | 'remove';

export interface PlanResource {
  readonly change: ChangeKind;
  readonly type: string;
  readonly logicalId: string;
  /** The change replaces the resource (a new physical resource is created and the old one deleted). */
  readonly replacement: boolean;
  /** The resource holds data (tables, buckets, databases). */
  readonly dataResource: boolean;
}

export interface PlanResult {
  /** Any difference at all, including descriptions, parameters and outputs. */
  readonly hasChanges: boolean;
  /** A data resource would be removed or replaced, so its data could be lost. */
  readonly dataRisk: boolean;
  readonly resources: readonly PlanResource[];
  readonly summary: { readonly add: number; readonly modify: number; readonly remove: number; readonly replace: number };
}

/** Resource types that hold data. Removing or replacing one can lose that data. */
export const DATA_RESOURCE_TYPE_PREFIXES: readonly string[] = [
  'AWS::DynamoDB::Table',
  'AWS::DynamoDB::GlobalTable',
  'AWS::S3::Bucket',
  'AWS::S3Vectors::',
  'AWS::RDS::',
  'AWS::SecretsManager::Secret',
];

/**
 * Exact resource types that hold data. A user pool holds every user, so replacing it deletes them. Matched exactly,
 * because its app clients, groups and domain (`AWS::Cognito::UserPoolClient`, ...) hold no data.
 */
export const DATA_RESOURCE_TYPES: ReadonlySet<string> = new Set(['AWS::Cognito::UserPool']);

const ANSI = /\u001b\[[0-9;]*m/g;
const ANY_CHANGE = /^\s*\[[+~-]\]/;
const RESOURCE_LINE = /^\[([+~-])\]\s+(AWS::[A-Za-z0-9]+::[A-Za-z0-9]+)\s+(?:\S+\s+)?(\S+?)(?:\s+(replace|may be replaced|destroy|orphan))?\s*$/;
const REPLACE_MARKERS: ReadonlySet<string> = new Set(['replace', 'may be replaced']);
const PROPERTY_REPLACEMENT = /requires replacement|may cause replacement/i;
const CHANGE_KIND: Readonly<Record<string, ChangeKind>> = { '+': 'add', '~': 'modify', '-': 'remove' };

export function isDataResource(type: string): boolean {
  return DATA_RESOURCE_TYPES.has(type) || DATA_RESOURCE_TYPE_PREFIXES.some((prefix) => type.startsWith(prefix));
}

export function checkPlan(diffText: string): PlanResult {
  const lines = diffText.replace(ANSI, '').split(/\r?\n/);
  const resources: Array<{ -readonly [K in keyof PlanResource]: PlanResource[K] }> = [];
  let current: (typeof resources)[number] | undefined;
  let hasChanges = false;

  for (const line of lines) {
    if (ANY_CHANGE.test(line)) {
      hasChanges = true;
    }

    const resource = RESOURCE_LINE.exec(line);
    if (resource) {
      const [, sign, type, logicalId, replaceMarker] = resource;
      current = {
        change: CHANGE_KIND[sign!]!,
        type: type!,
        logicalId: logicalId!,
        replacement: replaceMarker !== undefined && REPLACE_MARKERS.has(replaceMarker),
        dataResource: isDataResource(type!),
      };
      resources.push(current);
      continue;
    }

    // Property lines under a resource, for example "└─ [~] TableName (requires replacement)".
    if (current && /^\s+/.test(line) && PROPERTY_REPLACEMENT.test(line)) {
      current.replacement = true;
    } else if (!/^\s+/.test(line)) {
      current = undefined;
    }
  }

  const dataRisk = resources.some((r) => r.dataResource && (r.change === 'remove' || r.replacement));
  return {
    hasChanges,
    dataRisk,
    resources,
    summary: {
      add: resources.filter((r) => r.change === 'add').length,
      modify: resources.filter((r) => r.change === 'modify' && !r.replacement).length,
      remove: resources.filter((r) => r.change === 'remove').length,
      replace: resources.filter((r) => r.replacement).length,
    },
  };
}

/** A one-line summary safe to show in public logs: counts and risk only, no names or values. */
export function summarize(plan: PlanResult): string {
  if (!plan.hasChanges) {
    return 'No changes.';
  }
  const { add, modify, remove, replace } = plan.summary;
  return `${add} to add, ${modify} to modify, ${replace} to replace, ${remove} to remove; ` +
    (plan.dataRisk ? 'DATA AT RISK (a data resource would be replaced or removed).' : 'no data at risk.');
}
