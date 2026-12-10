# Forge Platform Account (plan for approval)

Status: draft for review. Nothing in this plan has been created yet.

## 1. Goal

Move all Forge operations out of the Ambeeka account (`clarivex-accp`, 072531338071) into a new AWS account,
**Forge** (`024711275595`, `forge@clarivex.tech`, AWS profile `pervaxis-forge`), that holds Forge and nothing else. Everything is created from code (a CDK app), with the standard
Pervaxis tags and cdk-nag checks, and kept as small and cheap as possible.

## 2. Decisions

| # | Decision | Rejected |
|---|---|---|
| F1 | New account **Pervaxis Forge**, Forge only | Re-using NonProd (801290477300), which holds other Pervaxis resources |
| F2 | **Lean** database: one `db.t4g.micro` PostgreSQL, single Availability Zone | A standby copy in a second zone (~2x cost) |
| F3 | **No backups and no snapshots.** If the database is lost, vertical records are lost; generated code is safe in GitHub. Deletion protection stays on (free). | Daily backups |
| F4 | Database is **reachable from the internet**, protected by a long password that RDS rotates every 7 days and by required TLS. Accepted until Forge earns revenue (decided 2026-12-10); then move it to private subnets. | Private database (needs a NAT, ~$7–36/month) |
| F5 | The Lambda runs **outside a VPC**, so it reaches GitHub and other AWS accounts directly. **No NAT.** | Small NAT server; AWS NAT gateway |
| F6 | Testing uses the **deployed Launchpad** for now (decided 2026-12-10). Local API development later uses **PostgreSQL in Docker**, with its own test data. | Shared database; in-memory database |
| F7 | Forge reads the database password from Secrets Manager at startup; the password rotates automatically | Password typed into settings (broke on 2026-12-09) |
| F8 | GitHub deploys sign in with OIDC (no stored AWS keys), like Press Infra | Access keys in GitHub secrets |

## 3. What gets created in Pervaxis Forge (us-east-1)

New CDK app `pervaxis-forge-platform/` (TypeScript, same conventions as `pervaxis-forge-infra/`).

| Stack | Resources | Name |
|---|---|---|
| Network | VPC, 2 zones, public subnets only, no NAT; database security group allows PostgreSQL (5432) | `pervaxis-forge-vpc` |
| Data | PostgreSQL 17, `db.t4g.micro`, 20 GB gp3, encrypted, deletion protection, backups off; password in Secrets Manager (rotated by RDS) | `pervaxis-forge-db`, database `forge` |
| API | Forge API Lambda (.NET 10, 512 MB), outside a VPC; HTTP API Gateway in front | `pervaxis-forge-api` |
| Secrets | API key, Press Infra GitHub token | `pervaxis/forge/api-key`, `pervaxis/forge/press-infra-github-token` |
| UI | S3 bucket and CloudFront for the Launchpad UI | `pervaxis-forge-launchpad` |
| Access | GitHub OIDC provider and deploy role for the Forge workflows | `pervaxis-forge-deploy` |

Migrations: the deploy workflow applies database migrations from the GitHub runner, reading the password from
Secrets Manager through its OIDC role. The laptop is not used for this.

Hardening for the public database: TLS required (`rds.force_ssl`), RDS-managed password rotated every 7 days, the
application uses a non-default database name, and public access is a single setting to turn off later.

## 4. Changes in code

1. Forge API: remove the in-memory database (`Forge:LocalMode`) and the fake sample verticals. Read the database
   password from Secrets Manager (F7). Tests keep their in-memory database.
2. Local development: `docker compose` file with PostgreSQL 17 on `127.0.0.1:5432`; `run-forge-local.ps1` starts it
   and applies migrations. **Docker Desktop is not installed on the laptop yet.**
3. Deploy workflows (`forge-deploy.yml`, `launchpad-deploy.yml`): target the new account with OIDC.
4. Press Infra: domain accounts must trust the Forge account. `bootstrap-account.ps1` gets a read role
   `pervaxis-forge-read` (read `/pervaxis/*` SSM only) that the Forge Lambda can assume. Today local Forge uses
   `OrganizationAccountAccessRole`, which only the management account can assume.

## 5. Rough monthly cost (us-east-1, on-demand)

| Item | Cost |
|---|---|
| PostgreSQL `db.t4g.micro` + 20 GB | ~$14 |
| Public IPv4 address for the database | ~$3.60 |
| Lambda, API Gateway, S3, CloudFront (light use) | ~$1–3 |
| Secrets Manager (2–3 secrets) | ~$1 |
| **Total** | **~$20** |

## 6. Order of work

1. You create the account **Pervaxis Forge** and send its ID. I add an AWS profile and CDK-bootstrap it (ask first).
2. Build `pervaxis-forge-platform` with tests; show you the preview (`cdk diff`); deploy after your OK.
3. Code changes in section 4; deploy the API and UI to the new account; enroll `onboardtest` and test the wizard end
   to end.
4. After it works: shut down Forge in Ambeeka (Lambda `forge-lambda-dev-api`, API Gateway `forge-api-gateway-dev`,
   database `forge-dev`, bucket `forge-launchpad-accp`) — only with your OK.

## 7. Security findings to handle

- **API key in the public repo:** `environment.accp.ts` contains the deployed API key, and the repo is public. The new
  account gets a new key, and the old key dies with the old setup. A key built into a browser app is never secret;
  a proper user login (Cognito) for the Launchpad is the real fix (Phase 3).
- **Tokens stored as plain text** in the database (Phase 3, already agreed). With the database reachable from the
  internet (F4), a break-in would expose these tokens, so give vertical tokens the smallest permissions possible
  until they are encrypted.

## 8. Out of scope

Standby database, backups, NAT, private database (after revenue), token encryption (Phase 3), Launchpad user login
(Phase 3).
