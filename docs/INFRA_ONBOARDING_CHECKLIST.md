# Default onboarding resources: master checklist

Every AWS resource Press Infra creates for one vertical (domain) and environment, in one place. All resources come
from the CDK stacks in [`pervaxis-forge-infra/`](../pervaxis-forge-infra/README.md); nothing is created by hand.

- **Wizard**: the Launchpad wizard's Press Infra run provisions it today.
- **Verified**: deployed from `develop` into the test account (Onboarding) and checked; results are in the linked
  story under #353. Verified twice: `onboardtest` and, from an empty start, `repeattest`.

Last updated: 2026-12-21.

## Identity (Cognito): `PressInfra-<domain>-<env>-Identity`

| Resource | Wizard | Verified |
|---|---|---|
| Cognito user pool | Yes | Yes (#370) |
| Cognito UI app client | Yes | Yes (#370) |
| Cognito hosted login domain | Yes | Yes (#370) |
| User groups PlatformAdmin, TenantAdmin, TenantUser | Yes | Yes (#370) |
| Pre-token Lambda (adds `tenant_id`), attached as the V2 trigger | Yes | Yes (#370; token carries the tenant) |
| First PlatformAdmin user (created by a setup Lambda during deploy) | Yes | Yes (#370; real sign-in) |
| Secrets Manager secret with the PlatformAdmin's password | Yes | Yes (#370) |
| CloudWatch log groups for both Lambdas | Yes | Yes (#370) |

## Chat: `PressInfra-<domain>-<env>-Chat`

| Resource | Wizard | Verified |
|---|---|---|
| DynamoDB usage table | Yes | Yes (#370) |
| Documents bucket, vector store, Bedrock Knowledge Base | No | Not built (#324), blocked (#357) |

## Database: `PressInfra-<domain>-dev-Database` (dev only)

| Resource | Wizard | Verified |
|---|---|---|
| PostgreSQL on RDS, RDS-managed secret, TLS required | Yes, on by default in dev (#384) | Yes (#356; BFF migrations and reads) |
| Security group: TLS-only port for the hosted BFF | Yes (#384) | Yes (non-TLS refused) |

## Hosting: `PressInfra-<domain>-<env>-Hosting`

| Resource | Wizard | Verified |
|---|---|---|
| S3 bucket for the UI | Yes | Yes (#359; UI deployed from a merge) |
| CloudFront distribution for the UI | Yes | Yes (#359) |
| BFF Lambda with a Function URL; Press Infra sets handler and settings (#384) | Yes | Yes (#359; BFF deployed from a merge) |
| GitHub deploy roles for the BFF and UI repositories | Yes | Yes (#359; assumed by OIDC from merges) |

## Opt-in stacks (off by default, not in the wizard yet)

| Resource | Stack | Wizard | Verified |
|---|---|---|---|
| Monthly budget with 80% and 100% email alerts | Foundation | No (#371) | Yes (#354) |
| Empty Frappe secret in Secrets Manager | Integrations | No (#371) | Yes (#358) |

## Published to SSM (`/pervaxis/<domain>/<env>/`)

| Values | Stack |
|---|---|
| `cognito/*`, `tenancy/platform-tenant-id` | Identity |
| `chat/usage-table` | Chat |
| `db/endpoint`, `db/port`, `db/name`, `db/secret-arn` | Database |
| `hosting/*` (addresses, bucket, distribution, function, deploy role ARNs) | Hosting |
| `contract-version`, `region` | Foundation |
| `integrations/frappe/secret-arn`, `integrations/frappe/base-url` | Integrations |

## End-to-end flow (verified 2026-12-21, #353)

Enroll → provision (wizard path) → generate and push the BFF and UI → merge to `main` → both deploy automatically →
PlatformAdmin signs in with Cognito → UI calls the BFF → the BFF reads the tenant from PostgreSQL. Each BFF accepts
only its own UI origin and its own vertical's tokens.

## Not built

- Network/VPC stack: not planned, the database is public with TLS (#328).
- Observability, ECS networking, removal of everything (spec T16, T17, T19).

## Open gaps

- The wizard cannot switch on the budget and Frappe stacks (#371).
- Repositories created before #386 never run workflows on push; recreate them.
- Cleanup: the user pool, UI bucket, usage table and Frappe secret are kept when their stack is deleted, and the
  database needs deletion protection turned off first. A full cleanup removes these by hand until removal is built (T19).
