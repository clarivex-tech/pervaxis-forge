# Press Infra: Domain Onboarding Infrastructure (v1 spec)

Status: draft for review. Nothing in this spec has been built yet.

## 1. Overview

### 1.1 Goal

When a new domain (for example `loanlytic`) starts, an operator creates an AWS account and enters its account ID in
Launchpad. Press Infra then creates the default AWS resources every print of that domain needs, and publishes their
IDs so Forge can generate prints that work without manual setup.

### 1.2 Why

Setting up the Loanlytic chat print by hand surfaced these problems, which this spec is meant to prevent:

| Problem seen | Prevented by |
|---|---|
| RDS instance created with about 500 GB of storage (about $10 per day) | Fixed size defaults per environment, storage cap, budget alarm (R6) |
| Usage table created with the wrong key names (`tenant_id` / `usage_month`) | Usage table created by code with the keys Genesis expects (R4) |
| Wrong database host and secret ARN copied from an old run | Forge reads IDs from SSM, never from notes or old prints (R7, R10) |
| Default chat model ID not available in the account | Model ID published per account and checked during onboarding (R4, R10) |
| Database password, Frappe key and Cognito IDs set up by hand | Secrets created empty in Secrets Manager, IDs published to SSM (R4, R7) |

### 1.3 Two kinds of infrastructure

| | Press Infra (this spec) | Print infrastructure (later) |
|---|---|---|
| What | Shared foundation for a domain and environment | Resources for one print, for example its ECS service |
| How often | Once per domain account and environment, updated rarely | Once per print, updated on each deploy |
| Code | A Forge-owned CDK app, deployed with inputs | Generated into each print from `Templates/cdk` |
| Started by | Launchpad onboarding | The print's own pipeline |

### 1.4 Scope

- **Phase 1:** foundation, identity (Cognito), data (RDS), chat (usage table, Knowledge Base), integration secrets,
  SSM outputs, a manual deploy script.
- **Phase 2:** deployment pipeline started from Launchpad, Forge reading SSM during print generation.
- **Later:** network for ECS, observability (Grafana Cloud or CloudWatch), offboarding.
- **Out of scope:**
  - Creating the AWS account itself (done by the operator, or later by AWS Organizations).
  - Account-wide security (CloudTrail, GuardDuty, Security Hub), which comes from the AWS Organization setup.
  - Database tables and seed data. Press Infra creates an empty database; the print's migrations create the schema
    and the default tenant.
  - Print deployment to ECS.

### 1.5 Constraints

- AWS only, region `us-east-1` by default.
- Infrastructure as code with AWS CDK. No resources created by hand in the console, except steps AWS does not allow
  through code (see section 6).
- No long-lived AWS access keys anywhere.
- Secret values never appear in code, stack outputs, SSM parameters or logs.

## 2. Requirements (EARS format)

### R1. Onboarding inputs
- R1.1 THE operator SHALL provide: AWS account ID, region, domain slug, environment, owner email and cost center.
- R1.2 THE SYSTEM SHALL reject an account ID that is not 12 digits, a domain slug that is not lowercase letters,
  digits and hyphens (3–30 characters), and an environment other than `dev`, `stage` or `prod`.
- R1.3 THE SYSTEM SHALL treat domain slug plus environment as the unique key of an onboarding. A second onboarding with
  the same key SHALL update the existing resources, never create duplicates.
- R1.4 EACH AWS account SHALL hold exactly one domain and environment (decision D1). THE SYSTEM SHALL refuse an
  onboarding whose account ID is already registered to a different domain or environment.

### R2. Access to the target account
- R2.1 THE SYSTEM SHALL deploy by assuming a role in the target account. It SHALL NOT use access keys.
- R2.2 THE target account SHALL be CDK-bootstrapped once, trusting only the central deployment role.
- R2.3 THE deployment role SHALL have only the permissions CDK bootstrap grants. Wider permissions SHALL need a
  documented reason.
- R2.4 WHEN the role cannot be assumed, THE SYSTEM SHALL stop before any change and report which step failed.

### R3. Naming and tagging
- R3.1 EVERY resource name SHALL be built from the inputs: `<domain>-<env>-<purpose>`, for example
  `loanlytic-dev-usage`.
- R3.2 EVERY resource that supports tags SHALL carry these tags:

  | Tag | Value | Example |
  |---|---|---|
  | `pervaxis:domain` | domain slug input | `loanlytic` |
  | `pervaxis:environment` | environment input | `dev` |
  | `pervaxis:owner` | owner email input | `ops@clarivex.tech` |
  | `pervaxis:cost-center` | cost center input | `CLV-LOAN` |
  | `pervaxis:managed-by` | fixed | `press-infra` |
  | `pervaxis:stack` | the stack's area | `identity` |
  | `pervaxis:contract-version` | SSM contract version | `1` |

- R3.3 THE stack names SHALL be `PressInfra-<domain>-<env>-<area>`, for example `PressInfra-loanlytic-dev-Identity`.
- R3.4 Tags SHALL be applied once at the CDK app and stack level (`Tags.of(...)`), so every resource gets them,
  including resources added later. Individual resources SHALL NOT set these tags by hand.
- R3.5 Data resources (RDS, DynamoDB, S3, Secrets Manager) SHALL also carry `pervaxis:data-classification`
  (`internal`, `confidential` or `restricted`). The default SHALL be `confidential`.
- R3.6 Tag values SHALL come only from validated inputs (R1). Free-form tag values SHALL NOT be accepted.
- R3.7 A test SHALL check every taggable resource in every synthesized stack and fail if any required tag is missing.
- R3.8 THE operator SHALL activate `pervaxis:domain`, `pervaxis:environment` and `pervaxis:cost-center` as cost
  allocation tags in AWS Billing (in the management or payer account), so costs can be filtered by domain and
  environment. This is a one-time step per organization, not done by Press Infra.
- R3.9 Resources that AWS does not allow to be tagged (for example Cognito user pool groups) SHALL be listed in the
  README, so the gap is known.

### R4. Default resources
- R4.1 **Foundation:** an AWS Budget with an email alarm at 80% and 100% of a monthly limit set per environment; the
  SSM path root for the domain and environment.
- R4.2 **Identity:** a Cognito user pool; an app client for the UI (public, PKCE, no secret); the `PlatformAdmin` group;
  the pre-token-generation Lambda that adds the `tenant_id` claim; a hosted UI domain. Callback URLs SHALL be inputs,
  with localhost allowed only in `dev`.
- R4.2.1 THE user pool SHALL define the custom attribute `custom:tenant_id` (string). App clients SHALL be able to read
  it but SHALL NOT be able to write it. Only trusted provisioning (the print's admin backend) sets it. Custom attributes
  cannot be renamed or removed after the pool exists, so this SHALL be right at creation.
- R4.2.2 THE user pool SHALL set a password policy (minimum 12 characters, mixed character types), self sign-up off,
  MFA optional in `dev` and required in `prod`, and access-token lifetime of 60 minutes.
- R4.2.3 THE pre-token Lambda SHALL be deployed by Press Infra (decision D3) and attached to the pool as a V2 trigger.
  It SHALL read `custom:tenant_id` from the user's attributes, reject a missing, invalid or all-zero ID, and write it
  to the access token as `tenant_id`. It SHALL NOT access a database or the network, and its role SHALL allow only
  writing its own logs. The handler SHALL be the one in `pervaxis-cognito-token-generation`, with one source used by
  both.
- R4.3 **Data:** a PostgreSQL RDS instance using the RDS-managed master secret, in private subnets, reachable only
  from allowed security groups.
- R4.4 **Chat:** the DynamoDB usage table with partition key `tenantId` (String) and sort key `meterMonth` (String),
  on-demand billing; an S3 source bucket for knowledge documents; an S3 vector bucket and index; a Bedrock Knowledge
  Base using Titan Text Embeddings V2 with fixed-size chunking.
- R4.5 **Integrations:** empty Secrets Manager secrets for external systems, starting with Frappe (`apiKey`,
  `apiSecret`). Values SHALL be set by the operator, never by code.
- R4.6 EACH area SHALL be a separate stack, so one area can change without touching the others.

### R5. Safe defaults
- R5.1 Data resources (RDS, DynamoDB, S3) SHALL use `RETAIN` or `SNAPSHOT` removal policies in every environment.
- R5.2 IN `prod`, THE SYSTEM SHALL enable RDS deletion protection, stack termination protection and DynamoDB
  point-in-time recovery.
- R5.3 ALL storage SHALL be encrypted at rest. ALL S3 buckets SHALL block public access and deny non-TLS requests.
- R5.4 IAM policies SHALL name specific resources. Wildcard resources SHALL need a documented reason.

### R6. Cost guardrails
- R6.1 RDS size SHALL come from a fixed table per environment (section 3.4). Free-form sizes SHALL NOT be accepted.
- R6.2 RDS storage SHALL start at 20 GB with autoscaling capped (`maxAllocatedStorage`) per environment.
- R6.3 IN `dev`, THE SYSTEM SHALL use single-AZ RDS, 1-day backup retention, and no Performance Insights or Enhanced
  Monitoring.
- R6.4 Log groups created by Press Infra SHALL have a retention period (7 days in `dev`, 30 in `prod`).
- R6.5 THE vector store SHALL be S3 Vectors. OpenSearch Serverless SHALL NOT be used by default, because of its fixed
  hourly minimum.

### R7. Published outputs
- R7.1 THE SYSTEM SHALL write every value a print needs to SSM Parameter Store under
  `/pervaxis/<domain>/<env>/...` (section 3.3).
- R7.2 SSM SHALL hold IDs, names, endpoints and ARNs only. Secret values SHALL stay in Secrets Manager; SSM holds the
  secret's ARN.
- R7.3 THE parameter paths SHALL be a versioned contract. Renaming or removing a path SHALL be a breaking change.

### R8. Repeatable changes
- R8.1 Re-running an onboarding with the same inputs SHALL make no changes.
- R8.2 EVERY deployment SHALL show a change set (diff) first. Changes that replace or delete a data resource SHALL need
  explicit approval.

### R9. Status and audit
- R9.1 THE SYSTEM SHALL record each onboarding run: inputs, who started it, start and end time, per-stack result.
- R9.2 Launchpad SHALL show the run status and, on failure, the failing stack and CloudFormation reason.

### R10. Forge integration
- R10.1 WHEN generating a print for a domain and environment, Forge SHALL read the SSM parameters and fill the
  manifest values (Cognito pool and client, database endpoint and secret ARN, usage table, Knowledge Base ID, chat
  model ID, Frappe secret ARN).
- R10.2 IF a required parameter is missing, Forge SHALL refuse to generate and name the missing path.
- R10.3 Values typed in Launchpad SHALL override SSM values only when the operator explicitly chooses to.

### R11. Tests and checks
- R11.1 EACH stack SHALL have assertion tests for its resources, key settings and removal policies.
- R11.2 THE build SHALL run `cdk-nag` (AWS Solutions rules) and fail on unresolved findings. Accepted exceptions SHALL
  be recorded in code with a reason.
- R11.3 CI SHALL build, test and synthesize every stack on each pull request.

### R12. Offboarding (later)
- R12.1 Offboarding SHALL delete only non-data resources by default, and SHALL keep data resources unless the operator
  confirms deletion by typing the domain slug.

## 3. Design

### 3.1 Component view

```
Launchpad ──► Forge API ──(start run)──► Pipeline (GitHub Actions, OIDC)
   ▲              │                          │ assume role in target account
   │              │                          ▼
   │              │                 cdk deploy PressInfra-<domain>-<env>-*
   │              │                          │
   │              │                          ▼
   │              │                 Target account: Cognito, RDS, DynamoDB,
   │              │                 S3, S3 Vectors, Bedrock KB, Secrets
   │              │                          │
   │              └──(generate print)──► reads SSM /pervaxis/<domain>/<env>/...
   └──────── run status ◄──────────────────────┘
```

Launchpad starts the run; it does not run CDK inside the Forge API process. A deployment can take 10–20 minutes
(RDS creation), which belongs in a pipeline, not a web request.

### 3.2 Repository layout

New top-level folder, next to the API and Launchpad:

```
pervaxis-forge-infra/
├── README.md
├── package.json, tsconfig.json, cdk.json
├── bin/
│   └── press-infra.ts            # reads inputs, creates the stacks
├── lib/
│   ├── config/
│   │   ├── inputs.ts             # input validation (R1)
│   │   ├── sizing.ts             # per-environment sizes (R6)
│   │   └── naming.ts             # names, tags, SSM paths (R3, R7)
│   ├── stacks/
│   │   ├── foundation-stack.ts
│   │   ├── network-stack.ts
│   │   ├── identity-stack.ts
│   │   ├── data-stack.ts
│   │   ├── chat-stack.ts
│   │   └── integrations-stack.ts
│   └── constructs/               # reusable pieces, for example published-parameter.ts
├── lambda/
│   └── pre-token-generation/     # tenant_id claim (from pervaxis-cognito-token-generation)
├── test/                         # one test file per stack, plus cdk-nag
└── scripts/
    └── deploy.ps1                # manual deploy with diff and confirmation
```

The existing proof of concept (`aws-infrastructure-onboarding`) is the seed: its strict TypeScript setup, assertion
tests and diff-then-confirm deploy script carry over.

### 3.3 SSM parameter contract (v1)

All paths start with `/pervaxis/<domain>/<env>/`.

| Path | Example value | Used by |
|---|---|---|
| `contract-version` | `1` | Forge |
| `region` | `us-east-1` | API, UI |
| `cognito/user-pool-id` | `us-east-1_bPk0uPfhP` | API, UI |
| `cognito/ui-client-id` | `1643r6gvbksbg56r5s0h23viok` | API, UI |
| `cognito/domain` | `https://<prefix>.auth.us-east-1.amazoncognito.com` | UI |
| `cognito/admin-group` | `PlatformAdmin` | API |
| `tenancy/platform-tenant-id` | GUID | API |
| `db/endpoint` | `loanlytic-dev.xxxx.us-east-1.rds.amazonaws.com` | API |
| `db/port` | `5432` | API |
| `db/name` | `loanlytic` | API |
| `db/secret-arn` | `arn:aws:secretsmanager:...` | API |
| `chat/usage-table` | `loanlytic-dev-usage` | API |
| `chat/model-id` | `us.amazon.nova-micro-v1:0` | API |
| `chat/knowledge-base-id` | `ABCDEFGHIJ` | API |
| `chat/knowledge-source-bucket` | `loanlytic-dev-knowledge` | Operator |
| `integrations/frappe/secret-arn` | `arn:aws:secretsmanager:...` | API |
| `integrations/frappe/base-url` | `https://loanlytic.v.frappe.cloud` | API |

When `usePressInfraIdentity` is selected, Forge reads the five identity and tenancy parameters above using the existing
vertical read role. Missing values stop generation and identify the parameter path. REST API and Angular monolith prints
use their applicable identity settings; requests without this opt-in retain their previous behavior.

### 3.4 Sizing per environment

| Setting | dev | stage | prod |
|---|---|---|---|
| RDS instance | `db.t4g.micro` | `db.t4g.small` | `db.t4g.medium` |
| RDS storage start / cap | 20 / 50 GB | 20 / 100 GB | 50 / 200 GB |
| RDS Multi-AZ | no | no | yes |
| RDS backup retention | 1 day | 7 days | 14 days |
| Deletion protection | no | yes | yes |
| Log retention | 7 days | 14 days | 30 days |
| Monthly budget alarm | input, default $50 | input | input |

Values are starting points for review, not final.

### 3.5 Network

RDS needs private subnets, so Phase 1 creates a small VPC: 2 Availability Zones, public and private subnets, **no NAT
gateway**. The local developer machine reaches RDS only if the operator allows it (for example a bastion or a
temporary security-group rule in `dev`). NAT gateways or VPC endpoints are decided with the ECS work, because they have
a fixed hourly cost.

### 3.6 Deployment flow

1. Operator creates one AWS account for the domain and environment (for example `loanlytic-dev`) and, once, runs the
   bootstrap script in it (CDK bootstrap trusting the central deployment role).
2. Operator enters inputs in Launchpad. Forge API validates them (R1) and records a run (R9).
3. Forge API starts the pipeline with the inputs.
4. Pipeline assumes the role, runs `cdk diff`, then `cdk deploy` for each stack in order: foundation, network,
   identity, data, chat, integrations.
5. Each stack writes its SSM parameters (R7).
6. Pipeline reports status back; Launchpad shows it.
7. Operator sets secret values (Frappe key) and uploads knowledge documents, then triggers a Knowledge Base sync.
8. Print generation reads SSM (R10).

### 3.7 Rough monthly cost (dev, light use)

Approximate `us-east-1` on-demand prices; verify before relying on them.

| Item | Approximate cost |
|---|---|
| RDS `db.t4g.micro`, 20 GB gp3 | about $14 |
| Secrets Manager (DB + Frappe) | about $1 |
| Cognito, DynamoDB on-demand, S3, S3 Vectors | under $2 at dev volume |
| Bedrock embeddings and model calls | per use |
| AWS Budget alarm | free for the first budgets |
| **Total fixed** | **about $15–20** |

### 3.8 Onboarding from the Launchpad wizard (Phase 2, decision D4)

The wizard's Infrastructure step (Stage 1, read-only) gains an **Onboard** action. The Forge API never runs CDK: it
runs on AWS Lambda with a short request limit, so it starts a GitHub Actions run and the wizard follows its progress.

**One-time setup per account** (`pervaxis-forge-infra/scripts/bootstrap-account.ps1`, run once with admin access):

1. `cdk bootstrap` for the account and region (as today).
2. A CloudFormation stack `PressInfra-Access` from `pervaxis-forge-infra/bootstrap/github-deploy-role.yaml`:
   - The GitHub OIDC identity provider `token.actions.githubusercontent.com` (skipped if the account already has one).
   - The IAM role `pervaxis-press-infra-deploy`, which only GitHub Actions runs of `clarivex-tech/pervaxis-forge` in
     the GitHub environment `press-infra-<env>` can assume.
   - Its permissions: assume the CDK bootstrap roles (`cdk-hnb659fds-*`), read the `CDKToolkit` stack, and read
     `/pervaxis/*` parameters. It cannot change resources itself; CloudFormation does that through the CDK roles.

**Workflow** (`.github/workflows/press-infra-deploy.yml`, `workflow_dispatch`):

| Input | Meaning |
|---|---|
| `mode` | `plan` (tests and diff only) or `deploy` |
| `account`, `region`, `domain`, `environment`, `owner`, `costCenter` | The onboarding inputs (R1) |
| `confirmation` | `deploy` only: `DEPLOY`, or `REPLACE <domain>-<env>` when the plan reported a data risk (R8.2) |
| `requestId` | A Forge-generated ID, put into the run name so Forge can find the run |

- The job runs in the GitHub environment `press-infra-<env>`; the deploy role trusts only that environment. No
  environment requires a reviewer, `prod` included: deploys run on demand from the wizard (decided 2026-12-03). The
  typed confirmation (`DEPLOY` or `REPLACE ...`) is the safeguard. A reviewer can be added later in the GitHub
  environment settings without code changes.
- `plan`: install, test (`npm test`), `cdk diff`, and write `plan.json` (`hasChanges`, `dataRisk`, resource types and
  logical IDs, counts) as a run artifact, and the counts as the job summary.
- `deploy`: the same checks again, then refuses if the confirmation does not match the plan (`DEPLOY`, or the
  REPLACE text when `dataRisk` is true); otherwise `cdk deploy`, and writes `result.json` (status, published
  parameter names).
- The repository is public, so the logs stay minimal: the owner email and account ID are masked, the diff and deploy
  output go to files that are not uploaded, and only counts are printed.
- The data-risk rule lives in one module (`lib/plan/plan-check.ts`, CLI `dist/bin/plan-check.js`) used by both the
  workflow and `deploy.ps1`.

**Forge API** (all endpoints require authorization):

| Endpoint | Does |
|---|---|
| `POST /api/v1/verticals/{slug}/press-infra/runs` | Body: `mode`, `environment`, `costCenter`, optional `owner` (defaults to the vertical's owner email) and `confirmation`. Validates inputs (R1), then starts a `plan` or `deploy` run. Returns 202 with the GitHub `runId`, the `requestId` and the run link. |
| `GET /api/v1/verticals/{slug}/press-infra/runs/{runId}` | Run state (`queued`, `in_progress`, `completed`), conclusion, link to the GitHub run, and the `result.json` content when finished. Runs of other verticals or other workflows return 404. |

- The dispatch call uses `return_run_details`, so GitHub returns the run ID directly. Forge stores nothing about a
  run: the run name (`Press Infra <mode> <domain>-<env> [<requestId>]`) ties it to the vertical.
- The result artifact download redirects to short-lived storage; Forge follows it without the GitHub token.
- A deploy must carry `DEPLOY` or `REPLACE <domain>-<env>`; the workflow re-checks it against its own fresh plan.

- The GitHub token Forge uses to start runs is read from Secrets Manager (locally: user secrets). It needs only
  Actions read and write on `clarivex-tech/pervaxis-forge`.
- The account, region and domain come from the vertical, never from the request body.
- Each run is logged with who started it, the inputs and the GitHub run link (R9.1).

**Wizard flow:**

1. Not onboarded (or Onboarded, to apply changes): the step shows owner (default: the vertical's owner email) and
   cost center fields and a **Preview changes** button.
2. Forge starts a `plan` run; the step shows progress, then the diff and whether data is at risk.
3. **Deploy** (or, when data is at risk, typing `REPLACE <domain>-<env>`) starts the `deploy` run.
4. When it succeeds, the step re-checks the status and turns **Onboarded**.

## 4. Tasks (build in this order)

### Phase 1
- [ ] T1. Create `pervaxis-forge-infra/` from the proof of concept; add CDK feature flags, lint and CI build (R11.3)
- [ ] T2. Inputs, naming, tags and SSM path helpers with tests, including the "every resource is tagged" test
  (R1, R3, R7)
- [ ] T3. Foundation stack: budget alarm, contract-version parameter (R4.1)
- [ ] T4. Network stack: VPC without NAT (3.5)
- [x] T5. Identity stack: user pool, UI client, groups, pre-token Lambda as the V2 trigger, hosted UI domain, first
  PlatformAdmin and platform tenant (R4.2) — built; see "Identity decisions" in section 6
- [ ] T6. Data stack: RDS with managed secret, sizing table, safe defaults (R4.3, R5, R6)
- [ ] T7. Chat stack: usage table, source bucket, S3 Vectors, Knowledge Base (R4.4, R6.5)
- [ ] T8. Integrations stack: empty Frappe secret (R4.5)
- [ ] T9. `cdk-nag` and per-stack assertion tests (R11)
- [ ] T10. Manual deploy script with diff and confirmation; deploy `dev` to a sandbox account and check every SSM
  parameter

### Phase 2
- [x] T15. Forge print generation reads SSM and refuses on missing values (R10) — done with the read-only
  Infrastructure step (Stage 1)
- [ ] T11. Bootstrap script and per-account deploy role for GitHub OIDC (3.8, R2) — written
  (`bootstrap/github-deploy-role.yaml`, `scripts/bootstrap-account.ps1`); first run in the test account pending
- [x] T12. `press-infra-deploy` workflow with `plan` and `deploy` modes and the shared data-risk check (3.8, R8.2)
- [x] T13. Forge API: start-run and run-status endpoints, GitHub token from user secrets or Secrets Manager
  (`PressInfra:GitHub:Token` / `TokenSecretId`), run start logged with who started it (3.8, R1, R9). A database
  run history is not built yet.
- [ ] T14. Launchpad: Preview changes, Deploy and progress in the Infrastructure step (3.8, R9.2)

### Phase 3 (to discuss before building)
- [ ] T19. **Remove infrastructure** button next to Onboard in the wizard (R12). Same workflow, new `destroy` mode,
  typed confirmation `DELETE <domain>-<env>`.
- [ ] T20. **Removal deletes everything, data included, in every environment** (decided 2026-12-03). No data is kept
  after removal, so there is no leftover cost and no leftover names. The remove run turns off table deletion
  protection and stack termination protection itself. Reopening a domain means a new AWS account and a fresh
  onboarding, never re-using the old account. This replaces R5.1 and R12.1 at removal time only: while a domain is
  live, data resources still keep `RETAIN` and the `prod` protections, so a normal deploy can never delete data by
  accident.
- After removal, the AWS account is closed by hand in the organization console. Account closure is not in the wizard,
  because it needs the organization management account.

### Later
- [ ] T16. Observability stack (Grafana Cloud or CloudWatch, saved Logs Insights queries)
- [ ] T17. Network for ECS (NAT or VPC endpoints) and print infrastructure templates
- [ ] T18. Offboarding (R12): moved to Phase 3 (T19, T20)

## 5. Definition of Done (Phase 1)

- `cdk synth` passes with no unresolved `cdk-nag` findings, and all tests pass.
- A `dev` deployment to a sandbox account creates every Phase 1 resource and every SSM parameter in section 3.3.
- Re-running the deployment makes no changes.
- Every deployed resource that supports tags carries the R3.2 tags, and Cost Explorer can filter its cost by
  `pervaxis:domain` and `pervaxis:environment`.
- A print generated with the published values builds, starts, passes `/health/ready`, signs in through Cognito and
  answers a chat question, with no manual AWS setup other than setting the Frappe secret value.
- The `dev` fixed cost matches section 3.7 within a reasonable margin.

## 6. Decisions

- **D1. One AWS account per domain and environment** (for example `loanlytic-dev` and `loanlytic-prod` are separate
  accounts). This isolates production data, permissions and cost. SSM paths still include the domain and environment,
  so the contract does not change if environments are ever combined.
- **D2. TypeScript for the CDK app.** It has the most complete CDK ecosystem (including `cdk-nag`), and the proof of
  concept already uses it. The CDK CLI needs Node.js in every case.
- **D3. Press Infra deploys the pre-token Lambda.** Login with a tenant works for every print from the start, without
  each team setting it up.
- **D4. Deploys from the wizard run in GitHub Actions** (section 3.8). The Forge API only starts runs and reads their
  status, because it runs on AWS Lambda. Each account trusts GitHub through OIDC, so no AWS keys are stored.

### Identity decisions (2026-12-15)

- **No self sign-up.** Only a `PlatformAdmin` creates `TenantAdmin` users, and only a `TenantAdmin` creates other users. The
  print's admin backend enforces who may create whom; Press Infra creates the groups `PlatformAdmin`, `TenantAdmin`, `TenantUser`.
- **First PlatformAdmin is always `platformadmin@clarivex.tech`**, email pre-verified, no invitation email. A temporary
  password is generated into Secrets Manager (`pervaxis/<domain>/<env>/cognito/platform-admin`); only the secret's ARN is
  published to SSM. Cognito forces a new password at first sign-in.
- **Platform tenant ID:** a stable UUID v5 from account, domain and environment, set on that user and published to
  `/pervaxis/<domain>/<env>/tenancy/platform-tenant-id`. The print's initial tenant ID comes from it.
- **MFA is optional** (authenticator apps). Requiring it for everyone can only be chosen when a pool is created.
- **Pre-token Lambda:** the one handler in `pervaxis-cognito-token-generation/handler`, shared with the Token Enrichment
  print (`validate-print.py` fails if the two copies differ). No `USER_POOL_ID` setting: the invoke permission names the
  one pool, because the trigger and the function environment cannot reference each other.
- **Login return addresses:** `dev` only, `http://localhost:<port>/auth/callback` and `/login`, one port per vertical
  (default 4201). The hosted UI address is also a return address in every environment (Hosting stack, issue #291).
- **Delete protection on the user pool in `prod` only.** The pool is retained when its stack is deleted; the plan check
  treats a pool as a data resource, so replacing or removing it needs `REPLACE <domain>-<env>`.
- Cognito built-in email sender for now (about 50 emails a day).

## 7. Open items and assumptions

1. **Bedrock model access:** some models need a one-time access request per account in the console. Confirm which
   models are needed and whether access can be enabled from code.
2. **Frappe:** one Frappe site per domain (assumed), or shared?
3. **Developer access to RDS in `dev`:** bastion host, Session Manager port forwarding, or a temporary security-group
   rule.
4. **Existing `Templates/cdk`:** keep it for per-print infrastructure (section 1.3) and implement it with the ECS work.
