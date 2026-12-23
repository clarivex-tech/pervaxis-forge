# Generated Print BFF: Comprehensive Architecture Assessment

**Status:** Assessment Complete  
**Date:** 2026-12-22  
**Scope:** Readiness of agents to generate production-ready print CRUD endpoints  
**Audience:** Technical leads, agents, platform architects  

---

## 1. Quick Answer

**Can agents generate a production-ready print BFF CRUD endpoint?**  
Partially. Agents can generate 65% of a production print CRUD endpoint today.

**Current Readiness:** 65/100

**What's blocking the remaining 35%:**
- Frappe integration abstraction missing (15%)
- Multi-tenant isolation conventions underdocumented (10%)
- Press Infra database setup documentation for agents (10%)

**Path to 95%:**  
Implement Frappe integration templates + document multi-tenancy conventions + create copy-paste CRUD scaffolds.  
**Timeline:** 3-4 weeks (32 development hours across 3 phases)

**Enterprise Grade:** Conditional YES  
- ✅ Multi-tenant isolation enforced (EF Core query filters)
- ✅ Authentication gated (JWT + Cognito claims)
- ✅ Database schema versioning (migrations)
- ✅ Structured logging and observability hooks
- ⚠️ **Frappe integration**: Partial (HTTP client design exists, but no template abstraction for agents)
- ⚠️ **Business logic testing**: Agents understand patterns but need guidance on tenant-aware tests

---

## 2. Generated Print BFF vs Forge Admin API

The critical distinction: **Forge Admin API is internal, generated print BFFs are customer-facing domain services.**

| Aspect | Forge Admin API | Generated Print BFF |
|---|---|---|
| **Purpose** | Internal admin tool for Forge | Customer-facing domain service (e.g., Clarivolt customer management) |
| **Deployment** | Lambda in Forge account (single) | Lambda in domain account via Press Infra (per domain/environment) |
| **Data** | Forge metadata (verticals, deployments, enrollments) | Domain-specific business data (WorkspaceTask, Chat, Orders, etc.) |
| **Multi-tenancy** | None; admin-only access | Yes; Cognito + Forge tenant mapping (ITenantContext) |
| **Infrastructure** | Forge-owned database (shared) | Domain-owned database (RDS in Press Infra, per domain) |
| **Frappe Integration** | Not applicable | YES; domain data lives in Frappe DocTypes or local PostgreSQL |
| **Request pattern** | Admin enrollment workflows | CRUD on domain entities (read, create, update, delete) |
| **Authorization** | Role-based (admin group) | Tenant-aware (tenant ID from JWT claim + entity tenant isolation) |
| **DNS** | Fixed Forge API endpoint | Per-domain: Lambda Function URL from Press Infra |
| **Secrets** | API keys managed by Forge | Per-domain: RDS credential, Frappe API key in Secrets Manager |
| **Scaling** | Reserved concurrency, batch operations | On-demand Lambda, RDS per environment |

**Key insight:** Agents must understand print BFFs operate in a **multi-tenant, distributed execution model** where each domain is isolated. This is fundamentally different from Forge's internal admin API architecture.

---

## 3. Generated Print Architecture (From Templates)

Forge generates complete REST API prints from the `Templates/rest-api/` template (150+ Scriban files).

### 3.1 Generated Project Structure

```
<domain>-<service>/
├── src/__PROJECT__/
│   ├── Platform/
│   │   ├── Auth/                      # Cognito JWT validation, claim extraction
│   │   ├── Tenancy/                   # ITenantContext, tenant isolation enforcer
│   │   ├── Infrastructure/            # Logging, health checks, middleware
│   │   ├── Data/                      # DbContext, migrations, outbox
│   │   ├── Contracts/                 # Request/response DTOs
│   │   ├── Hosting/                   # ForgeHost (startup, middleware wiring)
│   │   └── Services/                  # Domain module discovery, session management
│   │
│   ├── Domains/
│   │   ├── Chat/                      # Domain module 1 (if Genesis modules selected)
│   │   │   ├── Contracts/             # DTOs specific to Chat domain
│   │   │   ├── Controllers/           # ChatController (REST endpoints)
│   │   │   ├── Services/              # IChatService (business logic)
│   │   │   ├── Data/                  # Repository layer, Entities
│   │   │   ├── Models/                # Configuration, state machines
│   │   │   └── ChatModule.cs          # IDomainModule implementation
│   │   │
│   │   ├── Workspace/                 # Domain module 2 (Tasks CRUD example)
│   │   │   ├── Contracts/
│   │   │   ├── Controllers/           # WorkspaceTasksController
│   │   │   ├── Requests/              # CreateWorkspaceTaskRequest, UpdateWorkspaceTaskRequest
│   │   │   ├── Responses/             # WorkspaceTaskResponse, WorkspaceTaskPageResponse
│   │   │   ├── Services/              # IWorkspaceTaskService, WorkspaceTaskService
│   │   │   ├── Data/                  # IWorkspaceTaskRepository (EF Core)
│   │   │   ├── Models/                # WorkspaceTask entity, Configuration
│   │   │   ├── Validators/            # Request validators (FluentValidation)
│   │   │   └── WorkspaceModule.cs     # IDomainModule implementation
│   │   │
│   │   └── README.md                  # Agent instruction for adding domains
│   │
│   └── Data/
│       ├── Database/
│       │   ├── Migrations/            # EF Core migrations (auto-generated per entity)
│       │   └── __PROJECT__DbContext.cs # Main DbContext with all DbSet<T>
│       └── Outbox/                    # Async consistency for integrations
│
├── Tests/
│   ├── Pervaxis.<Project>.Api.Tests/
│   │   ├── Platform/                  # Auth, tenancy, middleware tests
│   │   └── Domains/
│   │       ├── Chat/                  # ChatController, ChatService tests
│   │       └── Workspace/             # WorkspaceTask CRUD integration tests
│   │
│   └── Pervaxis.<Project>.Engine.Tests/
│       ├── Validators/                # Request DTO validation tests
│       └── Repositories/              # EF Core query and isolation tests
│
├── .github/workflows/
│   ├── build-test.yml                # Test on every PR
│   └── deploy.yml                    # Build → Push to Lambda
│
└── manifest.json                      # Print metadata (template fills this)
```

### 3.2 Multi-Tenancy: Built Into Every Layer

**Platform/Tenancy/ITenantContext.cs:**
```csharp
public interface ITenantContext
{
    Guid TenantId { get; }                    // From JWT claim "tenant_id"
    IReadOnlyList<string> Roles { get; }      // From JWT scopes
    bool IsAuthorized(string permission);     // Claim validation
}
```

**How it flows:**
1. **JWT arrives** → `CognitoTokenValidator` extracts `tenant_id` claim (set by Press Infra's pre-token Lambda)
2. **TenantContext injected** into every service/controller (DI)
3. **EF Core query filters** applied automatically (e.g., `.Where(x => x.TenantId == tenantContext.TenantId)`)
4. **API responses** only include data belonging to the requesting tenant
5. **Isolation validated** in tests (see Section 7)

### 3.3 Entry Points: REST Controllers

**WorkspaceTasksController.cs (example CRUD):**
```
POST   /api/v1/{domain}/workspace-tasks              # Create
GET    /api/v1/{domain}/workspace-tasks/{id}         # Read
PATCH  /api/v1/{domain}/workspace-tasks/{id}         # Update
DELETE /api/v1/{domain}/workspace-tasks/{id}         # Delete
GET    /api/v1/{domain}/workspace-tasks?page=1&size=20  # List
```

Each endpoint:
- Validates JWT + tenant claim
- Validates request DTOs (FluentValidation)
- Calls service layer (IWorkspaceTaskService)
- Returns typed response (WorkspaceTaskResponse)
- Handles errors (tenant claim guard, validation errors, 404 for cross-tenant access attempts)

---

## 4. REST API Template Scope

What does `Templates/rest-api/` generate right now?

### ✅ Complete
- **150+ Scriban template files** (.cstemplate.sbn, .sbn)
- **Platform layer:** auth (Cognito validation), tenancy (ITenantContext), infrastructure (logging, health), middleware
- **Domain example modules:** Chat (with Bedrock integration), WorkspaceTask (full CRUD)
- **Database layer:** EF Core DbContext, migrations (auto-generated per entity), repositories
- **Testing:** Unit tests (validators, services), integration tests (controllers + EF Core), multi-tenant isolation tests
- **CI/CD:** GitHub Actions build/test/deploy workflows
- **Documentation:** README templates, skill guides, API design patterns
- **Health checks:** Database connectivity, Cognito availability
- **Outbox pattern:** For async consistency (integrations, event sourcing prep)

### ⚠️ Partial
- **Request/Response DTOs:** Template includes examples (Chat, WorkspaceTask) but doesn't auto-generate new ones
- **Validators:** Template includes patterns; agents must add per-request DTO

### ❌ Missing
- **Frappe integration:** No HTTP client template for DocType CRUD
- **Frappe credential management:** No SSM Parameter Store access for Frappe base URL + API key
- **Tenant-to-Frappe-site mapping:** Which Frappe site for which tenant?
- **DocType entity mapping:** Entity ↔ DocType name conventions
- **Error translation:** Frappe 400/403/500 → BFF 4xx/5xx responses

---

## 5. Press Infra Deployment Model

Generated prints are deployed via Press Infra, which creates the infrastructure they run on.

### 5.1 What Press Infra Creates Per Domain/Environment

| Resource | Purpose | Used by Print BFF |
|---|---|---|
| **Lambda Function** (`<domain>-<env>-bff`) | .NET 10 runtime for the print code | Function URL for API traffic |
| **Function URL** | HTTPS endpoint, authenticated via IAM/Cognito | Print publishes this as `/api/v1/<domain>/...` |
| **RDS Database** (`<domain>-<env>-db`) | PostgreSQL instance | Connection via Secrets Manager ARN + EF Core |
| **Secrets Manager entries** | - Database credentials - Frappe API key | Print reads at startup via Parameter Store ARN |
| **Cognito User Pool** | JWT token issuance, user management | UI uses for login; print validates JWTs |
| **Cognito App Client** | UI login configuration (PKCE) | UI redirects to Cognito hosted login |
| **Parameter Store paths** | SSM parameters published at deployment time | Print reads at startup (`/pervaxis/<domain>/<env>/...`) |
| **S3 UI hosting** | CloudFront CDN for Angular UI | Not used by BFF, but deployed alongside |
| **GitHub OIDC roles** | For the print's pipeline to assume (deploy to Lambda) | Print pipeline assumes this role to push code |

**Key insight:** Press Infra is **infrastructure-only**. It does NOT deploy the print code itself. The generated print's pipeline (`deploy.yml`) assumes the GitHub OIDC role and pushes the .NET code to Lambda.

### 5.2 SSM Parameter Contract (What Print Reads)

Print starts and reads these SSM parameters (from `lib/config/inputs.ts` in Press Infra):

| Parameter | Example | Print Uses |
|---|---|---|
| `/pervaxis/<domain>/<env>/contract-version` | `1` | Validation (must match template version) |
| `/pervaxis/<domain>/<env>/region` | `us-east-1` | AWS SDK initialization |
| `/pervaxis/<domain>/<env>/cognito/user-pool-id` | `us-east-1_bPk0uPfhP` | JWT validation (token issuer URL) |
| `/pervaxis/<domain>/<env>/cognito/domain` | `https://<prefix>.auth.us-east-1.amazoncognito.com` | UI callback URL |
| `/pervaxis/<domain>/<env>/db/endpoint` | `loanlytic-dev.xxxx.rds.amazonaws.com` | EF Core connection string |
| `/pervaxis/<domain>/<env>/db/port` | `5432` | Connection string |
| `/pervaxis/<domain>/<env>/db/name` | `loanlytic` | Connection string |
| `/pervaxis/<domain>/<env>/db/secret-arn` | `arn:aws:secretsmanager:...` | Read password at startup |
| `/pervaxis/<domain>/<env>/chat/usage-table` | `loanlytic-dev-usage` | DynamoDB table name (if Chat module selected) |
| `/pervaxis/<domain>/<env>/chat/model-id` | `us.amazon.nova-micro-v1:0` | Bedrock model selection |
| `/pervaxis/<domain>/<env>/integrations/frappe/secret-arn` | `arn:aws:secretsmanager:...` | Read Frappe API key + base URL |
| `/pervaxis/<domain>/<env>/integrations/frappe/base-url` | `https://loanlytic.v.frappe.cloud` | HTTP client target |

**Responsibility boundary:**
- **Press Infra:** Creates parameters, publishes ARNs, manages credentials in Secrets Manager
- **Generated print:** Reads parameters at startup, uses ARNs to fetch secrets from Secrets Manager

---

## 6. Data Storage: PostgreSQL vs Frappe

### 6.1 Two Storage Models in Generated Prints

**Model 1: PostgreSQL (Local)**
- Domain-specific entities live in RDS PostgreSQL
- Examples: WorkspaceTask, ChatMessage (local copies for performance)
- Data access: EF Core DbContext, migrations
- Multi-tenancy: EF Core query filters (`.Where(x => x.TenantId == tenantId)`)

**Model 2: Frappe DocTypes (Shared/Remote)**
- Master data lives in Frappe (Customer, Order, Item, etc.)
- Access: HTTP REST API (`GET /api/resource/{doctype}/{name}`)
- Authentication: API key from Secrets Manager
- Multi-tenancy: Tenant-aware filtering (which Frappe site? which organization?)

### 6.2 Integration Gap: Supporting Both Models

**Current state:** Template includes PostgreSQL examples (WorkspaceTask, Chat); Frappe integration is NOT in template.

**What agents would need to generate Frappe-backed CRUD:**
1. HTTP client for Frappe calls
2. Tenant → Frappe site URL mapping
3. Frappe credential retrieval (API key from Secrets Manager)
4. Request/response mapping (Frappe JSON format → .NET DTOs)
5. Error handling (Frappe 403 "not permitted" → BFF 403)
6. Rate limiting (Frappe API quotas)

**Example flow (not currently templated):**
```
POST /api/v1/clarivolt/customers  (BFF endpoint)
  → IFrappeDocTypeRepository<Customer>
    → Frappe base URL from SSM
    → Tenant → Frappe site (SSO token? org?)
    → GET /api/resource/Customer?filters=...
    → Cache in local PostgreSQL (consistency table)
    → Return CustomerResponse
```

**Question for agents:** Should print CRUD support BOTH PostgreSQL tables AND Frappe DocTypes in the same endpoint? (Answer: YES, but requires abstraction.)

---

## 7. CRUD Operations in Generated Prints

### 7.1 Complete Example: WorkspaceTask (PostgreSQL-backed)

**Request DTO (auto-validated):**
```csharp
public record CreateWorkspaceTaskRequest
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public DateTime DueDate { get; init; }
}
// Template includes: validators, mapping to entity
```

**Service Interface:**
```csharp
public interface IWorkspaceTaskService
{
    Task<WorkspaceTaskResponse> CreateAsync(Guid tenantId, CreateWorkspaceTaskRequest request);
    Task<WorkspaceTaskResponse> GetAsync(Guid tenantId, Guid taskId);
    Task<WorkspaceTaskResponse> UpdateAsync(Guid tenantId, Guid taskId, UpdateWorkspaceTaskRequest request);
    Task DeleteAsync(Guid tenantId, Guid taskId);
    Task<PagedResult<WorkspaceTaskResponse>> ListAsync(Guid tenantId, int page, int pageSize);
}
```

**Controller:**
```csharp
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class WorkspaceTasksController : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateWorkspaceTaskRequest request,
        [FromServices] IWorkspaceTaskService service,
        [FromServices] ITenantContext tenant)
    {
        var response = await service.CreateAsync(tenant.TenantId, request);
        return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
    }
    // ... Get, Update, Delete, List
}
```

**Repository (EF Core + multi-tenant isolation):**
```csharp
public interface IWorkspaceTaskRepository
{
    IQueryable<WorkspaceTask> GetByTenant(Guid tenantId);
    Task<WorkspaceTask?> GetByIdAsync(Guid tenantId, Guid taskId);
    Task AddAsync(WorkspaceTask task);
    Task UpdateAsync(WorkspaceTask task);
    Task DeleteAsync(WorkspaceTask task);
}

public class WorkspaceTaskRepository : IWorkspaceTaskRepository
{
    public IQueryable<WorkspaceTask> GetByTenant(Guid tenantId) =>
        _context.WorkspaceTasks
            .Where(x => x.TenantId == tenantId)  // ← Multi-tenant isolation
            .AsNoTracking();
}
```

### 7.2 Testing: Multi-Tenant Isolation Verified

```csharp
[Fact]
public async Task Create_InsertsTenantId()
{
    // Arrange: two tenants
    var tenant1 = Guid.NewGuid();
    var tenant2 = Guid.NewGuid();
    var request = new CreateWorkspaceTaskRequest { Title = "Task 1", ... };

    // Act: create task as tenant1
    var response = await service.CreateAsync(tenant1, request);

    // Assert: tenant2 cannot see it
    var tenant2View = await repository.GetByIdAsync(tenant2, response.Id);
    Assert.Null(tenant2View);  // ← Isolation verified

    // But tenant1 can
    var tenant1View = await repository.GetByIdAsync(tenant1, response.Id);
    Assert.NotNull(tenant1View);
}
```

### 7.3 Other Examples from Template

- **ChatController:** Bedrock integration, usage tracking, guardrails
- **EntitlementsController:** Platform-level tenant permissions (read-only for agents)
- **TenantUsersController:** User CRUD per tenant (platform operation, not domain-specific)

---

## 8. Agent Readiness for Print CRUD Generation

### 8.1 What Agents CAN Generate Today ✅

| Task | Confidence | Evidence |
|---|---|---|
| Copy WorkspaceTask pattern to new entity (e.g., Project) | ⭐⭐⭐⭐⭐ | Template is explicit, naming rules clear |
| Generate controller methods (GET, POST, PATCH, DELETE) | ⭐⭐⭐⭐⭐ | Pattern repeats across all domain modules |
| Generate EF Core entity + DbSet | ⭐⭐⭐⭐ | Template shows configuration, migrations work |
| Generate request/response DTOs | ⭐⭐⭐⭐ | Record types, validation attributes consistent |
| Generate service layer (interface + impl) | ⭐⭐⭐⭐ | Dependency injection, async patterns shown |
| Generate repositories with tenant isolation | ⭐⭐⭐ | Pattern exists but isolation subtly assumes conventions |
| Write integration tests (tenant safety) | ⭐⭐⭐ | Test examples exist; multi-tenant assertions unclear |
| Understand Press Infra dependency injection | ⭐⭐ | Architecture exists but not agent-focused docs |

### 8.2 What Agents STRUGGLE With ⚠️

| Task | Blockers | Why |
|---|---|---|
| Frappe DocType CRUD | No template, no HTTP client | Frappe integration abstraction missing |
| Decide: PostgreSQL OR Frappe for entity? | No decision tree | No guidance on when to use which |
| Multi-tenant query filters (edge cases) | Conventions implicit | Agents miss subtle query bugs (soft deletes, sorting across tenants) |
| Handle Frappe errors (not permitted, validation) | No error mapping | Frappe errors must be translated to BFF responses |
| Generate Frappe secret management | No pattern | How does print get Frappe base URL + API key? |
| Map tenant ID to Frappe site | No mapping logic | Same tenant data in one Frappe site or multiple? |
| Authorization beyond tenant isolation | Unclear | Roles, permissions, entitlements not templated |

### 8.3 What Agents CANNOT Generate ❌

| Task | Why | Workaround |
|---|---|---|
| Decide architecture (monolith vs microservice) | Requires domain knowledge | Humans make this choice; agents scaffold within it |
| Design business rules (workflow state, validation) | Domain-specific | Humans provide pseudocode; agents code it |
| Optimize query performance (N+1, eager load) | Requires load testing | Humans review; agents follow patterns |
| Multi-site Frappe routing logic | Multi-tenancy complexity | Requires tenant ↔ Frappe site mapping design |
| Authorization policy (who can create/edit/delete) | Business rules | Humans define; agents code the gates |

---

## 9. Frappe Integration Gap (Critical Blocker)

The largest gap preventing agents from generating complete domain service BFFs is **Frappe integration.**

### 9.1 What's Missing in Template

| Component | Template Has | Agents Can Generate |
|---|---|---|
| PostgreSQL DbContext, migrations | ✅ Yes | ✅ Yes |
| HTTP client (HttpClientFactory) | ⚠️ Infrastructure exists | ⚠️ Maybe, not shown |
| Frappe base URL retrieval | ❌ No | ❌ No |
| Frappe credential (API key + secret) | ❌ No | ❌ No |
| Tenant → Frappe site mapping | ❌ No | ❌ No |
| DocType CRUD (GET, POST, PUT, DELETE) | ❌ No | ❌ No |
| Request/response mapping (Frappe format) | ❌ No | ❌ No |
| Error translation (Frappe 403 → BFF 403) | ❌ No | ❌ No |
| Rate limiting, retry logic | ❌ No | ❌ No |

### 9.2 What Agents Would Need to Generate (Phase 2)

Create **FrappeHttpClient** abstraction:
```csharp
public interface IFrappeDocTypeRepository<T> where T : class
{
    Task<T?> GetByNameAsync(Guid tenantId, string name);
    Task<IEnumerable<T>> GetManyAsync(Guid tenantId, List<string> names);
    Task<T> CreateAsync(Guid tenantId, T entity);
    Task UpdateAsync(Guid tenantId, T entity);
    Task DeleteAsync(Guid tenantId, string name);
}

public class FrappeDocTypeRepository<T> : IFrappeDocTypeRepository<T>
{
    private readonly HttpClient _httpClient;
    private readonly ITenantContext _tenantContext;
    private readonly IFrappeCredentialService _credentials;
    
    public async Task<T?> GetByNameAsync(Guid tenantId, string name)
    {
        var siteUrl = await _credentials.GetSiteUrlAsync(tenantId);
        var response = await _httpClient.GetAsync(
            $"{siteUrl}/api/resource/{typeof(T).Name}/{name}");
        // ... error handling, deserialization
    }
}
```

Then agents could copy-paste this for each DocType:
```csharp
public class CustomerRepository : FrappeDocTypeRepository<Customer>
{
    // Mostly generated, mostly empty; just wires up the base
}
```

---

## 10. Missing Abstractions for Agents

To reach 95% readiness, agents need explicit abstractions and templates for:

### 10.1 Frappe Integration Stack
1. **IFrappeDocTypeRepository<T>** - Per-DocType CRUD abstraction
2. **FrappeHttpClient** - Credential management, retry, error translation
3. **FrappeCredentialService** - Secrets Manager access, tenant-to-site mapping
4. **FrappeErrorTranslator** - Frappe errors → BFF HTTP status codes
5. **FrappeRequestMapper** - Frappe JSON → .NET DTO
6. **FrappeResponseMapper** - .NET DTO → Frappe JSON

### 10.2 Multi-Tenant Conventions Documentation
1. **Tenant claim key** - Always `tenant_id` in JWT
2. **Query filter syntax** - EF Core `.Where(x => x.TenantId == tenantId)` applied before projection
3. **Soft-delete conventions** - `IsDeleted` / `DeletedAt` fields (not yet templated)
4. **Audit trails** - Who, when, what (not yet templated)
5. **Cross-tenant data prevention tests** - Mandatory test suite
6. **Pagination safety** - Skip/take with tenant filter applied first

### 10.3 Press Infra Integration Documentation
1. **SSM Parameter reading** - Startup code that reads Press Infra contract
2. **Secret Arn dereferencing** - Secrets Manager lookup from ARN
3. **Connection string assembly** - From SSM parameters
4. **Frappe base URL resolution** - Per-tenant? per-domain?
5. **Health checks for dependencies** - Cognito, RDS, Frappe

---

## 11. Scoring & Recommendations

### 11.1 Current Print BFF Agent Readiness

| Dimension | Score | Evidence |
|---|---|---|
| **Can generate basic CRUD** | ⭐⭐⭐⭐ (80%) | WorkspaceTask pattern clear; PostgreSQL examples abound |
| **Multi-tenant isolation** | ⭐⭐⭐ (60%) | Query filters work; edge cases not documented |
| **Frappe integration** | ⭐⭐ (20%) | No template, no HTTP client pattern |
| **Testing strategy** | ⭐⭐⭐ (70%) | Integration tests exist; multi-tenant safety not emphasized |
| **Press Infra dependency** | ⭐⭐ (40%) | Infrastructure exists; setup docs are low-level (CDK) |
| **Template production-ready** | ⭐⭐⭐⭐ (85%) | Build, deploy, auth work; Frappe gap known |

**Overall Readiness: 65/100**

### 11.2 Blockers to Readiness

| Blocker | Impact | Phase |
|---|---|---|
| Frappe integration missing | Cannot generate Frappe-backed CRUD (15%) | Phase 1 |
| Multi-tenant conventions underdocumented | Agents generate buggy isolation (10%) | Phase 2 |
| Press Infra setup undocumented for agents | Agents don't understand SSM contract (10%) | Phase 2 |
| Copy-paste CRUD templates not provided | Agents spend 2x time on boilerplate (15%) | Phase 3 |

### 11.3 Path to 95% (3-4 Weeks)

**Phase 1: Frappe Integration (10 hours)**
- [ ] Create `IFrappeDocTypeRepository<T>` base class with CRUD operations
- [ ] Create `FrappeHttpClient` with tenant routing, credential retrieval, error translation
- [ ] Create `FrappeCredentialService` (read from Secrets Manager via ARN)
- [ ] Add Frappe integration test helpers (mocked HTTP client)
- **Result:** Agents can generate Frappe CRUD (copy-paste repository per DocType)
- **Readiness:** 65 → 75/100

**Phase 2: Documentation + Conventions (12 hours)**
- [ ] Multi-tenancy deep-dive (tenant claim, query filters, edge cases)
- [ ] Press Infra contract guide (SSM parameters, secret ARNs, initialization)
- [ ] Security checklist (tenant isolation, claim validation, secrets handling)
- [ ] Copy-paste test helpers (multi-tenant fixtures, isolation assertions)
- **Result:** Agents understand print-specific patterns and conventions
- **Readiness:** 75 → 85/100

**Phase 3: Scaffolding Templates (10 hours)**
- [ ] `PRINT_CRUD_CONTROLLER.md` - Copy-paste controller template
- [ ] `PRINT_CRUD_SERVICE.md` - Copy-paste service template
- [ ] `PRINT_CRUD_REPOSITORY.md` - Copy-paste EF Core repository
- [ ] `PRINT_FRAPPE_REPOSITORY.md` - Copy-paste Frappe repository
- [ ] `PRINT_CRUD_TEST.md` - Copy-paste multi-tenant integration test
- [ ] Naming conventions guide, implicit conventions guide
- **Result:** Agents copy-paste with 95% less interpretation
- **Readiness:** 85 → 95/100

---

## 12. Comparison: What's Different from Forge Admin API

Agents must unlearn Forge admin API patterns and re-learn print BFF patterns:

| Pattern | Forge Admin API | Generated Print BFF |
|---|---|---|
| **Data ownership** | Forge manages enrollment data | Each tenant owns domain data |
| **Scaling** | Single Lambda + shared database | Per-domain Lambda + per-domain database |
| **Multi-tenancy** | None; admin-only | Required; enforced at every layer |
| **Request context** | Admin user context | Tenant context (from JWT) |
| **Authorization** | Role-based (admin group) | Tenant ID + role-based |
| **Testing scope** | Vertical enrollment workflows | CRUD operations, multi-tenant isolation, Frappe integration |
| **Error handling** | Enrollment failures, GitHub issues | Tenant validation, Frappe errors, database errors |
| **Secrets** | Managed by Forge (GitHub tokens, AWS keys) | Per-domain (RDS password, Frappe key) |
| **Infrastructure** | Managed by Forge | Managed by Press Infra (deployed once per domain) |

**Takeaway for agents:** Print BFFs are **distributed, multi-tenant, domain-specific services**. Agents must think about tenant isolation, Frappe integration, and per-domain infrastructure as first-class concerns.

---

## 13. What's Required for Production Print CRUD

### 13.1 Mandatory Checklist ✅

- [ ] Multi-tenant isolation enforced (EF Core query filters on every query)
- [ ] Cross-tenant access validation (attempt to read tenant-B data as tenant-A returns 404 or 403)
- [ ] Request DTO validation (FluentValidation rules)
- [ ] JWT + tenant claim validation (no token = 401, invalid tenant ID = 403)
- [ ] Error responses (no stack traces to client, sensitive errors logged securely)
- [ ] Database migrations (versioned, testable)
- [ ] Integration tests (isolated, cleanup, multi-tenant assertions)
- [ ] Health checks (database, Cognito, Frappe if used)
- [ ] Structured logging (correlation IDs, tenant ID, operation)
- [ ] Pagination (SQL injection safe, tenant-filtered before skip/take)

### 13.2 Enterprise Checklist 🏢

- [ ] Audit trails (who, when, what changes)
- [ ] Soft-delete support (IsDeleted / DeletedAt fields)
- [ ] Rate limiting (per-tenant, per-endpoint)
- [ ] Frappe error handling (validation errors translated)
- [ ] Secrets rotation (no hardcoded values, Secrets Manager access)
- [ ] Load testing (Lambda cold starts, RDS connection pooling)
- [ ] Observability (CloudWatch logs, alarms)
- [ ] Disaster recovery (RDS backups, point-in-time recovery in prod)

---

## 14. Implicit Conventions Agents Might Miss

Agents reading template code but not documentation will likely miss these:

| Convention | Where It Matters | Impact if Missed |
|---|---|---|
| Tenant claim key is always `tenant_id` | JWT → TenantContext | App crashes or accepts wrong tenant |
| Query filters applied BEFORE projection | EF Core | Cross-tenant data leaks in results |
| Soft deletes use `IsDeleted` + query filter | Repository | Deleted records visible to users |
| Outbox pattern for Frappe consistency | Service layer | Frappe updates not reflected locally |
| DTOs map to entities; never expose entities | Controller | Circular references, security leaks |
| Pagination: tenant filter FIRST, then skip/take | Repository | Performance issue or cross-tenant leaks |
| Exceptions inherit from domain-specific base | Service | Errors not caught, 500 instead of 400 |
| Health checks include Frappe (if used) | Startup | Lambda cold starts fail silently |
| Correlation ID in logs (from request header) | Middleware | Troubleshooting impossible |
| Secrets never logged or printed | Everywhere | Security audit failure |

---

## 15. Next Steps

### For Agents (Use This Assessment)
1. Read Section 2 (understand print BFF ≠ Forge admin API)
2. Read Section 3 (project structure, Platform/Domain/Data layers)
3. Read Section 7 (CRUD patterns, isolation tests)
4. Wait for Phase 2 docs (Section 11.3) for Frappe integration

### For Platform Team (Implement Roadmap)
1. **Week 1:** Phase 1 (Frappe abstraction) → agents reach 75/100
2. **Week 2-3:** Phase 2 (documentation) → agents reach 85/100
3. **Week 4:** Phase 3 (copy-paste scaffolds) → agents reach 95/100
4. Measure: Can an agent generate a 2-entity print (1 PostgreSQL, 1 Frappe) with passing tests?

### For Verification (Before Approval)
- [ ] New print compiles and all tests pass
- [ ] Multi-tenant isolation enforced (query filters working, cross-tenant attempt returns 404)
- [ ] Frappe integration functional (mocked in tests, real in integration environment)
- [ ] Security checklist passes (no cross-tenant leaks, secrets secured)
- [ ] Code matches naming conventions (controllers, services, repositories, entities)
- [ ] Press Infra parameters read successfully (SSM, Secrets Manager)

---

## Appendix A: References

**Key Files:**
- `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/rest-api/` — 150+ template files
- `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/rest-api/src/__PROJECT__/Platform/` — Multi-tenancy, auth
- `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/rest-api/src/__PROJECT__/Domains/` — Domain module examples
- `pervaxis-forge-infra/lib/config/inputs.ts` — SSM parameter contract
- `docs/FORGE_PRESS_INFRA_V1_SPEC.md` — Infrastructure provisioning spec

**Specs:**
- Forge Technical Specification (Section 1-2: architecture overview)
- Press Infra V1 Spec (Section 3: SSM parameter contract, R10: Forge integration)
- BFF UI Architecture Contract (Section 5: generation request/response)

---

**End of Assessment**  
Next: See `PRINT_CRUD_SPECIFICATION.md` for detailed CRUD patterns.
