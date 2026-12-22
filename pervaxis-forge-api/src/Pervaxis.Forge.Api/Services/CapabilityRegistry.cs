/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */

using Pervaxis.Forge.Engine.Capabilities;
using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Modules;

namespace Pervaxis.Forge.Api.Services;

internal static class CapabilityRegistry
{
    internal static object Get() => new
    {
        meta = new
        {
            schema_version = "1.0",
            forge_repo = "clarivex-tech/pervaxis-forge",
            forge_commit = "4bfa0c4",
            reviewed_on = "2026-12-17",
            verification_level = "code-read",
            stale_sources = new[] { "FORGE_CAPABILITY_SUMMARY.md", "FORGE_OVERVIEW.md", "FORGE_TECHNICAL_SPECIFICATION.md", "root README" },
            best_existing_doc = "docs/FORGE_CAPABILITY_CATALOG.md"
        },
        service_types = new object[]
        {
            new { id = "rest-api", forge_type = nameof(ServiceType.RestApi), status = "live", template = "Templates/rest-api", agent = "BFF", summary = ".NET REST API with platform and domain code", forced_shape = new[] { "multi-tenant", "postgresql", "cognito-jwt" }, name_rule = "ends with -service", includes_by_default = new[] { "tenancy", "cognito-auth", "tenant-admin-api", "me-endpoint", "ef-core-migrations", "audit-log", "serilog", "opentelemetry", "resilience", "health", "swagger", "chat-foundation", "docker", "localstack-compose", "tests", "claude-guides" }, reference_domain = "Workspace Tasks when enabled", build_new = new[] { "business entities and rules", "module consumer code", "CI/CD adaptation", "IaC", "outbox publish" } },
            new { id = "angular-monolith", forge_type = nameof(ServiceType.Monolithic), status = "live", template = "Templates/angular-monolith", agent = "UI", summary = "Angular 21, PrimeNG and Angular CLI; the web-only target includes the admin layout and chat UI", requires = new[] { "angular_auth" }, ui_targets = new[] { "web", "web+mobile" }, includes_by_default = new[] { "cognito-pkce-login", "guards", "interceptors", "dockerfile-nginx", "ci" }, reference_domain = "workspace mock data", build_new = new[] { "business domains", "dashboard content", "i18n", "e2e tests", "CD pipeline", "native sign-in" } },
            new { id = "graphql", forge_type = nameof(ServiceType.GraphQL), status = "skeleton", template = "Templates/graphql", agent = "BFF", summary = "Hello query and placeholder mutation", auth = "api-key", tenancy = "none", risk = "PostgreSQL DbContext generation is unverified", build_new = new[] { "schema", "resolvers", "entities", "auth", "tenancy", "tests" } },
            new { id = "grpc", forge_type = nameof(ServiceType.Grpc), status = "skeleton", template = "Templates/grpc", agent = "BFF", summary = "Hello RPC and platform plumbing", auth = "api-key", tenancy = "none", build_new = new[] { "protos", "services", "validation", "auth", "tenancy" } },
            new { id = "angular-shell", forge_type = nameof(ServiceType.AngularShell), status = "skeleton", template = "Templates/angular-shell", agent = "UI", summary = "Home route and bearer interceptor", missing = new[] { "login UI", "tenant context", "i18n", "dockerfile", "real deploy", "module federation" } },
            new { id = "angular-mfe", forge_type = nameof(ServiceType.AngularMfe), status = "skeleton", template = "Templates/angular-microfrontend", agent = "UI", summary = "Nx library with reference CRUD", note = "Not a federated remote.", risk = "Routes import canvas-auth even when the Auth module is not selected." },
            new { id = "ionic-mobile", forge_type = nameof(ServiceType.Ionic), status = "skeleton", template = "Templates/ionic-mobile", agent = "UI", summary = "Ionic app with chat page", missing = new[] { "login route and flow", "Cognito", "tenancy", "docker", "ci" }, note = "API accepts Ionic." },
            new { id = "identity-token-enrichment", forge_type = nameof(ServiceType.IdentityTokenEnrichment), status = "live", template = "Templates/identity-token-enrichment", agent = "DevOps", summary = "Cognito pre-token generation package", limits = new[] { "AWS only", "trigger attached manually" } },
            new { id = "worker", forge_type = nameof(ServiceType.Worker), status = "unsupported", note = "Generator rejects this service type." },
            new { id = "scheduled-job", forge_type = nameof(ServiceType.ScheduledJob), status = "unsupported", note = "Generator rejects this service type." },
            new { id = "library", forge_type = nameof(ServiceType.Library), status = "unsupported", note = "Generator rejects this service type." },
            new { id = "terraform", status = "unsupported", note = "Template placeholders are not wired to a service type." },
            new { id = "aws-cdk", status = "unsupported", note = "Template placeholders are not wired to a service type." }
        },
        hard_rules = new[]
        {
            "REST API requires multi-tenancy; tenant identity comes from the access-token tenant_id claim.",
            "REST API requires PostgreSQL and Cognito JWT; API keys are not allowed.",
            "REST API requires a non-empty InitialTenantId GUID.",
            "Names are kebab-case; REST, GraphQL and gRPC end in -service; shells end in -shell; MFEs end in neither.",
            "Angular monolith requires Cognito AngularAuth, an HTTPS origin, openid scope and /auth/callback redirect.",
            "Cognito and Angular Cognito require AWS; vertical enrollment accepts AWS only.",
            "Vertical enrollment accepts GitHub only.",
            "Generated print repositories are private and created in the configured Forge organization.",
            "REST multi-tenancy requires PostgreSQL; other database engine configurations are not generally rejected by the validator.",
            "Entitlements requires a tenant-ready REST print and Genesis 3.6.0 or later; Frappe requires Genesis 3.8.0 or later, HTTPS and a Secrets Manager ARN."
        },
        rest_api_capabilities = new object[]
        {
            new { id = "multi-tenancy", status = "live", note = "Shared PostgreSQL schema and tenant claim guard." },
            new { id = "tenant-admin-api", status = "live", authorization = RestPrintCapabilities.PlatformAdminPolicy, note = "Tenant management, tenant users, platform roles and company links. All controllers require the PlatformAdmin policy; API keys and ordinary signed-in users cannot call them." },
            new { id = "cognito-auth", status = "live", note = "Cognito access tokens and allowed clients." },
            new { id = "cognito-user-provisioning", status = "conditional", note = "Requires provisioning to be enabled." },
            new { id = "authorization-policies", status = "live", default_groups = RestPrintCapabilities.DefaultGroups.Select(mapping => new { policy = mapping.Policy, group = mapping.Group }).ToArray() },
            new { id = "efcore-postgres", status = "live" },
            new { id = "reference-crud", status = "conditional", ownership = RestPrintCapabilities.WorkspaceTaskOwnership, note = "Workspace Tasks on a tenant-ready REST print; queries filter by tenant and owner. Tenant-wide shared records require a different entity and query." },
            new { id = "chat-assistant", status = "conditional", note = "Chat is disabled by default." },
            new { id = "chat-knowledge-retrieval", status = "stub", note = "NothingFoundKnowledgeRetriever." },
            new { id = "chat-write-tools", status = "unsupported", note = "Generated tools are read-only." },
            new { id = "entitlements", status = "conditional" },
            new { id = "frappe-connector", status = "conditional" },
            new { id = "odata", status = "conditional" },
            new { id = "sanitization", status = "conditional" },
            new { id = "rate-limiting", status = "conditional", note = "Disabled by default." },
            new { id = "output-caching", status = "conditional", note = "Disabled by default." },
            new { id = "observability", status = "conditional", note = "When enabled, tracing and metrics use OTLP; an endpoint is required outside Development." },
            new { id = "resilience", status = "live" },
            new { id = "error-handling", status = "live" },
            new { id = "outbox", status = "stub", note = "Outbox files depend on an unmapped template variable; the relay also has a TODO for publishing." },
            new { id = "server-side-idempotency", status = "unsupported", note = "Retry handling does not implement server-side deduplication." },
            new { id = "feature-flags-code", status = "unsupported", note = "Module reference only." },
            new { id = "audit-business-trail", status = "unsupported", note = "Request-level audit is available." },
            new { id = "background-jobs", status = "unsupported" },
            new { id = "prometheus-metrics", status = "unsupported" },
            new { id = "mtls", status = "unsupported" },
            new { id = "api-versioning", status = "stub", note = "Routes hard-code api/v1." },
            new { id = "generated-ci", status = "stub", note = "Generated workflows require adaptation." },
            new { id = "iac-for-service", status = "unsupported" }
        },
        genesis_modules = GenesisModules.GetAll().Select(module => new
        {
            id = module.Id,
            backing = GenesisBacking(module.Id),
            wired = module.Id is "odata" or "sanitization" or "entitlements" or "frappe"
        }).ToArray(),
        genesis_note = "Package and configuration are generated; consumer code is generally not generated.",
        canvas_modules = new[]
        {
            "workspace", "shell", "layout", "navigation", "auth", "settings", "profile",
            "dashboard", "notifications", "search", "reports", "analytics", "admin", "support"
        },
        infrastructure = new
        {
            press_infra = new { status = "partially-built", location = "pervaxis-forge-infra", one_account_per = "domain+environment", built = new[] { "HostingStack", "IdentityStack", "ChatStack", "FoundationStack", "DatabaseStack", "IntegrationsStack" }, opt_in = new[] { "FoundationStack (monthly budget alerts)", "DatabaseStack (dev PostgreSQL)", "IntegrationsStack (Frappe secret)" }, wizard_selectable = new[] { "DatabaseStack (dev only)" }, cdk_flag_only = new[] { "FoundationStack (-c foundation=true)", "IntegrationsStack (-c integrations=true)" }, observability = "basic: BFF alarms (failed invocations, 5xx) and saved Logs Insights queries in HostingStack", not_built = new[] { "bedrock knowledge base", "ecs networking", "offboarding" }, not_planned = new[] { "network/VPC" }, runs_via = "GitHub Actions workflow started by the Forge API" },
            deploy_now = new { status = "stub", note = "AwsDeploymentService is a TODO." },
            forge_platform = new { location = "pervaxis-forge-platform", note = "Forge platform stacks." },
            github = new { status = "live", note = "Creates private print repositories in the configured organization." },
            not_available = new[] { "azure", "gcp", "gitlab", "azure-devops", "terraform-generation", "cdk-generation" }
        },
        forge_api = new
        {
            note = "Programmatic entry points are available.",
            endpoints = new[]
            {
                new { path = "POST /api/v1/generate/validate", use = "Validate a manifest and preview names." },
                new { path = "POST /api/v1/generate", use = "Generate one service." },
                new { path = "POST /api/v1/generate/zip", use = "Generate and download a ZIP." },
                new { path = "POST /api/v1/generate/batch", use = "Generate multiple services." },
                new { path = "GET /api/v1/capabilities, /modules, /canvas-modules", use = "Existing capability lists." },
                new { path = "/api/v1/verticals/*", use = "Vertical enrollment and operations." },
                new { path = "GET /api/v1/capability-registry", use = "This versioned registry." }
            },
            auth_note = "API-key or bearer; all endpoints require authentication.",
            contract_file = "pervaxis-forge-api/contract/openapi.json",
            manifest_fields_ignored = new[] { "most Database fields", "Auth.mtls", "Observability.prometheus", "Utilities.*", "BackgroundJobs.provider" }
        },
        known_issues = new[]
        {
            "Engine test suite has known failures; see docs/BACKLOG.md.",
            "GraphQL PostgreSQL generation may reference a missing DbContext (unverified).",
            "MFE routes import canvas-auth even when Auth is not selected.",
            "Ionic pins angular-eslint 19 with Angular 21; peer conflict is unverified.",
            "Docker HEALTHCHECK curl availability is unverified.",
            "Launchpad authentication is a stub.",
            "Chat environment selection at print time is unverified.",
            "Workspace Tasks uses a stable Pervaxis.Forge.Reference namespace; generated-code portability is unverified."
        },
        unverified_areas = new[] { "Canvas package contents", "generated guide bodies", "unrouted Launchpad features", "generated-code compilation", "Frappe flows beyond wiring" },
        roadmap = new object[]
        {
            new { item = "Launchpad AI: requirements, fit-gap, proposal and estimate", status = "planned", source = "docs/LAUNCHPAD_AI_REQUIREMENTS.md", note = "Overlaps the Apex Architecture Agent; capability catalog is a prerequisite." },
            new { item = "Press Infra remaining stacks: network, data, observability and offboarding", status = "planned" },
            new { item = "Chat knowledge base retriever", status = "planned" },
            new { item = "Forge-managed infrastructure V2: apply, destroy and drift", status = "planned" },
            new { item = "Multi-tenancy live Cognito verification, analyzers and migration runbook", status = "open" },
            new { item = "Angular monolith property tests, e2e and CD pipeline", status = "open" },
            new { item = "Documents, rate-limit defaults, audit, encryption, background jobs and GraphQL/gRPC reference modules", status = "open", source = "docs/BACKLOG.md" },
            new { item = "Azure/GCP, GitLab, Azure DevOps", status = "architecture-only" }
        }
    };

    private static string GenesisBacking(string id) => id switch
    {
        "caching" => "ElastiCache",
        "messaging" => "SQS/SNS",
        "filestorage" => "S3",
        "search" => "OpenSearch",
        "notifications" => "SNS",
        "workflow" => "Step Functions",
        "aiassistance" => "Bedrock",
        "reporting" => "Athena/QuickSight",
        "idempotency" => "DynamoDB",
        "transactionallogging" => "CloudWatch",
        "featureflags" => "AppConfig",
        "odata" or "sanitization" => "none",
        "entitlements" => "EF Core/Postgres",
        "frappe" => "Frappe cloud API",
        _ => throw new InvalidOperationException($"Genesis module '{id}' needs capability registry metadata.")
    };
}
