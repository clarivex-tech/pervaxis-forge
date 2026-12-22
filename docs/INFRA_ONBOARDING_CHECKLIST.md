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

## Account creation (verified 2026-12-22, #391, on `fiat-punto-honda`)

| Step | Who | Verified |
|---|---|---|
| Enter only the account name in the enrollment wizard (one word, lowercase letters and digits, 3 to 20 characters) | User | Yes (#396) |
| Account `<vertical>-<name>` created in the Organization; root email `awsaccounts+<vertical>-<name>@clarivex.tech` (numeric suffix when used before) | Forge (`pervaxis-forge-account-creator`) | Yes (#393, #394) |
| Account moved into the `forge-verticals` OU; only accounts there can be bootstrapped | Forge | Yes (#395) |
| CDK bootstrap and `PressInfra-Access` (`pervaxis-forge-read`, `pervaxis-press-infra-deploy`) by the `account-bootstrap` workflow | GitHub Actions | Yes (#395) |
| Account ID and Forge role ARN filled in, read-only; region fixed to `us-east-1` | Wizard | Yes (#396) |

One-time setup, already done: `bootstrap-management-account.ps1` in the management account; SSM settings
`/pervaxis-forge/account-creation/*` in the Forge account; GitHub environment `account-bootstrap` with the two role ARNs.
A new account cannot be closed for 7 days.

## Launch Starter Apps (verified 2026-12-22, #408, on `fiat-punto`)

On the enrolled vertical's dashboard, **Launch starter apps** runs, one step per call and resuming after any failure:
Press Infra preview, then deploy for dev with the database (stops for review when the preview reports data at risk) →
BFF print generated with the Press Infra identity and pushed to a new `<vertical>-bff` → UI print to a new
`<vertical>-ui` → each repository's deploy run (Forge starts it when the push run skipped it). A second launch starts
nothing. Existing repositories Forge did not create are never pushed into.

Verified after the run: Cognito sign-in in the hosted UI, `/api/v1/me`, tenants, workspace tasks list and create (201),
exactly one `Access-Control-Allow-Origin` on preflight and responses, BFF `/health` 200.

Fixed on the way: BFF deploy opt-in for starter prints (#416), CORS owned by the BFF only (#417), asynchronous request
cleanup on Lambda for the workspace endpoints (#418; existing BFF repositories updated by PR).

## Not built

- Network/VPC stack: not planned, the database is public with TLS (#328).
- Observability, ECS networking, removal of everything (spec T16, T17, T19).

## Open gaps

- The wizard cannot switch on the budget and Frappe stacks (#371).
- Repositories created before #386 never run workflows on push; recreate them.
- BFF repositories generated before #418 need its asynchronous cleanup change by PR, or workspace calls return 502.
- Cleanup: the user pool, UI bucket, usage table and Frappe secret are kept when their stack is deleted, and the
  database needs deletion protection turned off first. A full cleanup removes these by hand until removal is built (T19).
