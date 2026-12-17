# Forge Platform Backlog

Items tracked for future implementation. Prioritized by impact.

## Platform roadmap (updated 2026-12-17)

Where things stand: Forge runs in its own AWS account (`024711275595`). The wizard onboards a domain (Press Infra: chat
usage table and Identity/Cognito), generates a print and pushes it to a private repository in `clarivex-studio` with
`main` and `develop` (default `develop`). Specs: `FORGE_PRESS_INFRA_V1_SPEC.md`, `FORGE_PLATFORM_ACCOUNT_PLAN.md`,
`FORGE_GITHUB_STUDIO_SPEC.md`.

### Next (in this order)
- [ ] Local port per vertical (4201, 4202, ...), saved with the vertical; the print's dev server uses the same port
- [ ] Generation wizard fills Cognito and the tenant ID from SSM (no more placeholders)
- [ ] Default manifest ("Quick start"): standard BFF + UI prints, push `-bff` and `-ui`, then a "Deploy from main?" step
- [ ] App hosting and a deploy role per domain account (Press Infra)
- [ ] Deploy-from-`main` pipelines in each print repo (GitHub Actions, OIDC)

### Press Infra, later
- [ ] Database (RDS), Knowledge Base (S3 Vectors), integration secrets (Frappe)
- [ ] Foundation: budget alarm
- [ ] Observability in Grafana Cloud (token per domain account in Secrets Manager)
- [ ] Domain accounts: stage and prod login return addresses once UI hosting exists

### Phase 3
- [ ] Encrypt stored tokens (vertical GitHub columns are now unused; remove them in a clean-up migration)
- [ ] Launchpad login (the UI API key is built into the browser app and is not a secret)
- [ ] "Remove infrastructure" button: deletes everything including data in every environment (T19, T20 in the Press Infra spec)
- [ ] GitHub App instead of a token for `clarivex-studio`

### Fixes and housekeeping
- [ ] Print generator tests: about 50 failing since 2026-12-05 (Engine and generated sample prints); they report but do not block deploys
- [ ] CI: add a PR check for `pervaxis-forge-platform` (build, tests, cdk-nag, synth); only `pervaxis-forge-infra` has one today
- [ ] Release: merge `develop` into `main` (PR #275), then set `PressInfra:GitHub:Ref` to `main`
- [ ] Rotate the `clarivex-studio` GitHub token before **2027-03-15** (secret `pervaxis-forge/github-studio-token`)
- [ ] Ambeeka account: cancel the CloudFront pricing plan, then delete distribution `E1E36KRS04IZ2C`
- [ ] Ambeeka database `forge_dev`: old Forge tables are harmless; remove only if wanted (the vending app shares it)
- [ ] Docker for local API work (the in-memory database is gone)

### Ideas
- [ ] **Apex** (internal agentic system on top of Forge): Architecture agents onboard apps through Forge; engineering agents
  change code through pull requests; production support agents start read-only. Needs approval gates for prod, deletes and
  IAM, narrow per-agent credentials, cost/loop limits and a change record. Depends on app hosting and deploy pipelines.

---

## Backend Template Reference Modules

### REST API Template (`Templates/rest-api/`)
- [ ] Reference controller (endpoint patterns, DTOs, validation)
- [ ] Reference service layer (business logic separation)
- [ ] Reference repository (EF Core / DynamoDB data access)
- [ ] Kiro steering file (thin controllers, service layer, result pattern)
- [ ] VERTICAL_HANDBOOK.md (endpoint naming, error format, pagination)
- [ ] Production readiness audit + fixes (same process as Angular templates)

### GraphQL Template (`Templates/graphql/`)
- [ ] Reference query/mutation (resolver patterns, input/return types)
- [ ] Reference data loader (N+1 prevention)
- [ ] Kiro steering file (nullability, pagination via connections, field auth)
- [ ] VERTICAL_HANDBOOK.md (schema conventions, error handling)
- [ ] Production readiness audit + fixes

### gRPC Template (`Templates/grpc/`)
- [ ] Reference .proto file (message/service definition conventions)
- [ ] Reference service implementation (generated interface pattern)
- [ ] Kiro steering file (proto naming, error codes, streaming)
- [ ] VERTICAL_HANDBOOK.md (proto versioning, backward compatibility)
- [ ] Production readiness audit + fixes

### REST Print Hardening — Deferred Review Findings
- [ ] Rate limiting: enabled by default with sensible limits; distributed limits across instances (Redis or API gateway). Until then, document that limits are per instance and off by default.
- [ ] Business audit trail: business action names, target record IDs and before/after values (who changed which record), as a Core `IAuditLogger` package. Prints already log one request-level audit entry per request with actor ID and outcome.
- [ ] Application data encryption: field-level encryption with KMS-managed keys; decide searchability and key rotation. Database encryption at rest covers the baseline meanwhile.
- [ ] Data classification enforcement: field-level PII/sensitivity tags that drive redaction, exports, AI prompts and encryption (shared Core design with encryption). Until then, document that classification is a label only.
- [ ] CORS: Expose `WWW-Authenticate` header for cross-origin write replay when auth fails.
- [ ] Optional nginx CSP header with strict `connect-src` for tighter security.

- [ ] gRPC template: apply the same retry safety (safe methods or `Idempotency-Key` only) to its `ForgeRetryDelegatingHandler`.
- [ ] Redaction when Serilog is disabled: the redaction enricher only runs on the Serilog pipeline.

### Launchpad Infrastructure Options Not Yet Implemented
- [ ] Background jobs (EventBridge Scheduler, SQS + Lambda): shown as Coming Soon; no template generates them yet.
- [ ] Optional typed HTTP clients: both clients are always generated; the `InternalHttpClient`/`ExternalHttpClient` manifest flags are unused (toggles removed from the wizard).
- [ ] Manifest `Auth` flags (`ApiKeyEnabled`, `JwtEnabled`, `MtlsEnabled`) are unused: sign-in comes from the Cognito settings. Remove them from the manifest or wire them (toggles removed from the wizard).
- [ ] Separate retry, circuit breaker and timeout: templates generate all three when any flag is on; the wizard offers one switch.
- [ ] CloudWatch independent of Serilog: the manifest flag is unused; the CloudWatch sink follows Serilog.

### Documents Module (Genesis)
- [ ] `Pervaxis.Genesis.Documents`: a cloud-agnostic, optional module for Excel read/write (`.xlsx` with formulas and styles; candidate ClosedXML, MIT), PDF generation (candidates QuestPDF, whose community licence has a revenue limit, or PDFsharp/MigraDoc, MIT) and document/email templates (Scriban). Files are stored through the FileStorage module; Reporting can use it for exports.
- [ ] Move the print-local `WorkbookReader` into the module.
- [ ] Launchpad: replace the "PDF Generation" and "Template Engine" (Coming Soon) utilities with a "Documents" entry in the Genesis modules step, then remove the empty Utilities panel.

### Use Core Packages Instead of Print-Local Copies
- [ ] Prints carry their own hashing, resilience, logging and exception-handling code and reference only `Pervaxis.Core.MultiTenancy` and `Pervaxis.Core.Data.EntityFrameworkCore`. Compare each Core package (`Security`, `Exceptions`, `Resilience`, `Observability`, `Abstractions`) with the print code and switch prints to Core where it covers the same need, so fixes reach every service through a package update. Core stays always-on (not a wizard option).

### Genesis Follow-ups (from OData/Sanitization fixes, PR #212)
- [ ] Rebuild and republish Genesis against Core 1.8.0, then remove the Core pins from `Directory.Packages.props.sbn` (NU1603 workaround).
- [ ] `QueryValidator` rejects negative `$top`/`$skip`, then remove `ODataPagingGuardFilter` from prints.
- [ ] Sanitization middleware fails closed on over-long input, then reconsider `JsonBodyLimitMiddleware`.
- [ ] Sanitization `PlainText` mode must not alter passwords or free text, so middleware can be enabled by default.
- [ ] Update fallback Genesis versions (`PrintGenerator` 3.2.0, `NuGetVersionResolver` 3.4.1) to a version that includes Sanitization (3.4.4+).
- [ ] Multi-tenancy audit: per-module tenant source, provider lifetimes, partitioning (Search holds `ITenantContext?` in a singleton); OData `EnableTenantIsolation` does not filter rows.

### Search
- [ ] OpenSearch ingestion pattern: outbox-driven indexer, full reindex job, alias swap for zero-downtime rebuilds.

---

## Angular Template Deferred Items

### Angular Monolith (`Templates/angular-monolith/`)
- [ ] Real IdP integration example (Cognito/Auth0/Azure AD)
- [ ] Wire ErrorReporter to a real service (Sentry/Datadog)
- [ ] Remote log shipping in LoggerService
- [ ] CD pipeline (Docker push, env promotion)
- [ ] Core service unit tests (LoadingService, LoggerService, AuthService)
- [ ] E2E test setup (Playwright or Cypress)
- [ ] Route preloading strategy
- [ ] CSP header in nginx (supplement meta tag)
- [ ] Health check endpoint stub
- [ ] CI coverage threshold gate

### MFE Shell (`Templates/angular-shell/`)
- [ ] Add `ChangeDetectionStrategy.OnPush` to app.component and home.component
- [ ] Improve app.config.spec.ts with real provider assertions
- [ ] Clean up auth.interceptor.ts — wire to CanvasAuthModule
- [ ] Add Canvas auth redirect on 401 in error.interceptor.ts
- [ ] Document deploy.yml placeholder in README.md

### MFE App (`Templates/angular-microfrontend/`)
- [ ] CommonModule → individual directives in component
- [ ] DomainItem index signature → proper typed placeholder
- [ ] Add `start` script to package.json
- [ ] Document .npmrc token setup for local dev in README
- [ ] Expand SPEC.md with API routes, permissions, i18n namespaces
- [ ] Configure @nx/enforce-module-boundaries
- [ ] Prettier: add `"endOfLine": "lf"`
- [ ] ESLint: add cyclomatic complexity rules
- [ ] a11y ESLint plugin

---

## Platform Improvements
- [ ] Canvas module version matrix documentation
- [ ] Forge Engine: support binary asset embedding (favicon.ico without .sbn)
- [ ] Property-based tests (FsCheck) for all template correctness properties
- [ ] Integration tests for full print generation pipeline
