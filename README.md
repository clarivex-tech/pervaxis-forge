# Pervaxis Forge

**Accelerating Innovation Through Automation**
*Clarivex Technologies — Internal Platform Tool*

> **Last verified against the code:** `develop` @ `d6a4b9a` (2026-12-15). This README describes what the code does today. Where older documents disagree, trust the code and this file. See [Documentation](#documentation) for which documents are current.

---

## What is Forge?

Pervaxis Forge is a project factory. A platform administrator picks a business vertical, chooses the kind of service and the capabilities it needs, and Forge generates a ready-to-build codebase from deterministic templates — source code, tests, Docker setup, CI workflows, developer documentation and AI-assist guides. It can push the result to a new private GitHub repository or hand it back as a ZIP.

Generation is **template-driven and deterministic**: there is no AI in the generator itself. Generated projects give teams a working, secured, multi-tenant platform layer so they can start writing business logic.

Forge generates the **platform layer**, not the business domain. A generated service ships with a reference module (workspace tasks) as a pattern to copy; entities, business rules and most module usage code are written by the development team.

---

## How It Works

### 1. Vertical enrollment *(one time per business domain)*
Register a vertical (for example a product line) with its owner, AWS account and IAM role, region, and environment defaults. Forge checks connectivity by assuming the role (AWS STS) and checking GitHub access.

### 2. Domain infrastructure — Press Infra *(optional, one time per domain and environment)*
From the Launchpad, an admin can run **Press Infra**, a separate CDK app that creates the identity foundation a generated REST API needs in the vertical's AWS account: a Cognito user pool with tenant claim enrichment, three groups, a first platform admin, and the chat usage table. The Forge API starts the run through a GitHub Actions workflow (`plan` or `deploy`, with typed confirmation) and later reads the published values back from SSM when generating.

### 3. Service generation *(everyday use)*
Pick a vertical, a service type, and capabilities in the Launchpad wizard. Forge validates the manifest, renders the templates, and either pushes a new private repository (with `main` and `develop`) or returns a ZIP. Every generation is audit-logged and can be regenerated from its stored manifest.

---

## What Forge Can Generate

| Service type | Template | State |
|---|---|---|
| REST API (.NET 10) | `rest-api` | **Production-style.** The deepest template. See below. |
| Angular monolith (web, optional mobile target) | `angular-monolith` | **Production-style.** Cognito sign-in, platform admin screens, domain plugin layout, chat UI. |
| GraphQL service (.NET 10, HotChocolate) | `graphql` | **Skeleton.** Hello query and placeholder mutation. API-key auth only, no tenancy. |
| gRPC service (.NET 10) | `grpc` | **Skeleton with mature plumbing.** One Hello RPC, API-key auth only, no tenancy, strong CI gates. |
| Angular shell | `angular-shell` | **Starter.** One home route, bearer interceptor, chat launcher. No login UI. |
| Angular microfrontend | `angular-microfrontend` | **Starter.** An Nx library with a reference CRUD module. |
| Ionic mobile | `ionic-mobile` | **Skeleton.** Working chat page; no sign-in flow. |
| Identity token enrichment | embedded from `pervaxis-cognito-token-generation` | **Working.** AWS-only SAM/CloudFormation package for a Cognito pre-token Lambda that writes the `tenant_id` claim. Attached to the pool manually. |

**Not generatable:** Worker, ScheduledJob and Library service types exist in the code but are rejected. Terraform and CDK templates under `Templates/terraform` and `Templates/cdk` are empty placeholders and are not used by the generator.

### The generated REST API

Every REST API print is forced into one shape: **multi-tenant, PostgreSQL, Cognito.**

- **Tenancy:** shared database and schema, tenant taken only from the validated `tenant_id` access-token claim, composite `(TenantId, Id)` keys, global EF Core query filters, a tenant directory that blocks suspended or unknown tenants, and a tenant management API.
- **Security:** Cognito JWT validation (access tokens, allowed client IDs), fail-closed authorization, role policies, security headers, CORS, optional rate limiting, BCrypt hashing service, data redaction in logs.
- **Platform admin API:** tenants, tenant users and invitations, roles, company links, `GET /me`. Optional Cognito user provisioning.
- **Data:** EF Core 10 on PostgreSQL with Secrets Manager credential rotation, pre-written migrations, and a transactional outbox (see limitations).
- **Cross-cutting:** RFC 7807 errors, FluentValidation, correlation IDs, request audit log, Serilog with CloudWatch, OpenTelemetry tracing, Polly resilience for outbound HTTP, health endpoints, Swagger.
- **Chat assistant (always emitted, off by default):** streaming chat API on Bedrock Converse, a tool-calling loop with read-only tools, a per-tenant token usage ledger in DynamoDB, and usage limits. Document search is not implemented yet.
- **Optional modules:** entitlements (per-tenant and per-role feature switches), Frappe connector, OData, sanitization.
- **Delivery:** Dockerfile, LocalStack compose, tests (about 200 test methods), architecture tests, `.claude` guides and skills, developer reference docs.

### The generated Angular monolith

- Angular 21, PrimeNG, AG Grid, plain Angular CLI (not Nx).
- Cognito sign-in with authorization code and PKCE, token revoke, cross-tab logout, inactivity timeout, auth, tenant and permission guards, runtime configuration from `assets/app-config.json`.
- Platform admin screens: tenants and tenant users, roles, optional entitlements, settings and appearance.
- A domain plugin layout (`domains/<name>/`) with a build-time domain registry and architecture tests. A reference workspace domain ships on mock data.
- Chat panel that talks to the REST API's chat endpoints.
- Dockerfile with unprivileged nginx, CI workflow.

---

## Modules

**Genesis backend modules** (opt-in, AWS-backed): Caching (ElastiCache), Messaging (SQS/SNS), FileStorage (S3), Search (OpenSearch), Notifications (SES/SNS), Workflow (Step Functions), AIAssistance (Bedrock), Reporting (Athena/QuickSight), Idempotency (DynamoDB), TransactionalLogging (CloudWatch), FeatureFlags (AppConfig), OData, Frappe, Entitlements, Sanitization.
For most modules the generator adds the package reference, DI registration and an empty configuration section. Consumer code is written by the team. Wired generator support exists for OData, Sanitization, Entitlements, Frappe and Chat.

**Canvas Angular libraries** (`@pervaxis/canvas-*`, version `^0.1.0`): workspace, shell, layout, navigation, auth, settings, profile, dashboard, notifications, search, reports, analytics, admin, support. The Canvas packages are published from another repository.

---

## Rules and Limits

- **Cloud:** AWS only. Azure and GCP are shown as "coming soon".
- **Source control:** GitHub only. Generated repositories are private and created in a single Forge-owned organization.
- **Database:** PostgreSQL only for generated services.
- **Naming:** REST, GraphQL and gRPC service names end in `-service`; shells end in `-shell`; microfrontends end in neither.
- **REST API:** requires multi-tenancy, an initial tenant GUID, PostgreSQL and Cognito. API keys are not allowed on multi-tenant services.
- **Angular monolith:** requires Cognito configuration.
- **Manifest options that currently have no effect** on the generated output: Prometheus, mTLS, PDF, template engine, background-job provider, and the `hashing` toggle (hashing is always included).

---

## Forge's Own Infrastructure

| Folder | What it is |
|---|---|
| `pervaxis-forge-api` | The .NET 10 Engine (Scriban templates) and the ASP.NET Core API. PostgreSQL with EF Core. Runs as an AWS Lambda behind an HTTP API. |
| `pervaxis-forge-launchpad` | The Angular admin UI: vertical dashboard, enrollment wizard, generation wizard, Press Infra step. |
| `pervaxis-forge-platform` | CDK app for Forge itself: data, UI (S3 + CloudFront), API (Lambda) and access (GitHub OIDC) stacks. |
| `pervaxis-forge-infra` | The Press Infra CDK app: identity stack and chat usage stack for a domain account. |
| `pervaxis-cognito-token-generation` | The Cognito pre-token Lambda handler and the templates for the identity token enrichment service type. |
| `bruno/`, `scripts/`, `.github/workflows/` | API collection, helper scripts, CI/CD for Forge and for Press Infra runs. |

---

## Known Limitations

- **No automated resource provisioning from the wizard.** The "Deploy Now" service is an unimplemented stub. Infrastructure provisioning today means Press Infra (identity and chat usage only). Network, database and observability stacks are planned, not built.
- **No Terraform or CDK for generated services.**
- **Domain code is not generated.** Entities, business rules and most Genesis module consumers are written by the team.
- **Outbox publishing is a placeholder.** The relay marks messages processed without publishing to SQS; implement the publish step before relying on messaging.
- **Chat has no document search yet.** A Bedrock knowledge-base retriever is planned.
- **Generated CI:** the REST template includes two workflows written for Forge's own repository layout (`forge-pr-check.yml`, `forge-deploy.yml`); remove or adapt them in a generated repo. The shell and microfrontend deploy steps are TODO placeholders.
- **No Module Federation.** Angular shell and microfrontend are tied together through shared packages, not runtime remotes.
- **Batch generation** does not push to GitHub, does not report per-item errors, and does not record services for the services list.
- **Launchpad user login** through Cognito is planned. Treat the Launchpad as an internal tool.
- **Engine test suite** has had failures since 2026-12-05 and is non-blocking in CI. Performance and coverage figures from earlier documents have not been verified.

---

## Repository Structure

```
pervaxis-forge/
├── pervaxis-forge-api/               Engine + API (.NET 10)
│   └── src/Pervaxis.Forge.Engine/Templates/   rest-api, graphql, grpc,
│                                              angular-shell, angular-microfrontend,
│                                              angular-monolith, ionic-mobile, ...
├── pervaxis-forge-launchpad/         Admin UI (Angular, Nx)
├── pervaxis-forge-platform/          CDK for Forge itself
├── pervaxis-forge-infra/             CDK for Press Infra (per domain account)
├── pervaxis-cognito-token-generation/ Cognito pre-token Lambda + templates
├── docs/                             Specifications, plans and references
├── .kiro/specs/                      Feature specs
├── .github/workflows/                CI/CD
├── bruno/                            API collection
└── scripts/
```

---

## Documentation

| Document | Status | Use it for |
|---|---|---|
| [FORGE_CAPABILITY_CATALOG.md](docs/FORGE_CAPABILITY_CATALOG.md) | Code-checked on 2026-11-20; partly behind newer work | Requirement-fit decisions. Predates chat, Press Infra, Frappe and entitlements. |
| [FORGE_MULTITENANCY_V1_SPEC.md](docs/FORGE_MULTITENANCY_V1_SPEC.md) | Current design | How tenancy and Cognito claims work |
| [FORGE_PRESS_INFRA_V1_SPEC.md](docs/FORGE_PRESS_INFRA_V1_SPEC.md) | Partly built | Press Infra design (identity and chat done; other stacks planned) |
| [FORGE_PLATFORM_ACCOUNT_PLAN.md](docs/FORGE_PLATFORM_ACCOUNT_PLAN.md) | Draft | Forge's own AWS account design |
| [FORGE_GITHUB_STUDIO_SPEC.md](docs/FORGE_GITHUB_STUDIO_SPEC.md) | Current | How generated repositories are created |
| [LAUNCHPAD_AI_REQUIREMENTS.md](docs/LAUNCHPAD_AI_REQUIREMENTS.md) | Draft, no code | Planned requirements-to-estimate assistant |
| [BACKLOG.md](docs/BACKLOG.md) | Current | Deferred work |
| [FORGE_OVERVIEW.md](docs/FORGE_OVERVIEW.md) | Out of date | Early business case |
| [FORGE_TECHNICAL_SPECIFICATION.md](docs/FORGE_TECHNICAL_SPECIFICATION.md) | Out of date | Early architecture |
| [FORGE_CAPABILITY_SUMMARY.md](docs/FORGE_CAPABILITY_SUMMARY.md) | Out of date | Marketing summary; see the catalog's corrections |
| [FORGE_BLUEPRINT_BFF.md](docs/FORGE_BLUEPRINT_BFF.md), [FORGE_BLUEPRINT_UI.md](docs/FORGE_BLUEPRINT_UI.md) | Historical | Original phase plans |

---

## Current Focus

Press Infra (identity and chat stacks built; network, database and observability stacks planned), the Forge platform account, GitHub Studio repository creation, the chat assistant (Bedrock client built; knowledge retrieval planned), multi-tenancy verification against a live Cognito pool, and production-readiness work on the Angular monolith and shell.

---

## Contributing

Work follows `feature/*` → `develop` → `main` through pull requests. No direct commits to `develop` or `main`, and merging to `develop` deploys to AWS, so only the owner merges. Start with the [developer guide](docs/DEVELOPER_GUIDE.md) and follow the [Developer Execution Protocol](docs/DEVELOPER_PROTOCOL.md) for every issue; AI assistants also follow [AGENTS.md](AGENTS.md).

---

*Pervaxis Forge — Clarivex Technologies © 2026*
