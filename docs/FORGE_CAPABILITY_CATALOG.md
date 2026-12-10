# Pervaxis Forge (Press) — Capability Catalog

**Purpose:** Decide quickly whether Forge can meet a new requirement, what it would take, and what to say about it.
**Source of truth:** the code, not marketing. Every status below was checked against `pervaxis-forge` at commit `7fbd78a` (2026-11-20).
**Companion:** `FORGE_CAPABILITY_SUMMARY.md` is a sales document and overstates several items. §12 lists the corrections. Use this catalog for requirement decisions.

---

## 0. How to use this for a new requirement

1. **Find the output type** (§1). If the requirement needs a type Forge can't generate (Worker, Scheduled Job, Library, Azure/GCP, GitLab), stop there.
2. **Check the hard rules** (§2). Several services are forced into a fixed shape (for example, every REST API is multi-tenant, PostgreSQL, Cognito). A requirement that conflicts with those rules needs a decision, not just a config change.
3. **Look up each capability** in §4–§7. Each row has a status:
   - ✅ **Live** — wired in code and template. Still run a generated print before promising it.
   - ⚠️ **Conditional / opt-in** — available only when the manifest enables it, or only partly wired.
   - ❌ **Not available** — flag exists but nothing implements it, or no code path.
   - ❓ **Unverified** — referenced in code but not confirmed end-to-end. Do not promise it without checking.
4. **Gap?** Decide: change the requirement, add a Genesis module, or extend the template. §11 lists the known gaps.

---

## 1. Output types (what Press can generate)

| Output type (`ServiceType`) | Template | Generator mapping | Status | Notes |
|---|---|---|---|---|
| REST API (BFF) — `RestApi` | `Templates/rest-api` | ✅ | ✅ Live | Deepest-audited. Multi-tenant only (§2). Service name must end in `-service`. |
| GraphQL — `GraphQL` | `Templates/graphql` | ✅ | ✅ Live (generation) | Feature depth not audited. Name ends `-service`. |
| gRPC — `Grpc` | `Templates/grpc` | ✅ | ✅ Live (generation) | Feature depth not audited. Name ends `-service`. |
| Angular Monolith (web) — `Monolithic` | `Templates/angular-monolith` | ✅ | ✅ Live (generation) | Audited (see §6). Requires `AngularAuth` (Cognito). `uiTargets` must be `["web"]` or `["web","mobile"]`. |
| Angular Shell (MFE host) — `AngularShell` | `Templates/angular-shell` | ✅ | ✅ Live (generation) | Name must end `-shell`. No `uiTargets`. |
| Angular Microfrontend (MFE remote) — `AngularMfe` / `AngularMfeRemote` | `Templates/angular-microfrontend` | ✅ | ✅ Live (generation) | Name must not end `-shell` or `-service`. |
| Ionic mobile — `Ionic` | `Templates/ionic-mobile` | ✅ | ⚠️ Generates, not audited | `uiTargets` must be `["mobile"]`. Summary calls this "Planned"; the code path exists. Run a print before promising. |
| Identity Token Enrichment — `IdentityTokenEnrichment` | `Templates/identity-token-enrichment` ❓ | ✅ | ❓ Unverified | AWS only. Cognito pre-token-generation Lambda. The template path does not resolve to a folder in the Engine's `Templates/`; a `Templates/` folder exists under `pervaxis-cognito-token-generation/`. Check before demoing. |
| Worker / Scheduled Job / Library — `Worker`, `ScheduledJob`, `Library` | none | ❌ | ❌ Not available | Enum values exist. No template, and the generator and API reject them. |
| Terraform IaC | `Templates/terraform` | ❌ | ❌ Not wired | Template exists. No code references it. `GenerateTerraform` vertical flag is stored but never read. |
| AWS CDK IaC | `Templates/cdk` | ❌ | ❌ Not wired | Same as Terraform. |
| Minimal / hello | `Templates/minimal` | ❌ | ❌ Not wired | Sample template. Not a product output. |

---

## 2. Hard rules (validator) — these shape every requirement

The manifest validator (`ManifestValidator.cs`) enforces these. A requirement that conflicts must be re-scoped.

| Rule | Consequence for a requirement |
|---|---|
| **Every REST API requires `MultiTenancy` = true** | No single-tenant REST API. |
| **REST API requires a PostgreSQL database** | No other database engine for REST prints. |
| **REST API requires Cognito JWT** | No REST API that uses only API keys. |
| **Multi-tenant prints cannot allow API keys** (`Cognito.AllowApiKey` must be false) | Machine-to-machine clients must use a Cognito token, not an API key. |
| **Tenant comes only from the access-token `tenant_id` claim** | Not from a header. (The summary's "X-Tenant-ID header" is wrong.) |
| **REST API requires a shared `InitialTenantId` GUID** across related services | Related services must share it. |
| **Service name rules by type** | REST/GraphQL/gRPC end `-service`; Shell ends `-shell`; MFE cannot end `-shell` or `-service`. Names must be kebab-case. |
| **Cognito pool ID format** `region_XXXX`; **client IDs** alphanumeric, `_` or `+` | Input validation at generation time. |
| **Angular monolith requires `AngularAuth`** (Cognito, public client, HTTPS domain, `openid` scope, `/auth/callback` redirect) | Web apps must use Cognito in this release. |
| **Cognito and Angular Cognito require AWS** | Azure/GCP identity is not available. |
| **`IncludeWorkspaceTasks`** requires a PostgreSQL, tenant-ready REST print with Cognito | Reference domain only in that combination. |
| **`BackgroundJobs.Provider`** accepts only `EventBridge` or `SqsLambda` | Accepted by the validator, but see §7 — not wired into templates. |
| **CloudWatch flag requires Serilog flag** | Logging rule. |

---

## 3. Manifest options (the knobs a requirement can turn)

| Option | Values / default | Effect |
|---|---|---|
| `ServiceType` | §1 | Chooses template. |
| `VerticalSlug`, `ServiceName`, `Product`, `ComponentPrefix` | kebab-case / required | Naming, namespaces, CloudWatch log group, Docker image. |
| `CloudProvider` | `AWS` (only fully supported) | Genesis package suffix. |
| `GenesisModules` | list (§4) | Which backend capability modules are wired. **Opt-in.** |
| `CanvasModules` | list (§5) | Which Angular UI modules are added. |
| `Database` | `engine: postgresql`, name, host, port, SSL | EF Core + readiness check. |
| `Auth` | `ApiKeyEnabled` (true), `JwtEnabled` (false), `MtlsEnabled` (false) | ⚠️ Flags exist in the model. `MtlsEnabled` has no template use (❌). |
| `Cognito` | pool ID, client IDs, admin group, `AllowApiKey` | JWT validation and policies. |
| `AngularAuth` | provider Cognito, pool, client, domain, scopes, redirect URLs | Browser OIDC sign-in. |
| `Resilience` | retry (true), circuit breaker (true), timeout (true), internal client (true), external client (false) | Templates wire the internal and external clients; see §6 for what the print shows. |
| `Observability` | Serilog (true), CloudWatch (true), OpenTelemetry (true), correlation ID (true), Prometheus (false) | CloudWatch and Prometheus flags are **not used** by templates (see §8). |
| `Validation` | FluentValidation (true) | Validator discovery and 400 mapping. |
| `Api` | base path, Swagger, CORS | Swagger off by default in the print. |
| `Queue` | provider, name, enabled, max retries | Used through the Messaging module and outbox. |
| `BackgroundJobs` | provider | ❌ Not wired (§7). |
| `Utilities` | PDF, template engine, hashing (all false) | ❌ Flags exist; no template uses them. |
| `MultiTenancy`, `InitialTenantId` | required for REST | §2. |
| `IncludeWorkspaceTasks` | bool | Reference CRUD domain (§2). |
| `TokenEnrichment` | region, pool ID | Identity Token Enrichment only. |
| `UiTargets` | `web`, `mobile` | §2. |

---

## 4. Genesis backend modules (opt-in, AWS-backed)

Genesis modules are separate NuGet packages (`Pervaxis.Genesis.<Name>.AWS` or cloud-agnostic). A print references only the modules selected in its manifest. Implementations live in Genesis, not in this repo. A `0` search hit in the print templates is expected, because templates only wire the generic `AddGenesis<Module>` call.

| Module | What it does | AWS backing | Cloud-agnostic | Status |
|---|---|---|---|---|
| **Caching** | Distributed cache (get/set/remove, multi-tenant key isolation) | ElastiCache (Redis) | no | ⚠️ Opt-in |
| **Messaging** | Publish/receive, batch, subscribe; drives the outbox | SQS + SNS | no | ⚠️ Opt-in |
| **FileStorage** | Upload, download, delete, presigned URLs | S3 | no | ⚠️ Opt-in |
| **Search** | Index, search, bulk index, tenant-prefixed indices | OpenSearch | no | ⚠️ Opt-in |
| **Notifications** | Email, templated email, SMS, push | SES + SNS | no | ⚠️ Opt-in |
| **Workflow** | Start, stop, get status of a workflow | Step Functions | no | ⚠️ Opt-in |
| **AIAssistance** | Text, embeddings, image generation | Bedrock | no | ⚠️ Opt-in |
| **Reporting** | Data exports, scheduled reports | Athena, QuickSight | no | ⚠️ Opt-in |
| **Idempotency** | Request deduplication | DynamoDB | no | ⚠️ Opt-in (`Genesis:Idempotency`) |
| **OData** | `$filter`, `$orderby`, `$top`, `$skip`, expand/count limits | — | **yes** | ⚠️ Opt-in (`Genesis:OData`) |
| **TransactionalLogging** | Structured audit log to CloudWatch (before/after state) | CloudWatch | no | ⚠️ Opt-in (`Genesis:TransactionalLogging`) |
| **FeatureFlags** | Feature flags and variants | AWS AppConfig | no | ⚠️ Opt-in (`Genesis:FeatureFlags`) |
| **Sanitization** | Input sanitization, XSS prevention, body-size limit | — | **yes** | ⚠️ Opt-in (`Genesis:Sanitization`) |

**Key point:** these are *not* always-on. The summary's "always included" for Idempotency, Feature Flags and Transactional Logging is wrong.

---

## 5. Canvas UI modules (Angular)

Canvas modules are npm packages `@pervaxis/canvas-<name>` at `^0.1.0` (pre-1.0). They are opt-in per UI print.

| Module | Package | Status |
|---|---|---|
| Workspace | `@pervaxis/canvas-workspace` | ⚠️ Pre-1.0 |
| Shell | `@pervaxis/canvas-shell` | ⚠️ Pre-1.0 |
| Layout | `@pervaxis/canvas-layout` | ⚠️ Pre-1.0 |
| Navigation | `@pervaxis/canvas-navigation` | ⚠️ Pre-1.0 |
| Auth | `@pervaxis/canvas-auth` | ⚠️ Pre-1.0 |
| Settings | `@pervaxis/canvas-settings` | ⚠️ Pre-1.0 |
| Profile | `@pervaxis/canvas-profile` | ⚠️ Pre-1.0 |
| Dashboard | `@pervaxis/canvas-dashboard` | ⚠️ Pre-1.0 |
| Notifications | `@pervaxis/canvas-notifications` | ⚠️ Pre-1.0 |
| Search | `@pervaxis/canvas-search` | ⚠️ Pre-1.0 |
| Reports | `@pervaxis/canvas-reports` | ⚠️ Pre-1.0 |
| Analytics | `@pervaxis/canvas-analytics` | ⚠️ Pre-1.0 |
| Admin | `@pervaxis/canvas-admin` | ⚠️ Pre-1.0 |
| Support | `@pervaxis/canvas-support` | ⚠️ Pre-1.0 |

Note: the generated monolith's `package.json` does not list any `@pervaxis/canvas-*` package. The only references are in the MFE template guides. Confirm the monolith path before claiming Canvas support for web apps.

---

## 6. Generated REST API print (`rest-api`) — built-in runtime

Verified in the template and in the generated `intake-service-scaffold` print.

### 6.1 Request pipeline (in order)
1. Correlation ID — accepts a valid GUID `X-Correlation-ID` or creates one; echoed in the response.
2. JWT propagation.
3. Exception handler — RFC 7807 Problem Details, with `correlationId` in the body. Maps 400, 403, 404, 409, 413, 499, 503, 500.
4. Security headers.
5. HTTPS redirect, response compression.
6. Audit log — one `Audit event` line per request (actor = `sub` claim, outcome, duration).
7. CORS (allowed origins from config; none by default).
8. Authentication → tenancy claim resolution → authorization.
9. Rate limiter — ⚠️ **off by default** (`Forge:RateLimiting:Enabled`). Partitions per user, falls back to IP.
10. Output cache — ⚠️ **off by default** (`Forge:OutputCaching:Enabled`).
11. Sanitization middleware — only when the Sanitization module is selected; off by default.
12. Health endpoints (anonymous, tenant-exempt): `/health` (liveness, no DB), `/health/ready` (PostgreSQL `SELECT 1`).
13. Controllers (authorized).

### 6.2 Feature table

| Capability | Status | Detail / default |
|---|---|---|
| Multi-tenancy (tenant from JWT `tenant_id`) | ✅ | Tenant-scoped EF Core query filter in tenancy templates. Health endpoints are tenant-exempt. Directory checks on by default. |
| Cognito JWT auth | ✅ | Authority built from pool ID. Bearer scheme. |
| API key auth | ❌ for REST | Not allowed with multi-tenancy (§2). |
| Authorization policies (`AdminGroup`, `PlatformAdmin`) | ✅ | From config. |
| PostgreSQL + EF Core | ✅ | Connection from secrets; password rotation (per `Database.md`). |
| Readiness and liveness | ✅ | As §6.1. Dockerfile HEALTHCHECK uses `/health`. |
| Structured logging (Serilog) | ✅ | Dev: console. Non-dev: CloudWatch group `/pervaxis/<vertical>/<service>`. Enrichers include TraceId/SpanId. |
| PII redaction in logs | ✅ | Sensitive keys (`password`, `secret`, `token`, `apiKey`, `email`, `phone`) masked; email addresses masked in other strings. |
| Distributed tracing (OpenTelemetry) | ✅ | ASP.NET Core, HttpClient, EF Core spans → OTLP. Default endpoint `localhost:4317`; set `OpenTelemetry__OtlpEndpoint` per environment. |
| Custom spans / metrics for developers | ❌ | The developer guide's ActivitySource and Meter examples are not registered (no `AddSource`, `WithMetrics`, or `AddMeter`). |
| Prometheus | ❌ | Flag exists; not implemented. |
| Outbound HTTP (internal, external) | ✅ | Internal client forwards caller JWT. External client sends only its own API key, never follows redirects. |
| Resilience (retry, circuit breaker, timeout) | ✅ | Internal: 3 retries, 30s timeout, breaker at 50% failure over 30s. External: 2 retries, 15s timeout. |
| API versioning (`/api/v1`) | ✅ | |
| Swagger / OpenAPI | ✅ | Off in Production; on in Development. |
| FluentValidation (auto-discovered) | ✅ | 400 mapping via `ValidationEndpointFilter`. |
| Idempotency, feature flags, transactional logging, OData, sanitization | ⚠️ | Only if selected as Genesis modules (§4). |
| Outbox + relay (messaging-backed) | ✅ | Only when Messaging is selected. Relay runs as a hosted service. |
| Workspace Tasks reference domain | ✅ | Only when `IncludeWorkspaceTasks` is true (§2). |
| Secrets Manager | ⚠️ | `UseSecretsManager` is false in base config and true in Production config. API key rotates without redeploy when enabled. |
| Data classification | ✅ | `DefaultClassification`, `SensitiveKeys`. |
| Docker | ✅ | Multi-stage, non-root user, port 8080, HEALTHCHECK. |
| LocalStack compose | ✅ | LocalStack + PostgreSQL. |
| GitHub Actions workflows | ✅ | Templates in `.github/`. Feature depth not audited. |
| Utilities (PDF, template engine, hashing) | ❌ | Flags exist; no template uses them. |
| mTLS | ❌ | Flag exists; not implemented. |
| Background jobs (EventBridge / SQS-Lambda) | ❌ | Accepted by validator; not wired. |

### 6.3 Observability detail (what each print emits)

| Signal | Dev | Production |
|---|---|---|
| Logs | Console (Serilog minimum Information; Microsoft logging Debug) | CloudWatch only. Production config sets Microsoft logging to Warning, so Information events are likely dropped (G1) |
| Traces | OTLP + console exporter | OTLP to `localhost:4317` unless overridden (gap G2) |
| Metrics | none | none |
| Audit | `Audit event` lines (including health probes, gap G4) | same |

Gaps: see §11.

---

## 7. Generated Angular monolith (`angular-monolith`) — built-in runtime

Verified in the generated `intake-ui-service-scaffold` print.

| Capability | Status | Detail |
|---|---|---|
| Cognito OIDC sign-in | ✅ | `oauth4webapi`; callback route `/auth/callback`; runtime config from `assets/app-config.json`. |
| Auth interceptor (bearer token) | ✅ | |
| Correlation ID per HTTP call | ✅ | `X-Correlation-Id` (UUID). Not logged or returned to the user; the API's CORS does not expose the response header to JavaScript. |
| Retry interceptor | ✅ | Reuses the same correlation ID on retries. |
| Loading interceptor | ✅ | |
| Error interceptor | ✅ | Logs 401, 403, 5xx; no correlation ID in the log. |
| Global error handler | ✅ | Logs to console. |
| Remote error reporting (Sentry, RUM, etc.) | ❌ | `ErrorReporter` is a no-op in production. |
| Logging to a backend | ❌ | `LoggerService` writes to the browser console only. |
| Browser tracing (OpenTelemetry / traceparent) | ❌ | None. |
| Inactivity logout (15 min) | ✅ | `InactivityService`. |
| Cross-tab logout sync | ✅ | `AuthSyncService`. |
| Permission guard | ✅ | `permissionGuard(...)`. |
| Stack | ✅ | Angular 21, **PrimeNG**, **AG Grid**, Angular CLI. Not Angular Material or Nx (the summary is wrong). |
| Architecture tests | ⚠️ | `test:architecture` script (`domain-tool.spec.mjs`) is present. Its assertions were not reviewed. |
| Container | ✅ | nginx on 8080, non-root, `/healthz`, security headers, no-cache config. |
| Mobile target | ⚠️ | `uiTargets` `["web","mobile"]` allowed by validator; mobile path not audited. |

---

## 8. Press generator (the platform itself)

Verified in `pervaxis-forge-api`.

| Capability | Status | Detail |
|---|---|---|
| Single generation (`POST /api/v1/generate`) | ✅ | Returns a zip / result. |
| Zip download | ✅ | `POST …/zip`. |
| Batch generation | ✅ | `POST …/batch`. Batch size limit not verified. |
| Manifest validation without generating | ✅ | `POST …/validate`. |
| Audit log of generations | ✅ | `GET …/audit/{slug}`. Whether each entry stores the full manifest is not verified. |
| List and regenerate services | ✅ | `GET`/`POST …/services`. |
| Vertical enrollment and management | ✅ | CRUD and validate endpoints. |
| Connectivity check (AWS STS `AssumeRole` dry-run) | ✅ | `VerticalConnectivityValidator`. |
| GitHub repo creation, branch protection, initial commit | ✅ | Wired into `GenerationService.GenerateAsync`. Depends on vertical source-control config. |
| Module catalog API (`/modules`, `/canvas-modules`, `/capabilities`) | ✅ | Lets a client pick modules programmatically. |
| Deterministic output | ✅ | Scriban templates, no AI in generation. |
| Credential encryption at rest | ❓ | Data Protection referenced in `Program.cs`. Not verified in detail. |
| Role-based access (`forge-admin` / `forge-viewer`) | ❓ | Auth policies exist; these role names were not found in code. |
| **Deploy Now (AWS resource provisioning)** | ❌ | `AwsDeploymentService` and `IAwsDeploymentService` are empty stubs with a TODO. Nothing calls them. |
| Terraform / CDK generation | ❌ | Not wired (§1). |
| Multi-cloud (Azure, GCP) | ❌ | AWS only. |
| GitLab, Azure DevOps | ❌ | GitHub only. |
| Automated test suite | ✅ | 35 test files across Engine and API test projects. Coverage percentage not measured. |

---

## 9. Requirement fit guide (quick reference)

| Requirement type | Fit | What to say |
|---|---|---|
| Multi-tenant business REST API on AWS with Cognito and PostgreSQL | **Strong** | Generated with tenancy, auth, audit, tracing, resilience, Docker, CI. |
| Single-tenant REST API | **No** | Validator blocks it. Needs a platform decision. |
| REST API secured by API key only | **No** | Multi-tenant prints require Cognito JWT. |
| Machine-to-machine client | **Partial** | Use a Cognito client-credentials token. API keys are not allowed on REST prints. |
| Web app with Cognito login | **Strong** | Angular monolith with OIDC, guards, interceptors, Docker. |
| Micro-frontend architecture | **Strong** | Shell and MFE prints exist (generation only; not audited). |
| Mobile app | **Partial** | Ionic template exists; not audited. Run a print first. |
| Caching, queues, file storage, search, email/SMS, workflows, AI, reporting | **Strong (opt-in)** | Select the Genesis modules; they are AWS-backed with a cloud-agnostic interface. |
| Feature flags, idempotency, transactional audit logs | **Strong (opt-in)** | Select the Genesis module. Not on by default. |
| Input sanitization / XSS | **Strong (opt-in)** | Sanitization module. Not on by default. |
| Rate limiting, output caching | **Available, off** | Config toggles, off by default. |
| Metrics / dashboards from the app | **Gap** | No metrics exporter wired. See §11. |
| Scheduled jobs, background workers, shared libraries | **No** | Not generatable. |
| Azure or GCP hosting | **No** | AWS only. |
| GitLab or Azure DevOps repos | **No** | GitHub only. |
| Automated AWS provisioning from Press ("Deploy Now") | **No** | Stub. |
| Terraform or CDK infrastructure code | **No** | Not generated, despite templates. |
| Identity token enrichment (Cognito Lambda) | **Verify** | Generator path exists; template path unconfirmed. |
| Developer-written custom tracing or metrics | **Gap** | Examples in the developer guide do nothing (§11). |

---

## 10. Corrections to `FORGE_CAPABILITY_SUMMARY.md`

Before you use the summary with a client, correct these:

| Summary says | Code says |
|---|---|
| Monolithic Angular web app: "Planned" | Template, generator mapping, and validator rules exist. Generates; run a print before promising. |
| Ionic mobile: "Planned" | Template and generator mapping exist. Not audited. |
| Terraform and CDK "both generated for every print" | Templates exist but are not wired. Nothing generates them. |
| "Deploy Now" provisions AWS resources | Stub. Not implemented. |
| Idempotency, feature flags, transactional logging "always included" | Opt-in Genesis modules. |
| "12 Genesis modules registered by default" | 13 modules, all opt-in. Nothing is registered by default. |
| Metrics from all Genesis modules are exported | The print registers no meter provider. Metrics are not exported. |
| Correlation IDs wired into metrics | Not true. |
| Tenant from `X-Tenant-ID` header | Tenant comes only from the JWT `tenant_id` claim. |
| "Dual scheme auto-selects JWT vs API key" for REST | Not for REST prints. Multi-tenant prints reject API keys. |
| Rate limiting and output caching enabled | Both off by default. |
| Angular Material, Nx 22.7 | Monolith uses PrimeNG and AG Grid on Angular CLI. |
| Dev and prod environment files via `file replacements` | Build-time flag only; deployment config is runtime `app-config.json`. |
| Reference `features/_reference` CRUD module in the shell design | The monolith uses `platform/` and `domains/` folders. |
| Sub-2-second generation, "100% first-time build success", "90%+ test coverage", "99.9% setup reduction" | Not verified by this review. Remove or back with measured numbers before presenting. |
| Role-based access (`forge-admin`/`forge-viewer`) | Not found in code. |
| "Every generation logged with full manifest" | Audit entries exist. Manifest storage not verified. |
| Circuit breaker returns 503 with `Retry-After` | 503 mapping exists. `Retry-After` header not found. |

---

## 11. Known gaps

| ID | Gap | Where | Effect | Fix size |
|---|---|---|---|---|
| G1 | Production logs may drop Information-level events (Production `Logging:LogLevel` Warning) | REST print `appsettings.Production.json` | Audit `succeeded`/`rejected` and request logs may be missing in prod. Needs a run to confirm. | Small |
| G2 | OTLP endpoint defaults to `localhost:4317` in every environment | REST print `appsettings.json` | Traces lost unless a collector is local. | Small |
| G3 | Custom spans and meters in the developer guide are not registered | REST print and template | Developer examples do nothing. | Small |
| G4 | Audit log records health-check probes | REST print `ForgeHost` | Noise in non-prod; audit trail polluted. | Small |
| G5 | Metrics not exported; Prometheus flag unused | Engine `ObservabilityConfig`, REST template | No dashboards or alerts from the app. | Medium |
| G6 | CloudWatch flag unused (sink always on outside Development) | Engine and REST template | Config flag misleads. | Small |
| G7 | UI has no remote logging, error reporting, or browser tracing | Angular monolith | Production UI errors are invisible server-side. | Medium |
| G8 | Correlation ID from UI not logged or retrievable | Angular monolith | Can't match a user error to API logs. | Small |
| G9 | Shipped observability guides describe Genesis providers, not the print | `.claude/guides` in prints | Developers follow the wrong pattern. | Small |
| G10 | Terraform and CDK templates not wired; `GenerateTerraform` unused | Engine and API | IaC not generated. | Medium–Large |
| G11 | Deploy Now stub | API `AwsDeploymentService` | No automated provisioning. | Large |
| G12 | Background jobs, Utilities, mTLS flags not wired | Engine models and templates | Accepted in manifest but no effect. | Medium each |
| G13 | Worker, Scheduled Job, Library service types not generatable | Engine and API | Requirements for these need a new template. | Medium–Large each |
| G14 | Identity Token Enrichment template path unresolved | Engine `PrintGenerator` | Generation may fail. | Verify first |
| G15 | Azure, GCP, GitLab, Azure DevOps not implemented | Architecture | Out of scope today. | Large |

---

## 12. Open verification items (before a client demo)

1. Run one REST print end to end (generate, build, test, start in Production mode) to confirm G1 and G2.
2. Run one Angular monolith print to confirm the UI runtime and build.
3. Generate an Ionic print and an Identity Token Enrichment print to confirm G14 and the Ionic status.
4. Confirm the Press deploy and GitHub flow end to end in a test vertical.
5. Confirm the role names and credential encryption (§8 ❓ rows).
6. Measure, or drop, the performance and quality numbers in the summary.

---

*Catalog generated from `pervaxis-forge` @ `7fbd78a`. Statuses reflect code review, not a full run. Update this catalog when the code changes.*
