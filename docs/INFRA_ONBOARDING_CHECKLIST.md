# Default onboarding resources: master checklist

Every AWS resource Press Infra creates for one vertical (domain) and environment, in one place. All resources come
from the CDK stacks in [`pervaxis-forge-infra/`](../pervaxis-forge-infra/README.md); nothing is created by hand.

- **Wizard**: the Launchpad wizard's Press Infra run provisions it today.
- **Verified**: deployed from `develop` into the test account (Onboarding, vertical `onboardtest`, `dev`) and checked.
  Results are in the linked story under #353.

Last updated: 2026-12-20.

## Identity (Cognito): `PressInfra-<domain>-<env>-Identity`

| Resource | Wizard | Verified |
|---|---|---|
| Cognito user pool | Yes | Yes (#370) |
| Cognito UI app client | Yes | Yes (#370) |
| Cognito hosted login domain | Yes | Yes (#370) |
| User groups PlatformAdmin, TenantAdmin, TenantUser | Yes | Yes (#370) |
| Pre-token Lambda (adds `tenant_id`), attached as the V2 trigger | Yes | Yes (#370) |
| First PlatformAdmin user (created by a setup Lambda during deploy) | Yes | Yes (#370) |
| Secrets Manager secret with the PlatformAdmin's temporary password | Yes | Yes (#370) |
| CloudWatch log groups for both Lambdas | Yes | Yes (#370) |

## Chat: `PressInfra-<domain>-<env>-Chat`

| Resource | Wizard | Verified |
|---|---|---|
| DynamoDB usage table | Yes | Yes (#370) |
| Documents bucket, vector store, Bedrock Knowledge Base | No | Not built (#324), blocked (#357) |

## Hosting: `PressInfra-<domain>-<env>-Hosting`

| Resource | Wizard | Verified |
|---|---|---|
| S3 bucket for the UI | Yes | Yes (#359) |
| CloudFront distribution for the UI | Yes | Yes (#359) |
| BFF Lambda with a Function URL, and its log group | Yes | Yes (#359) |
| GitHub deploy roles for the BFF and UI repositories | Yes | Yes (#359) |

## Opt-in stacks (off by default)

| Resource | Stack | Wizard | Verified |
|---|---|---|---|
| Monthly budget with 80% and 100% email alerts | Foundation | No (#371) | Yes (#354) |
| PostgreSQL on RDS (dev only), RDS-managed secret, TLS required | Database | No (#371) | Yes (#356) |
| Empty Frappe secret in Secrets Manager | Integrations | No (#371) | Yes (#358) |

## Published to SSM (`/pervaxis/<domain>/<env>/`)

| Values | Stack |
|---|---|
| `cognito/*`, `tenancy/platform-tenant-id` | Identity |
| `chat/usage-table` | Chat |
| `hosting/*` (addresses, bucket, distribution, function, deploy role ARNs) | Hosting |
| `contract-version`, `region` | Foundation |
| `db/endpoint`, `db/port`, `db/name`, `db/secret-arn` | Database |
| `integrations/frappe/secret-arn`, `integrations/frappe/base-url` | Integrations |

## Not built

- Network/VPC stack: not planned, the database is public (#328).
- Observability, ECS networking, removal of everything (spec T16, T17, T19).

## Open gaps

- The wizard cannot switch on the opt-in stacks (#371).
- The hosted BFF Lambda cannot reach the dev database yet (#372).
- Cleanup: the user pool, UI bucket and Frappe secret are kept when their stack is deleted, and the database leaves a
  final snapshot. A full cleanup needs these removed by hand until removal is built (T19).
