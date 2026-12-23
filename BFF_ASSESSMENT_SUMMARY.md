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

# BFF CRUD Architecture Assessment: Pervaxis Forge

**Status:** Comprehensive Assessment
**Last Updated:** January 2026
**Scope:** Backend for Frontend (BFF) CRUD generation readiness
**Target Audience:** AI agents, senior backend engineers, architects

---

## 1. Executive Summary

### 1.1 Agent Readiness Score

| Category | Score | Status |
|----------|-------|--------|
| Architecture Foundation | 85/100 | Solid patterns, production-ready |
| Security & Authorization | 78/100 | Strong, but implicit conventions |
| Data Validation | 82/100 | Comprehensive, well-structured |
| Testing Strategy | 45/100 | Patterns exist, tests not written yet |
| Documentation | 55/100 | Missing Frappe integration guide |
| Cross-Cutting Capabilities | 80/100 | Most features present, rate limiting not production-tested |
| **Overall Agent Readiness** | **70/100** | **Can generate 70% of CRUD safely** |
| **Path to 95/100** | **10-15 days effort** | Frappe integration, templates, docs |

### 1.2 Quick Answer: Can Agents Generate Production-Ready BFF CRUD?

**YES, with caveats:**

✅ **Agents CAN:**
- Generate type-safe request/response DTOs with `record` and `required` patterns
- Create secure endpoints with JWT token validation and role-based access
- Implement service layer with async/await and dependency injection
- Generate EF Core data layer with Npgsql for PostgreSQL
- Build FluentValidation validators for complex business rules
- Handle errors with custom exceptions and middleware integration
- Structure pagination, filtering, and sorting
- Apply authorization gates (forge.admin, forge.read, forge.write)

❌ **Agents STRUGGLE WITH:**
- Frappe integration (no HTTP client abstraction exists yet)
- Complex tenant isolation scenarios
- Implicit naming conventions (not all documented)
- Test infrastructure setup
- Enum-based domain-driven design patterns
- Correlation ID propagation through layers

### 1.3 Current Architecture Assessment

**Verdict:** Forge BFF is **production-grade** with clear patterns but **missing critical Frappe integration abstractions** that agents need to generate CRUD endpoints that call Frappe DocTypes.

The existing codebase demonstrates:
- Mature middleware-based architecture (ExceptionHandlerMiddleware, CorrelationIdMiddleware)
- Comprehensive security model (JWT + scopes + authorization gates)
- Solid data layer patterns (EF Core, DbContext pooling, connection management)
- Minimal API style with group routing
- Strong validation at request and business logic layers

**Gap:** Frappe integration is currently invisible to agents. No library, no documentation, no HTTP client abstraction.

### 1.4 Key Gaps for Agent Generation

| Gap | Impact | Severity | Phase |
|-----|--------|----------|-------|
| No Frappe HTTP client abstraction | Agents can't generate Frappe CRUD | CRITICAL | Phase 1 |
| No base CRUD service classes | Agents repeat boilerplate 300+ lines per entity | HIGH | Phase 2 |
| No CRUD endpoint templates | Agents must infer patterns from one example | HIGH | Phase 2 |
| Missing Frappe integration docs | Implicit conventions (site routing, DocType mapping) | HIGH | Phase 3 |
| No field-level authorization pattern | Agents can't handle row-level security | MEDIUM | Future |
| No idempotency pattern | Agents omit retry-safe endpoints | MEDIUM | Future |
| Test infrastructure TODO | Agents must write 100% of test setup | MEDIUM | Phase 3 |

---

## 2. Current BFF Architecture

### 2.1 Endpoint Structure: Minimal API with Group Routing

**Pattern:** .NET 10 Minimal APIs with group routing. No MVC controllers.

```csharp
// Program.cs: Endpoints are registered as map groups
var group = app.MapGroup("/api/v1/verticals")
    .WithTags("Verticals")
    .RequireAuthorization();

group.MapPost("/", EnrollVertical)
    .WithName("EnrollVertical")
    .Produces<VerticalResponse>(StatusCodes.Status201Created)
    .RequireAuthorization("forge.admin");
```

**Key principles:**
- **Grouped routes:** `/api/v1/{resource}` prefix ensures consistency
- **Versioning:** All endpoints live under `/api/v1/`; migration to v2 is explicit
- **Metadata:** `WithName()`, `WithSummary()`, `Produces()` generate OpenAPI docs automatically
- **Authorization:** Declared inline (`RequireAuthorization("forge.admin")`)
- **Status codes:** Explicitly documented per operation

**Reference:** `VerticalEndpoints.cs` (lines 23–80)

### 2.2 Service Layer Pattern: Dependency Injection, Async All the Way

**Pattern:** Scoped services with constructor-injected dependencies.

```csharp
public sealed class VerticalService(
    ForgeDbContext db,
    IOptions<ForgeGitHubOptions>? gitHubOptions = null) : IVerticalService
{
    public async Task<VerticalResponse> EnrollAsync(
        VerticalEnrollmentRequest request,
        CancellationToken ct = default)
    {
        var failures = VerticalRequestValidator.Validate(request);
        if (failures.Count > 0) throw new ValidationException(failures);
        
        // ... async operations ...
    }
}
```

**Registration (Program.cs):**
```csharp
builder.Services.AddScoped<IVerticalService, VerticalService>();
```

**Key principles:**
- **Sealed classes:** Prevent accidental inheritance; signal no extension points
- **Constructor injection:** Explicit dependencies, no service locator anti-pattern
- **Async everywhere:** `async Task`, `CancellationToken ct = default`, `.ConfigureAwait(false)`
- **Validation first:** Throw before data layer operations
- **Custom exceptions:** Let middleware handle HTTP mapping

**Reference:** `VerticalService.cs` (lines 31–75)

### 2.3 Repository/Data Access: EF Core + Npgsql, Interceptors, Connection Pooling

**Pattern:** DbContext pooling with custom interceptors for credential rotation.

```csharp
// Program.cs: DbContext pooling with up to 128 connections
builder.Services.AddDbContextPool<ForgeDbContext>((provider, options) =>
    options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>(), npgsql =>
        npgsql.CommandTimeout(10))
        .AddInterceptors(provider.GetRequiredService<DatabaseConnectionInterceptor>()));
```

**Connection rotation:**
- AWS Secrets Manager integration: `DatabaseSecretReader` reads rotating credentials
- `DatabaseConnectionOpener` retries 28P01 (password auth failed) errors
- `DatabaseConnectionInterceptor` replaces connections on demand
- Singleton `NpgsqlDataSource`: Thread-safe, connection pooled

**Query patterns (VerticalService.ListAsync):**
```csharp
var verticals = await db.Verticals
    .AsNoTracking()          // Read-only: no change tracking overhead
    .Include(v => v.CloudConfig)
    .Include(v => v.SourceControlConfig)
    .Where(v => v.IsActive)
    .OrderBy(v => v.Slug)
    .ToListAsync(ct);
```

**Key principles:**
- **AsNoTracking():** For read-only queries, avoid change tracking
- **Include():** Eager load related entities; prevent N+1 queries
- **CancellationToken:** Propagate throughout; respect client disconnect
- **CommandTimeout(10):** Fast-fail for hung queries

**Reference:** `Program.cs` (lines 76–126); `ForgeDbContext.cs` (lines 29–80)

### 2.4 Request/Response DTOs: `record` + `required`

**Pattern:** Immutable records with required properties. Validation separate.

```csharp
public record VerticalEnrollmentRequest
{
    public required string Slug { get; init; }
    public required string DisplayName { get; init; }
    public required CloudProviderConfig CloudProvider { get; init; }
    public required SourceControlConfig SourceControl { get; init; }
    public required VerticalTechDefaults TechDefaults { get; init; }
    public AuthConfig? Auth { get; init; }
    public ResilienceConfig? Resilience { get; init; }
    public bool MultiTenancy { get; init; } = false;  // Optional with default
}

public record VerticalResponse
{
    public required Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string DisplayName { get; init; }
    public required IReadOnlyList<string> Environments { get; init; }
    public required DateTimeOffset EnrolledAt { get; init; }
}
```

**Validation decorators:** None. Validation is a service responsibility.

```csharp
// VerticalRequestValidator.cs
public static IReadOnlyList<ValidationFailure> Validate(VerticalEnrollmentRequest request)
{
    // Returns list of failures; service throws if any
    var failures = new List<ValidationFailure>();
    ValidateSlug(request.Slug, failures);
    ValidateEmail(request.OwnerEmail, failures);
    return failures;
}
```

**Key principles:**
- **Records are immutable:** `.init` prevents post-construction modification
- **`required` keyword:** Forces initialization; nullability is explicit
- **No attributes:** Validation logic is centralized in validator classes
- **Mapping:** `MapToResponse()` transforms entity → DTO

**Reference:** `VerticalEnrollmentRequest.cs`; `VerticalResponse.cs`; `VerticalRequestValidator.cs`

### 2.5 Configuration and Registration

**Pattern:** Options pattern + `appsettings.json` sections.

```csharp
// Program.cs
builder.Services.AddOptions<ForgeAuthenticationOptions>()
    .BindConfiguration(ForgeAuthenticationOptions.SectionName);
builder.Services.AddOptions<ForgeRateLimitingOptions>()
    .BindConfiguration(ForgeRateLimitingOptions.SectionName);
```

**appsettings.json structure:**
```json
{
  "Database": {
    "SecretId": "forge/db-credentials",
    "RootCertificate": "/app/ca.crt"
  },
  "Forge": {
    "Authentication": {
      "Authority": "https://...oidc...",
      "ClientId": "forge-api",
      "Audience": "forge-api"
    },
    "RateLimiting": {
      "Enabled": true,
      "PermitLimit": 100,
      "WindowMinutes": 1
    }
  }
}
```

**Key principles:**
- **Secrets in Secrets Manager:** Database passwords never in appsettings
- **Configuration objects:** Strong-typed `IOptions<T>` instead of string keys
- **Defaults:** Options objects provide sensible defaults if config missing

**Reference:** `Program.cs` (lines 160–195); config DTOs in `Models/Configuration/`

---

## 3. CRUD Implementation Standards

### 3.1 Existing Reference Implementations: Vertical CRUD

**Example:** Full Vertical resource CRUD in `VerticalEndpoints.cs` and `VerticalService.cs`

| Operation | Endpoint | Status Code | Reference |
|-----------|----------|-------------|-----------|
| **CREATE** | `POST /api/v1/verticals` | 201 Created | Lines 30–40 |
| **READ** | `GET /api/v1/verticals/{slug}` | 200 OK | Lines 48–54 |
| **LIST** | `GET /api/v1/verticals` | 200 OK | Lines 42–46 |
| **UPDATE** | `PUT /api/v1/verticals/{slug}` | 200 OK | Lines 56–62 |
| **DELETE** | `DELETE /api/v1/verticals/{slug}` | 204 No Content | Lines 64–70 |

**Other implementations:**
- `AgentCredentialEndpoints.cs` - CREATE credential, LIST, GET, REVOKE
- `HumanApprovalEndpoints.cs` - CREATE approval, LIST, GET, REJECT

### 3.2 API Versioning: `/api/v1/` Pattern

**Convention:** All endpoints prefixed with `/api/v1/`.

```csharp
var group = app.MapGroup("/api/v1/verticals")
```

**Migration strategy (not yet implemented):**
- If breaking changes occur, routes move to `/api/v2/{resource}`
- Old routes remain in production for 1-2 versions
- Deprecation headers alert clients (e.g., `Deprecation: true`, `Sunset: 2026-12-31T00:00:00Z`)

**OpenAPI versioning:**
```csharp
options.SwaggerDoc("v1", new OpenApiInfo { 
    Version = "v1", 
    Title = "Pervaxis Forge API" 
});
```

### 3.3 Standard CRUD Operations with Request/Response Shapes

#### CREATE (POST)

```csharp
group.MapPost("/", EnrollVertical)
    .WithName("EnrollVertical")
    .WithSummary("Enroll a new vertical")
    .Produces<VerticalResponse>(StatusCodes.Status201Created)
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status409Conflict)
    .RequireAuthorization("forge.admin");

static async Task<IResult> EnrollVertical(
    VerticalEnrollmentRequest request,
    IVerticalService service,
    CancellationToken ct)
{
    var response = await service.EnrollAsync(request, ct);
    return Results.Created($"/api/v1/verticals/{response.Slug}", response);
}
```

**Status codes:**
- `201 Created`: Resource created successfully. Response includes full resource + Location header.
- `400 Bad Request`: Validation failed (from `ProblemDetails` middleware)
- `409 Conflict`: Slug already exists (from `SlugConflictException`)
- `401 Unauthorized`: No JWT token or invalid scopes
- `403 Forbidden`: Authorized but lacks `forge.admin` scope

#### READ (GET by ID)

```csharp
group.MapGet("/{slug}", GetVertical)
    .WithName("GetVertical")
    .WithSummary("Get vertical details by slug")
    .Produces<VerticalResponse>()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .RequireAuthorization("forge.read");

static async Task<IResult> GetVertical(
    string slug,
    IVerticalService service,
    CancellationToken ct)
{
    var response = await service.GetAsync(slug, ct);
    return Results.Ok(response);
}
```

**Status codes:**
- `200 OK`: Resource found. Response includes resource.
- `404 Not Found`: Resource does not exist.
- `401 Unauthorized` / `403 Forbidden`

#### LIST (GET all)

```csharp
group.MapGet("/", ListVerticals)
    .WithName("ListVerticals")
    .WithSummary("List all enrolled verticals")
    .Produces<IEnumerable<VerticalSummaryResponse>>()
    .RequireAuthorization("forge.read");

static async Task<IResult> ListVerticals(
    IVerticalService service,
    CancellationToken ct)
{
    var response = await service.ListAsync(ct);
    return Results.Ok(response);
}
```

**Pagination pattern (not shown but expected):**
```csharp
// Future: query parameters
?page=1&pageSize=20&orderBy=slug

// Response envelope
{
  "items": [ { ... }, { ... } ],
  "pagination": {
    "page": 1,
    "pageSize": 20,
    "total": 150,
    "pageCount": 8
  }
}
```

#### UPDATE (PATCH or PUT)

```csharp
group.MapPut("/{slug}", UpdateVertical)
    .WithName("UpdateVertical")
    .WithSummary("Update mutable vertical fields")
    .Produces<VerticalResponse>()
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .RequireAuthorization("forge.admin");

static async Task<IResult> UpdateVertical(
    string slug,
    UpdateVerticalRequest request,
    IVerticalService service,
    CancellationToken ct)
{
    var response = await service.UpdateAsync(slug, request, ct);
    return Results.Ok(response);
}
```

**Distinction:**
- **PUT:** Replace entire resource (all fields required, immutable fields rejected)
- **PATCH:** Partial update (only changed fields sent)

Forge uses PUT for simplicity; agents should use the same unless explicitly noted.

#### DELETE

```csharp
group.MapDelete("/{slug}", UnenrollVertical)
    .WithName("UnenrollVertical")
    .WithSummary("Unenroll (soft-delete) a vertical")
    .Produces(StatusCodes.Status204NoContent)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .RequireAuthorization("forge.admin");

static async Task<IResult> UnenrollVertical(
    string slug,
    IVerticalService service,
    CancellationToken ct)
{
    await service.DeleteAsync(slug, ct);
    return Results.NoContent();
}
```

**Soft delete pattern:**
```csharp
// In service:
vertical.IsActive = false;
await db.SaveChangesAsync(ct);

// In queries:
.Where(v => v.IsActive)  // Always filter out inactive
```

### 3.4 Error Responses: Validation, 4xx, 5xx

**Format: RFC 7807 Problem Details**

Validation error (400):
```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Validation Error",
  "status": 400,
  "detail": "Slug must start with a lowercase letter. Owner email must be a valid email address.",
  "errorId": "9b2a3d1c-5e78-4f92-b1d2-7c3e6a9f2b1d",
  "correlationId": "req-2026-01-15-12345-abc"
}
```

Conflict error (409):
```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Conflict",
  "status": 409,
  "detail": "Slug 'my-vertical' already exists.",
  "errorId": "7c2d4e9f-1a3b-4d5e-9c2f-6b8a5e1d3f2a",
  "correlationId": "req-2026-01-15-12345-def"
}
```

**ExceptionHandlerMiddleware maps exceptions:**

```csharp
// ExceptionHandlerMiddleware.cs
return ex switch
{
    FluentValidation.ValidationException fluentEx => new ProblemDetails
    {
        Type = "https://tools.ietf.org/html/rfc7807",
        Title = "Validation Error",
        Status = StatusCodes.Status400BadRequest,
        Detail = string.Join(" ", fluentEx.Errors.Select(e => e.ErrorMessage))
    },

    SlugConflictException => new ProblemDetails
    {
        Type = "https://tools.ietf.org/html/rfc7807",
        Title = "Conflict",
        Status = StatusCodes.Status409Conflict,
        Detail = ex.Message
    },
    
    _ => new ProblemDetails { ... 500 ... }
};
```

**Key principles:**
- **errorId:** Unique per request; logged server-side for debugging
- **correlationId:** Ties related requests together across services
- **detail:** Human-readable error message; never expose stack traces to clients
- **type:** Always RFC 7807 URI; can be customized per error class

### 3.5 Pagination, Filtering, Sorting Patterns

**Not yet implemented in Forge, but expected pattern:**

```csharp
// Request query parameters
GET /api/v1/verticals?page=2&pageSize=10&orderBy=displayName&filter=team:platform

// Service method signature
public async Task<PaginatedResponse<VerticalSummaryResponse>> ListAsync(
    int page = 1,
    int pageSize = 20,
    string orderBy = "slug",
    string filter = null,
    CancellationToken ct = default)

// Response envelope
{
  "items": [ ... ],
  "pagination": {
    "page": 2,
    "pageSize": 10,
    "total": 145,
    "pageCount": 15,
    "hasPreviousPage": true,
    "hasNextPage": true
  }
}
```

**Future implementation:** See `docs/BFF_CRUD_STANDARD.md` Section 2.1 for full specification.

---

## 4. Security & Authorization

### 4.1 JWT Authentication Pattern

**Token source:** OIDC provider (AWS Cognito or similar) or Forge API key.

```csharp
// Program.cs
builder.Services.AddForgeAuthentication(builder.Configuration);
```

**Authentication flow:**

1. Client sends `Authorization: Bearer {token}` header
2. OIDC middleware validates JWT signature using public key from OIDC provider
3. Claims are extracted: `sub` (user ID), `forge:scope` (agent scopes)
4. `HttpContext.User` populated with ClaimsPrincipal
5. Endpoints check `RequireAuthorization()` and scope requirements

**JWT claims (expected):**
```json
{
  "sub": "user-id-or-agent-id",
  "aud": "forge-api",
  "forge:scope": [ "read", "generate", "push" ],
  "exp": 1705276800,
  "iat": 1705190400
}
```

**Local override:** API key authentication via `ForgeApiKeyAuthenticationHandler` for agents:
- Request header: `X-Agent-Key: {hashed-key}`
- Handler extracts scopes from `AgentCredential.Scopes` database row
- Same authorization checks apply

**Reference:** `Infrastructure/Extensions/AuthenticationExtensions.cs`; `Services/ForgeApiKeyAuthenticationHandler.cs`

### 4.2 Tenant Isolation: Vertical-Scoped Requests

**Single-tenant model:** Each vertical is isolated. Agents act within a vertical scope.

```csharp
// Request path includes tenant boundary
POST /api/v1/verticals/{slug}/services

// Service layer enforces tenant boundary
public async Task<GeneratedServiceResponse> GenerateAsync(
    string verticalSlug,
    GenerationRequest request,
    CancellationToken ct)
{
    var vertical = await db.Verticals
        .FirstOrDefaultAsync(v => v.Slug == verticalSlug && v.IsActive, ct)
        ?? throw new NotFoundException($"Vertical '{verticalSlug}' not found");
    
    // All subsequent queries scoped to this vertical
    // ...
}
```

**Key principle:** Vertical slug is part of URL path, not a query parameter. HTTP caching and logging respect this boundary.

**Future multi-tenant model:** See `docs/FORGE_MULTITENANCY_V1_SPEC.md`.

### 4.3 Role-Based Authorization: Scopes and Gates

**Scope model (ForgeScopes.cs):**

| Scope | Permits | Use Case |
|-------|---------|----------|
| `read` | List, get, validate connectivity, read audit logs | Auditors, CI/CD validation |
| `generate` | Generate service ZIPs (download only, no push) | Local development |
| `push` | Generate and push to GitHub | CI/CD pipelines, Launchpad |
| `deploy` | Trigger Press Infra runs | Deployment automation |
| `admin` | Enroll, update, unenroll verticals; create credentials | Forge operators |

**Gate pattern:**
```csharp
group.MapPost("/", EnrollVertical)
    .RequireAuthorization("forge.admin");  // Check for specific scope

group.MapGet("/", ListVerticals)
    .RequireAuthorization("forge.read");
```

**Implementation:**
```csharp
// Minimal API extension method
public static IEndpointConventionBuilder RequireAuthorization(
    this IEndpointConventionBuilder builder,
    string scope)
{
    builder.AddEndpointFilter(async (ctx, next) =>
    {
        var user = ctx.HttpContext.User;
        var userScopes = user.FindAll("forge:scope").Select(c => c.Value);
        
        if (!userScopes.Contains(scope))
        {
            return Results.Forbid();
        }
        
        return await next(ctx);
    });
    
    return builder;
}
```

**Shared admin key:**
- One master `forge-admin` credential stored in Secrets Manager
- All authorization checks bypass scope verification for this credential
- Used for internal provisioning, not for agents

### 4.4 Credential Management: Scopes, Hashing, Rotation

**Agent credentials stored in `agent_credentials` table:**

```csharp
public class AgentCredential
{
    public Guid Id { get; init; }
    public required string AgentId { get; init; }              // e.g., "claude-agent-123"
    public required string HashedKey { get; init; }            // SHA256(key)
    public required IReadOnlyList<string> Scopes { get; init; } // ["read", "generate"]
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RevokedAt { get; init; }             // NULL = active
}
```

**Key lifecycle:**
1. Admin creates credential: `POST /api/v1/credentials` with scopes
2. Response includes unhashed key (shown once; must be saved by agent)
3. Server stores SHA256(key) in database
4. Agent sends key in header: `X-Agent-Key: {key}` → handler hashes and looks up
5. Admin revokes: `DELETE /api/v1/credentials/{id}` → `RevokedAt = NOW()`

**Key principles:**
- Never store unhashed keys
- Hashing is one-way; lost keys cannot be recovered (agent must request new one)
- Revocation is immediate; no grace period

**Reference:** `AgentCredentialEndpoints.cs`; `Services/ForgeApiKeyAuthenticationHandler.cs`

---

## 5. Data Validation & Business Rules

### 5.1 Validation Layers: Request, Business Rule, Database

**Layer 1: Request validation (VerticalRequestValidator.cs)**

```csharp
public static IReadOnlyList<ValidationFailure> Validate(VerticalEnrollmentRequest request)
{
    var failures = new List<ValidationFailure>();
    
    ValidateSlug(request.Slug, failures);                // Regex: ^[a-z][a-z0-9-]*$
    ValidateDisplayName(request.DisplayName, failures);  // Length: 1–255
    ValidateEmail(request.OwnerEmail, failures);          // Format: valid@email.com
    ValidateCloudProvider(request.CloudProvider, failures); // AWS account ID: 12 digits
    ValidateTechDefaults(request.TechDefaults, failures); // Environments exist, etc.
    
    return failures;
}

// In service:
var failures = VerticalRequestValidator.Validate(request);
if (failures.Count > 0) throw new ValidationException(failures);
```

**Layer 2: Business rule validation (Service layer)**

```csharp
// Check for conflicts
if (await db.Verticals.AnyAsync(v => v.Slug == request.Slug, ct))
    throw new SlugConflictException(request.Slug);

// Allocate port if needed
vertical.LocalPort = await AllocateLocalPortAsync(ct);
```

**Layer 3: Database constraints**

```sql
-- ForgeDbContext.OnModelCreating
e.HasIndex(v => v.Slug).IsUnique();
e.HasIndex(v => v.LocalPort).IsUnique();

-- Error on duplicate INSERT → DbUpdateException → middleware → 409 Conflict
```

### 5.2 Error Handling: ValidationException Mapping to 400

**Custom exception types:**

```csharp
// Services/ValidationException.cs
public class ValidationException : Exception
{
    public IReadOnlyList<ValidationFailure> Failures { get; }
    
    public ValidationException(IReadOnlyList<ValidationFailure> failures)
        => Failures = failures;
}

public record ValidationFailure
{
    public required string PropertyName { get; init; }
    public required string ErrorMessage { get; init; }
}

// Services/SlugConflictException.cs
public class SlugConflictException : Exception
{
    public string Slug { get; }
    
    public SlugConflictException(string slug)
        : base($"Slug '{slug}' already exists.")
        => Slug = slug;
}
```

**Middleware mapping (ExceptionHandlerMiddleware.cs, lines 68–97):**

```csharp
catch (ValidationException ex)
    => ProblemDetails with { Status = 400, Title = "Validation Error" }

catch (SlugConflictException ex)
    => ProblemDetails with { Status = 409, Title = "Conflict" }
```

**Client receives:**
```json
{
  "status": 400,
  "title": "Validation Error",
  "detail": "Slug must start with a lowercase letter. Owner email must be a valid email address."
}
```

### 5.3 Custom Exceptions: SlugConflictException, NotFoundException, etc.

**Convention:** Create a custom exception per distinct error condition.

```csharp
// Services/SlugConflictException.cs
public class SlugConflictException(string slug) 
    : Exception($"Slug '{slug}' already exists.");

// Infrastructure/Middleware/ExceptionHandlerMiddleware.cs
catch (SlugConflictException) => ProblemDetails with { Status = 409 }
```

**Agents should follow:**
1. Create exception in `Services/` folder
2. Inherit from `Exception`
3. Include relevant details (slug, ID, etc.)
4. Add mapping in `ExceptionHandlerMiddleware`
5. Document expected status code

---

## 6. Cross-Cutting Capabilities

| Capability | Implemented | Status | Score |
|-----------|-------------|--------|-------|
| **Audit logging** | Partial | GenerationLog table exists; not full audit trail | 60/100 |
| **Correlation IDs** | ✅ YES | CorrelationIdMiddleware propagates across requests | 95/100 |
| **Structured logging** | ✅ YES | Serilog configured; correlation ID in every log | 90/100 |
| **Exception handling** | ✅ YES | ExceptionHandlerMiddleware with ProblemDetails | 95/100 |
| **Idempotency** | ❌ NO | No idempotency keys or deduplication | 0/100 |
| **Rate limiting** | ✅ YES | Built-in; can be configured; not tested under load | 75/100 |
| **Response caching** | ✅ YES | OutputCaching middleware configured | 85/100 |
| **Background processing** | ✅ YES | GenerationService async; runs in-process | 70/100 |
| **File attachments** | ❌ NO | Out of scope; Forge handles artifact generation | 0/100 |

### 6.1 Audit Logging

**Current:** `GenerationLog` entity tracks generation requests (spec, status, timestamp).

```csharp
public class GenerationLog
{
    public Guid Id { get; init; }
    public string VerticalSlug { get; init; }
    public string Manifest { get; init; }  // JSON spec
    public string Status { get; init; }    // "Queued", "Running", "Completed", "Failed"
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
}
```

**Gap:** No full audit trail for all CRUD operations (Enroll, Update, Delete). Only generation is logged.

**Recommendation:** Future phase should add audit events table:
```csharp
public class AuditEvent
{
    public Guid Id { get; init; }
    public string AgentId { get; init; }
    public string Action { get; init; }      // "EnrollVertical", "UpdateVertical"
    public string TargetSlug { get; init; }
    public string ChangesSerialized { get; init; }  // Before/after JSON
    public DateTimeOffset Timestamp { get; init; }
}
```

### 6.2 Correlation IDs

**Implementation:** CorrelationIdMiddleware generates or extracts from header.

```csharp
// Program.cs
app.UseMiddleware<CorrelationIdMiddleware>();

// Infrastructure/Middleware/CorrelationIdMiddleware.cs
public async Task InvokeAsync(HttpContext context)
{
    var correlationId = context.Request.Headers["X-Correlation-Id"].ToString()
        ?? $"req-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString()[..8]}";
    
    context.Items["CorrelationId"] = correlationId;
    context.Response.Headers["X-Correlation-Id"] = correlationId;
    
    await _next(context);
}
```

**Propagation:**
- **HTTP handlers:** `CorrelationIdHandler` adds to outbound requests
- **Logging:** Every log line includes correlation ID via Serilog enrichment
- **Error responses:** ProblemDetails include correlationId
- **Database:** Could be added to audit log

**Example log line:**
```
[2026-01-15 09:45:32.123 +00:00 INF] CorrelationId=req-20260115-094532-abc123 
  Enrolled vertical with slug={slug} VerticalId={id}
```

### 6.3 Structured Logging

**Framework:** Serilog configured via `AddForgeSerilog()` extension.

```csharp
// Infrastructure/Extensions/SerilogExtensions.cs
public static void AddForgeSerilog(this WebApplicationBuilder builder)
{
    var logger = new LoggerConfiguration()
        .WriteTo.Console(new CompactJsonFormatter())
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "Pervaxis.Forge.Api")
        .CreateLogger();
    
    builder.Logging.ClearProviders();
    builder.Logging.AddSerilog(logger);
}
```

**Usage:**
```csharp
_logger.LogInformation(
    "Enrolled vertical with slug={Slug} owner={OwnerEmail}",
    vertical.Slug,
    vertical.OwnerEmail);

// Output: { "Slug": "my-vertical", "OwnerEmail": "team@example.com", ... }
```

**Key principles:**
- Structured fields (key-value pairs) make logs queryable
- Never interpolate sensitive data; use parameterized logging
- Correlation ID automatically added by enricher

### 6.4 Exception Handling

**Central point:** `ExceptionHandlerMiddleware` (lines 1–100).

**Responsibilities:**
1. Catch all exceptions (try/catch wrapper around next())
2. Map exception type → HTTP status + ProblemDetails
3. Generate unique errorId for server-side lookup
4. Log at appropriate level (info, warning, error)
5. Write response (never partial response)

**Exception mappings (lines 68–97):**

| Exception | Status | Logged At |
|-----------|--------|-----------|
| `ValidationException` | 400 | Information |
| `SlugConflictException` | 409 | Warning |
| `OperationCanceledException` | 499 | Warning |
| `BrokenCircuitException` | 503 | Warning |
| `Exception` (catch-all) | 500 | Error |

**Response format:**
```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Internal Server Error",
  "status": 500,
  "detail": "[Development] Exception message and stack trace",
  "errorId": "9b2a3d1c-5e78-4f92-b1d2-7c3e6a9f2b1d",
  "correlationId": "req-20260115-094532-abc123"
}
```

### 6.5 Idempotency

**Status:** NOT IMPLEMENTED

**Expected pattern for safe agents:**
```csharp
// Request includes idempotency key
POST /api/v1/verticals
Idempotency-Key: uuid-{generation-id}

// Service stores result with key
await db.IdempotencyKeys.AddAsync(new {
    Key = idempotencyKey,
    Result = response,
    CreatedAt = DateTime.UtcNow
});

// Duplicate request returns cached result
if (await db.IdempotencyKeys.FirstOrDefaultAsync(k => k.Key == idempotencyKey))
    return cachedResult;
```

**Gap:** Critical for agent safety. If agent retries enrollment due to timeout, should not create duplicate vertical.

**Recommendation:** Implement in Phase 3 (Post-MVP).

### 6.6 Rate Limiting

**Configuration:**
```json
{
  "Forge": {
    "RateLimiting": {
      "Enabled": true,
      "PermitLimit": 100,
      "WindowMinutes": 1
    }
  }
}
```

**Implementation (Program.cs, lines 162–176):**
```csharp
builder.Services.AddRateLimiter(limiterOptions =>
{
    limiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    limiterOptions.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, rateLimiting.PermitLimit),
                Window = TimeSpan.FromMinutes(Math.Max(1, rateLimiting.WindowMinutes))
            }));
});
```

**Behavior:**
- **Per-user/per-IP:** Each authenticated user or IP gets own bucket
- **Fixed window:** 100 requests per 1 minute
- **Rejection:** Returns 429 Too Many Requests

**Gap:** Not tested under sustained load. May need tuning per vertical.

### 6.7 Response Caching

**OutputCaching middleware (Program.cs, line 161):**
```csharp
builder.Services.AddOutputCache();
```

**Usage (not yet in endpoints, but pattern):**
```csharp
group.MapGet("/{slug}", GetVertical)
    .CacheOutput(policy => policy
        .Expire(TimeSpan.FromMinutes(5))
        .SetVaryByQuery("expand"));  // Vary by query parameters
```

**Key principles:**
- Cache by default; invalidate on mutation
- Vary by user, query parameters, headers
- 5-10 minute TTL for reference data (verticals list)

### 6.8 Background Processing

**Current:** Synchronous within request → response.

```csharp
// GenerationService.GenerateAsync()
public async Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken ct)
{
    var print = await _printGenerator.GenerateAsync(request, ct);  // Runs inline
    // ... takes 10-30 seconds in some cases
    return result;
}
```

**Gap:** Long-running operations block HTTP response. No background job queue.

**Future pattern (Phase 2):**
- Enqueue job to background service (or AWS SQS)
- Return 202 Accepted with job ID
- Client polls or uses webhook for completion

```csharp
// POST /api/v1/generate → 202 Accepted { jobId: "..." }
// GET /api/v1/generations/{jobId} → { status: "Running", progress: 45% }
// Webhook: POST https://agent-callback/ { jobId, status: "Completed", result: ... }
```

---

## 7. Testing Strategy

### 7.1 Unit Testing Patterns

**Status:** Minimal. Only validator tests exist.

```csharp
// TODO: Phase 0 — enrollment endpoint integration tests (real PostgreSQL)
// tests/Pervaxis.Forge.Api.Tests/Endpoints/VerticalEndpointsTests.cs
```

**Expected pattern:**
```csharp
[TestFixture]
public class VerticalServiceTests
{
    private Mock<ForgeDbContext> _dbContext;
    private VerticalService _service;
    
    [SetUp]
    public void Setup()
    {
        _dbContext = new Mock<ForgeDbContext>();
        _service = new VerticalService(_dbContext.Object);
    }
    
    [Test]
    public async Task EnrollAsync_WithValidRequest_CreatesVertical()
    {
        // Arrange
        var request = new VerticalEnrollmentRequest { Slug = "my-vertical", ... };
        
        // Act
        var response = await _service.EnrollAsync(request, CancellationToken.None);
        
        // Assert
        Assert.That(response.Slug, Is.EqualTo("my-vertical"));
        _dbContext.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
```

### 7.2 Service and Endpoint Integration Tests

**Expected structure:**

```csharp
[TestFixture]
public class VerticalEndpointsIntegrationTests : IAsyncLifetime
{
    private WebApplication _app;
    private HttpClient _client;
    private ForgeDbContext _db;
    
    // Setup test database (PostgreSQL or in-memory)
    public async Task InitializeAsync()
    {
        // Start WebApplication with test configuration
        // Create database schema
    }
    
    [Test]
    public async Task EnrollVertical_WithValidRequest_Returns201()
    {
        // Arrange
        var request = new VerticalEnrollmentRequest { ... };
        
        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/verticals", request);
        
        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var result = await response.Content.ReadAsAsync<VerticalResponse>();
        Assert.That(result.Slug, Is.EqualTo(request.Slug));
    }
}
```

### 7.3 Mocking Patterns

**Service mocks (Moq):**
```csharp
var mockVerticalService = new Mock<IVerticalService>();
mockVerticalService
    .Setup(s => s.EnrollAsync(It.IsAny<VerticalEnrollmentRequest>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(new VerticalResponse { Slug = "test", ... });
```

**Future: Mocking Frappe responses**
```csharp
var mockFrappeClient = new Mock<IFrappeDocTypeRepository>();
mockFrappeClient
    .Setup(c => c.CreateAsync(It.IsAny<string>(), It.IsAny<JObject>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(new DocTypeRecord { Id = "doc-1", ... });
```

### 7.4 Quality Gates Per Endpoint

**Recommended test coverage:**

| Scenario | Method | Expected Status | Test Name |
|----------|--------|-----------------|-----------|
| Happy path (valid request) | POST | 201 | EnrollVertical_WithValidRequest_Returns201Created |
| Validation error | POST | 400 | EnrollVertical_WithInvalidSlug_Returns400BadRequest |
| Conflict (duplicate slug) | POST | 409 | EnrollVertical_WithDuplicateSlug_Returns409Conflict |
| Authorization missing | POST | 401 | EnrollVertical_WithoutToken_Returns401Unauthorized |
| Insufficient scope | POST | 403 | EnrollVertical_WithoutAdminScope_Returns403Forbidden |
| Resource not found | GET | 404 | GetVertical_WithNonexistentSlug_Returns404NotFound |
| Soft delete (IsActive = false) | GET | 404 | GetVertical_WithDeletedVertical_Returns404NotFound |

**Test framework:** xUnit + FluentAssertions (or similar)

---

## 8. Frappe Integration Assessment

### 8.1 Current Frappe Integration Status

**Verdict:** NONE. Frappe is out of scope for Forge Phase 0.

**What exists:**
- No HTTP client for Frappe
- No DocType mapping layer
- No site/tenant routing logic
- No error translation (Frappe error → HTTP status)

**Where it would go:**
```
pervaxis-forge-api/
├── Infrastructure/
│   └── Frappe/
│       ├── IFrappeDocTypeRepository.cs      (abstraction)
│       ├── FrappeHttpClient.cs               (HTTP wrapper)
│       ├── FrappeDocTypeMapper.cs            (entity ↔ DocType)
│       └── FrappeErrorHandler.cs             (error translation)
├── Services/
│   └── FrappeIntegrationService.cs           (coordinates Frappe calls)
└── Models/
    └── Frappe/
        ├── DocTypeRecord.cs                 (Frappe DocType record)
        ├── FrappeResponse.cs
        └── FrappeError.cs
```

### 8.2 Required Frappe Integration for Future

**Architecture:**

```
Forge BFF (C#/.NET)
    ↓ HTTP (REST)
Frappe Backend (Python/ERPNext)
    ↓ Database
PostgreSQL (Frappe data)
```

**Responsibilities:**

| Layer | Owns | Does NOT own |
|-------|------|-------------|
| Frappe BFF (Forge) | API contracts, JWT auth, tenant routing, field-level filtering, audit | DocType schema, business logic, validation rules, persistence |
| Frappe Backend | DocType schema, field definitions, validation, permissions, persistence | API contracts, HTTP status codes, Forge-specific error handling |

**Contract example:**

```csharp
// Forge BFF creates a Customer record in Frappe
public interface IFrappeDocTypeRepository
{
    Task<DocTypeRecord> CreateAsync(
        string docTypeName,          // "Customer"
        JObject fields,              // { "customer_name": "...", "email": "..." }
        CancellationToken ct);
    
    Task<DocTypeRecord> GetAsync(
        string docTypeName,          // "Customer"
        string name,                 // Document name (primary key)
        CancellationToken ct);
    
    Task<IReadOnlyList<DocTypeRecord>> ListAsync(
        string docTypeName,          // "Customer"
        Dictionary<string, object> filters, // { "disabled": false }
        int pageSize,
        int offset,
        CancellationToken ct);
}
```

### 8.3 Architecture for BFF ↔ Frappe Communication

**HTTP client setup (future Program.cs):**

```csharp
builder.Services.AddHttpClient<IFrappeDocTypeRepository, FrappeHttpClient>(client =>
{
    var frappeBaseUrl = builder.Configuration["Frappe:BaseUrl"];  // "https://erp.example.com"
    client.BaseAddress = new Uri(frappeBaseUrl.TrimEnd('/') + "/api/resource/");
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddHttpMessageHandler<FrappeAuthHandler>()      // Frappe session key or API key
.AddHttpMessageHandler<CorrelationIdHandler>();  // Propagate correlation ID
```

**Frappe auth options:**

| Method | Header | Setup | Note |
|--------|--------|-------|------|
| **API Key** | `Authorization: token {key}:{secret}` | Static; long-lived | Recommended for service-to-service |
| **Session** | `Cookie: sid={session_id}` | Login first; session expires | Not recommended for APIs |
| **Bearer Token** | `Authorization: Bearer {jwt}` | Custom Frappe auth app required | Future option |

**Error translation (future FrappeErrorHandler.cs):**

```csharp
// Frappe error response
{
  "exc": "frappe.exceptions.ValidationError",
  "exc_type": "ValidationError",
  "message": "Email must be unique"
}

// Translate to Forge exception
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
{
    var frappeError = JsonConvert.DeserializeObject<FrappeError>(ex.Content);
    
    if (frappeError.ExceptionType == "ValidationError")
        throw new FrappeValidationException(frappeError.Message);
    
    throw;  // Re-throw unrecognized errors
}

// Catch in service
catch (FrappeValidationException ex)
    throw new ValidationException(new[] { 
        new ValidationFailure("frappe", ex.Message) 
    });
```

**Tenant/site boundary:**

```csharp
// If Frappe is multi-tenant (multiple sites/ERPs):
// Each vertical → Frappe site

// Request to Frappe
POST https://erp.example.com/api/resource/Customer
X-Frappe-Site: {vertical.FrappeSiteId}
Authorization: token {api-key}:{api-secret}

// Response includes site in context
// No tenant routing needed if Frappe BFF is single-tenant per vertical
```

---

## 9. Agent CRUD Readiness Scoring

### 9.1 What Agents CAN Generate Now (Without Frappe)

**Score: 70/100**

✅ **Request/Response DTOs**
- `record` + `required` pattern understood
- Validation logic separate from DTOs
- Mapping strategies clear

✅ **Endpoints (Minimal API)**
- Group routing pattern clear
- Status code mapping familiar
- Authorization gates easy to replicate
- OpenAPI metadata (`Produces`, `WithSummary`)

✅ **Service Layer**
- Interface + implementation pattern
- Constructor injection
- Async/await throughout
- Custom exceptions for domain errors

✅ **Data Layer**
- EF Core + Npgsql queries
- Include() patterns for eager loading
- Soft delete convention
- Unique constraint handling

✅ **Validation**
- Custom validator classes (non-fluent)
- Regex patterns for formats
- Business rule checks

✅ **Testing (Partial)**
- Test structure known
- Mocking patterns clear
- Missing: test database setup, full integration tests

### 9.2 What Agents STRUGGLE WITH

**Score: 55/100**

❌ **Frappe Integration (100% blocking)**
- No library or HTTP client abstraction to reference
- No documentation on Frappe API contracts
- No error translation examples
- No site/tenant routing logic

❌ **Implicit Conventions**
- Port allocation algorithm (not obvious)
- Slug conflict retry logic (not obvious)
- Enum-based design for feature flags
- Naming conventions (component prefix rules)

❌ **Complex Scenarios**
- Multi-tenant isolation (future feature)
- Field-level authorization
- Circular dependencies (vertical → config → service)
- Background job queuing

❌ **Testing Infrastructure**
- Setting up PostgreSQL for integration tests
- Database seeding/cleanup
- Mocking complex scenarios
- Authorization testing patterns

### 9.3 Blocking Issues

| Issue | Severity | Impact | Workaround |
|-------|----------|--------|-----------|
| No Frappe HTTP client | CRITICAL | Agents cannot generate Frappe-aware CRUD | Build it in Phase 1 |
| No base CRUD service classes | HIGH | Agents repeat 300+ LOC per entity | Extract base class in Phase 2 |
| No CRUD endpoint templates | HIGH | Agents must infer from one example | Create templates in Phase 2 |
| Missing Frappe integration docs | HIGH | Implicit conventions agents miss | Write guide in Phase 3 |
| No idempotency keys | MEDIUM | Generated endpoints not agent-safe for retries | Phase 3 add-on |
| Test infrastructure TODO | MEDIUM | Agents write zero tests | Provide test harness in Phase 3 |

### 9.4 Score Breakdown by Category

```
Category                           Current   Blocking Issue           Phase
────────────────────────────────────────────────────────────────────────────
Architecture Foundation            85/100    None                     ✅
Security & Authorization           78/100    Implicit conventions     Phase 3
Data Validation                     82/100    None                     ✅
Error Handling                      85/100    None                     ✅
Testing Strategy                    45/100    Infrastructure TODO      Phase 3
Configuration & DI                 90/100    None                     ✅
Logging & Observability            80/100    Audit logging missing     Future
Frappe Integration                  0/100    HTTP client missing      CRITICAL
Pagination & Filtering              40/100   Not implemented yet       Future
Idempotency                          0/100   Not implemented yet       Future
────────────────────────────────────────────────────────────────────────────
Overall CRUD Readiness             70/100
```

---

## 10. Recommended BFF CRUD Blueprint

### 10.1 Standard Endpoint → Service → Data Layer Structure

```csharp
// File: Endpoints/EntityNameEndpoints.cs
internal static class EntityNameEndpoints
{
    internal static IEndpointRouteBuilder MapEntityNameEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/entity-names")
            .WithTags("EntityNames")
            .RequireAuthorization();

        // POST /api/v1/entity-names
        group.MapPost("/", CreateEntityName)
            .WithName("CreateEntityName")
            .Produces<EntityNameResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization("forge.admin");

        // GET /api/v1/entity-names
        group.MapGet("/", ListEntityNames)
            .WithName("ListEntityNames")
            .Produces<IEnumerable<EntityNameSummaryResponse>>()
            .RequireAuthorization("forge.read");

        // GET /api/v1/entity-names/{id}
        group.MapGet("/{id:guid}", GetEntityName)
            .WithName("GetEntityName")
            .Produces<EntityNameResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.read");

        // PUT /api/v1/entity-names/{id}
        group.MapPut("/{id:guid}", UpdateEntityName)
            .WithName("UpdateEntityName")
            .Produces<EntityNameResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.admin");

        // DELETE /api/v1/entity-names/{id}
        group.MapDelete("/{id:guid}", DeleteEntityName)
            .WithName("DeleteEntityName")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.admin");

        return app;
    }

    static async Task<IResult> CreateEntityName(
        CreateEntityNameRequest request,
        IEntityNameService service,
        CancellationToken ct)
    {
        var response = await service.CreateAsync(request, ct);
        return Results.Created($"/api/v1/entity-names/{response.Id}", response);
    }

    static async Task<IResult> ListEntityNames(
        IEntityNameService service,
        CancellationToken ct)
    {
        var response = await service.ListAsync(ct);
        return Results.Ok(response);
    }

    // ... other handlers ...
}
```

```csharp
// File: Services/IEntityNameService.cs
public interface IEntityNameService
{
    Task<EntityNameResponse> CreateAsync(
        CreateEntityNameRequest request,
        CancellationToken ct = default);

    Task<IReadOnlyList<EntityNameSummaryResponse>> ListAsync(
        CancellationToken ct = default);

    Task<EntityNameResponse> GetAsync(
        Guid id,
        CancellationToken ct = default);

    Task<EntityNameResponse> UpdateAsync(
        Guid id,
        UpdateEntityNameRequest request,
        CancellationToken ct = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken ct = default);
}

// File: Services/EntityNameService.cs
public sealed class EntityNameService(ForgeDbContext db) : IEntityNameService
{
    public async Task<EntityNameResponse> CreateAsync(
        CreateEntityNameRequest request,
        CancellationToken ct = default)
    {
        var failures = EntityNameRequestValidator.Validate(request);
        if (failures.Count > 0) throw new ValidationException(failures);

        // Business logic: check duplicates, allocate resources, etc.
        if (await db.EntityNames.AnyAsync(
            e => e.Name == request.Name && e.IsActive, ct))
            throw new EntityNameConflictException(request.Name);

        var entity = new EntityName
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.EntityNames.Add(entity);
        await db.SaveChangesAsync(ct);

        return MapToResponse(entity);
    }

    public async Task<IReadOnlyList<EntityNameSummaryResponse>> ListAsync(
        CancellationToken ct = default)
    {
        var entities = await db.EntityNames
            .AsNoTracking()
            .Where(e => e.IsActive)
            .OrderBy(e => e.Name)
            .ToListAsync(ct);

        return entities.Select(MapToSummaryResponse).ToList();
    }

    // ... other methods ...

    private static EntityNameResponse MapToResponse(EntityName entity)
        => new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            CreatedAt = entity.CreatedAt
        };

    private static EntityNameSummaryResponse MapToSummaryResponse(EntityName entity)
        => new()
        {
            Id = entity.Id,
            Name = entity.Name
        };
}
```

```csharp
// File: Data/Entities/EntityName.cs
public class EntityName
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
```

### 10.2 DTO Conventions

```csharp
// File: Models/Requests/CreateEntityNameRequest.cs
public record CreateEntityNameRequest
{
    public required string Name { get; init; }
    public string? Description { get; init; }
}

// File: Models/Requests/UpdateEntityNameRequest.cs
public record UpdateEntityNameRequest
{
    public required string Name { get; init; }
    public string? Description { get; init; }
}

// File: Models/Responses/EntityNameResponse.cs
public record EntityNameResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}

// File: Models/Responses/EntityNameSummaryResponse.cs
public record EntityNameSummaryResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}
```

### 10.3 Validation Strategy

```csharp
// File: Services/EntityNameRequestValidator.cs
public static class EntityNameRequestValidator
{
    private static readonly Regex NameRegex = new(@"^[a-zA-Z][a-zA-Z0-9\s\-]*$", RegexOptions.Compiled);

    public static IReadOnlyList<ValidationFailure> Validate(CreateEntityNameRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var failures = new List<ValidationFailure>();

        ValidateName(request.Name, failures);
        ValidateDescription(request.Description, failures);

        return failures;
    }

    private static void ValidateName(string name, ICollection<ValidationFailure> failures)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            failures.Add(new ValidationFailure(
                nameof(CreateEntityNameRequest.Name),
                "Name is required."));
            return;
        }

        if (name.Length > 100)
        {
            failures.Add(new ValidationFailure(
                nameof(CreateEntityNameRequest.Name),
                "Name must not exceed 100 characters."));
        }

        if (!NameRegex.IsMatch(name))
        {
            failures.Add(new ValidationFailure(
                nameof(CreateEntityNameRequest.Name),
                "Name must start with a letter and contain only letters, digits, spaces, and hyphens."));
        }
    }

    private static void ValidateDescription(string? description, ICollection<ValidationFailure> failures)
    {
        if (string.IsNullOrWhiteSpace(description))
            return;

        if (description.Length > 500)
        {
            failures.Add(new ValidationFailure(
                nameof(CreateEntityNameRequest.Description),
                "Description must not exceed 500 characters."));
        }
    }
}
```

### 10.4 Authorization Gates

```csharp
// File: Infrastructure/Security/EntityNameActions.cs
public static class EntityNameActions
{
    public const string Create = "entity-name:create";
    public const string Read = "entity-name:read";
    public const string Update = "entity-name:update";
    public const string Delete = "entity-name:delete";
}

// File: Endpoints/EntityNameEndpoints.cs
group.MapPost("/", CreateEntityName)
    .RequireAuthorization(EntityNameActions.Create);  // Uses custom scope

group.MapGet("/{id:guid}", GetEntityName)
    .RequireAuthorization(EntityNameActions.Read);
```

### 10.5 Naming Conventions

| Component | Convention | Example |
|-----------|-----------|---------|
| **Files** | `{EntityName}{Suffix}.cs` | `VerticalEndpoints.cs`, `VerticalService.cs`, `VerticalRequestValidator.cs` |
| **Folders** | `{Domain}/` or `{Function}/` | `Endpoints/`, `Services/`, `Models/Requests/`, `Data/Entities/` |
| **Namespaces** | `Pervaxis.Forge.Api.{Folder}` | `Pervaxis.Forge.Api.Services.VerticalService` |
| **Request DTOs** | `Create{Entity}Request`, `Update{Entity}Request` | `CreateVerticalRequest`, `UpdateVerticalRequest` |
| **Response DTOs** | `{Entity}Response`, `{Entity}SummaryResponse` | `VerticalResponse`, `VerticalSummaryResponse` |
| **Service Interface** | `I{Entity}Service` | `IVerticalService` |
| **Service Class** | `{Entity}Service` | `VerticalService` |
| **Exceptions** | `{Entity}{Issue}Exception` | `SlugConflictException`, `EntityNameConflictException` |
| **Validators** | `{Entity}RequestValidator` | `VerticalRequestValidator` |
| **Endpoints** | `{Entity}Endpoints` | `VerticalEndpoints` |
| **Database Tables** | `snake_case` | `verticals`, `entity_names` |
| **Database Columns** | `snake_case` | `slug`, `display_name`, `is_active` |

### 10.6 File/Folder Layout

```
pervaxis-forge-api/
├── src/Pervaxis.Forge.Api/
│   ├── Data/
│   │   ├── Entities/
│   │   │   ├── EntityName.cs
│   │   │   └── ...
│   │   ├── Migrations/
│   │   ├── ForgeDbContext.cs
│   │   └── ForgeDbContextDesignTimeFactory.cs
│   ├── Endpoints/
│   │   ├── EntityNameEndpoints.cs
│   │   └── ...
│   ├── Models/
│   │   ├── Requests/
│   │   │   ├── CreateEntityNameRequest.cs
│   │   │   ├── UpdateEntityNameRequest.cs
│   │   │   └── ...
│   │   ├── Responses/
│   │   │   ├── EntityNameResponse.cs
│   │   │   ├── EntityNameSummaryResponse.cs
│   │   │   └── ...
│   │   └── Configuration/
│   ├── Services/
│   │   ├── IEntityNameService.cs
│   │   ├── EntityNameService.cs
│   │   ├── EntityNameRequestValidator.cs
│   │   ├── EntityNameConflictException.cs
│   │   └── ...
│   ├── Infrastructure/
│   │   ├── Security/
│   │   ├── Middleware/
│   │   ├── Http/
│   │   └── Extensions/
│   └── Program.cs
└── tests/Pervaxis.Forge.Api.Tests/
    ├── Endpoints/
    │   └── EntityNameEndpointsTests.cs
    ├── Services/
    │   └── EntityNameServiceTests.cs
    └── ...
```

---

## 11. Gap Analysis

### 11.1 Missing Reusable Templates or Base Classes

**Gap:** 300+ lines of boilerplate per CRUD entity.

```csharp
// MISSING: Base class for CRUD services
public abstract class CrudServiceBase<TEntity, TCreateDto, TUpdateDto, TSummaryResponse>
    where TEntity : class
{
    protected readonly ForgeDbContext Db;

    protected CrudServiceBase(ForgeDbContext db) => Db = db;

    public virtual async Task<TResponse> CreateAsync(
        TCreateDto request,
        Func<TCreateDto, TEntity> mapToDomain,
        CancellationToken ct = default)
    {
        // ... validation, conflict check, save, map response ...
    }

    public virtual async Task<IReadOnlyList<TSummaryResponse>> ListAsync(
        Expression<Func<TEntity, bool>> filter,
        Func<TEntity, TSummaryResponse> mapToResponse,
        CancellationToken ct = default)
    {
        // ... query, map, return ...
    }

    // ... other CRUD methods ...
}
```

**Impact:** Agents must write full service implementation each time. Base class would reduce by 60%.

### 11.2 Missing Documentation

| Document | Status | Needed For |
|----------|--------|-----------|
| Frappe integration guide | ❌ MISSING | Phase 1 |
| Security checklist | ⚠️ Partial | Phase 3 |
| Testing quickstart | ❌ MISSING | Phase 3 |
| DTO mapping strategy | ⚠️ Implicit | Phase 2 |
| Naming conventions | ⚠️ Implicit | Phase 2 |
| Enum-based design | ❌ MISSING | Phase 2 |
| Pagination patterns | ⚠️ Not implemented | Future |
| Field-level authorization | ❌ MISSING | Future |

### 11.3 Implicit Conventions Agents Might Miss

| Convention | Where Defined | Risk |
|-----------|---------------|------|
| Slug format: `^[a-z][a-z0-9-]*$` | `VerticalRequestValidator.cs` line 24 | Agent generates wrong regex |
| Soft delete: filter `.Where(v => v.IsActive)` | `VerticalService.ListAsync()` line 91 | Agent exposes deleted records |
| Port allocation: start at 4201, retry on conflict | `VerticalService.EnrollAsync()` line 60 | Agent fails to allocate ports |
| Component prefix rules: max 5 chars, uppercase only | `NamingConvention.GetComponentPrefix()` | Agent generates invalid prefixes |
| Response mapping: `MapToResponse()` method | `VerticalService.cs` throughout | Agent forgets to map DTOs |
| CancellationToken propagation | Service signature `async Task<X> Foo(CancellationToken ct = default)` | Agent creates blocking calls |
| Validation before database: `Validate(request)` throw if failures | `VerticalService.EnrollAsync()` line 36 | Agent saves invalid data |

### 11.4 Security/Validation Risks in Generated Code

| Risk | Scenario | Mitigation |
|------|----------|-----------|
| SQL injection | Agent writes raw SQL queries | Mandate EF Core; forbid `FromSqlInterpolated` without review |
| Secrets logged | Agent logs request/response body | Document sensitive fields; provide logging helper |
| Authorization bypass | Agent forgets `.RequireAuthorization()` | Linter rule; PR gate checks every endpoint |
| Cross-tenant data leak | Agent filters by user instead of tenant | Provide base filter; test cross-tenant scenarios |
| Mass update without identity check | Agent updates all rows | Mandate ID-based WHERE clause; test with integration tests |

---

## 12. Recommendations & Roadmap

### 12.1 Phase 1: Frappe Integration Foundation (1 day, 8 hours)

**Objective:** 50 → 70/100 readiness. Agents can generate endpoints that call Frappe.

**Deliverables:**

1. **IFrappeDocTypeRepository abstraction**
   - Define contract for CRUD operations (Create, Get, List, Update, Delete)
   - HttpClient wrapper for HTTP calls
   - Error translation layer

2. **FrappeHttpClient implementation**
   - Base address: `{Frappe:BaseUrl}/api/resource/`
   - Authentication: API key or session
   - Correlation ID propagation
   - Error handling (4xx/5xx → custom exceptions)

3. **DocType mapping convention**
   - Entity ↔ Frappe DocType field mapping
   - `MapToFrappe()` and `MapFromFrappe()` patterns

4. **Program.cs registration**
   ```csharp
   builder.Services.AddHttpClient<IFrappeDocTypeRepository, FrappeHttpClient>(...)
       .AddHttpMessageHandler<FrappeAuthHandler>()
       .AddHttpMessageHandler<CorrelationIdHandler>();
   ```

**Effort:** 8 hours
- 2h: HTTP client and authentication
- 2h: Error translation
- 2h: DTO mapping patterns
- 2h: Documentation and examples

**Verification:**
- FrappeHttpClient unit tests: Create, Get, List, Update, Delete
- Error cases: 400, 401, 403, 404, 500 → custom exceptions
- Correlation ID propagated to Frappe logs

**Success Criteria:**
```csharp
var customer = await frappeRepository.CreateAsync("Customer", new {
    customer_name = "ACME Corp",
    email = "contact@acme.com"
});
// Result: Document created in Frappe; response includes name (ID)
```

**Result:** 70/100 readiness.

### 12.2 Phase 2: Reusable CRUD Templates (1 day, 8 hours)

**Objective:** 70 → 85/100 readiness. Agents copy-paste templates with 95% less customization.

**Deliverables:**

1. **Base service classes**
   - `CrudServiceBase<TEntity, TCreateDto, TUpdateDto, TResponse>`
   - Default implementations of Create, Get, List, Update, Delete
   - Override points for business logic

2. **Template documentation (docs/AGENT_SCAFFOLDS/)**
   - `CRUD_ENDPOINT_TEMPLATE.md` - Full endpoint group with all 5 operations
   - `CRUD_SERVICE_TEMPLATE.md` - Service with Frappe calls
   - `CRUD_DTO_TEMPLATE.md` - Request/response DTOs
   - `CRUD_VALIDATOR_TEMPLATE.md` - FluentValidation setup
   - `CRUD_TEST_TEMPLATE.md` - Unit + integration test structure
   - `CRUD_ENTITY_TEMPLATE.md` - EF Core entity with migrations

3. **Naming conventions document**
   - Files, folders, namespaces
   - Database tables and columns
   - Request/response shapes
   - Custom exceptions

4. **Enum-based feature flags pattern**
   - How to structure optional features (Auth, Resilience, etc.)
   - Validation of enum combinations

**Effort:** 8 hours
- 3h: Base classes and abstractions
- 3h: Template documentation (copy-paste ready)
- 2h: Examples and walkthroughs

**Verification:**
- Agent generates a simple 2-field entity CRUD
- Result compiles; all tests pass
- Code matches templates line-for-line
- Frappe integration works (mocked in unit tests, real in integration)

**Success Criteria:**
```bash
# Given: template files in docs/AGENT_SCAFFOLDS/
# When: agent copies CRUD_*.md templates
# Then: replace {Entity} with actual name
# And: 90% of code is correct on first generation
# And: 2-3 reviewer comments max (not 10+)
```

**Result:** 85/100 readiness.

### 12.3 Phase 3: Documentation & Standards (1 day, 4 hours)

**Objective:** 85 → 95/100 readiness. Agents understand implicit conventions.

**Deliverables:**

1. **Frappe integration guide (docs/FRAPPE_INTEGRATION_GUIDE.md)**
   - Multi-tenant/multi-site strategy
   - Tenant routing (site ID in request context)
   - Frappe field mapping (Customer → CoreCustomer, etc.)
   - Error scenarios (DocType not found, permission denied, validation failed)
   - Retry logic and idempotency

2. **Security checklist (docs/BFF_SECURITY_CHECKLIST.md)**
   - Input validation on every endpoint
   - SQL injection prevention (EF Core only)
   - Authorization on every resource-level operation
   - Cross-tenant data isolation tests
   - Secrets management (never log API keys)

3. **Testing quickstart (docs/BFF_TESTING_QUICKSTART.md)**
   - Unit test setup (xUnit, Moq)
   - Integration test setup (PostgreSQL or testcontainers)
   - Mocking Frappe responses
   - Authorization testing patterns
   - Database seeding/cleanup

4. **Implicit conventions guide (docs/BFF_CONVENTIONS.md)**
   - Soft delete pattern
   - Response mapping strategy
   - CancellationToken propagation
   - Slug format and validation
   - Port allocation retry logic

5. **Code examples per entity type**
   - Simple entity: 2-3 fields, no relationships
   - Entity with relationships: foreign keys, includes
   - Entity with validations: regex, range checks
   - Entity with Frappe integration: DocType mapping, error handling

**Effort:** 4 hours
- 2h: Frappe integration + security guides
- 1h: Testing quickstart
- 1h: Conventions + examples

**Verification:**
- Guides answer top 10 agent questions
- Code examples compile and pass tests
- New developer (without Forge history) can generate CRUD with 0 reviewer comments

**Success Criteria:**
```bash
# Given: developer new to Forge
# When: developer reads BFF_ASSESSMENT_SUMMARY.md + CRUD_STANDARD.md
# And: copies templates from docs/AGENT_SCAFFOLDS/
# Then: generates 2-field CRUD entity in <30 minutes
# And: code compiles; 100% of tests pass
# And: PR review 0 findings
```

**Result:** 95/100 readiness.

### 12.2 Timeline to 95% Agent Readiness

| Phase | Duration | Start | End | Effort | Readiness |
|-------|----------|-------|-----|--------|-----------|
| Phase 1 | 1 day | Week Jan 15 | Wed Jan 17 | 8h | 70/100 |
| Phase 2 | 1 day | Thu Jan 18 | Fri Jan 19 | 8h | 85/100 |
| Phase 3 | 1 day | Mon Jan 22 | Tue Jan 23 | 4h | 95/100 |
| **Total** | **3 days** | **Week of Jan 15** | **Week of Jan 22** | **20h** | **95/100** |

**Resource:** 1 senior backend engineer full-time

**Blockers:** None identified.

### 12.3 Success Criteria

**Phase 1 (Frappe Foundation):**
- ✅ FrappeHttpClient unit tests pass
- ✅ Error translation covers 400, 401, 403, 404, 500
- ✅ Create a Frappe DocType record via BFF
- ✅ Documentation explains multi-site strategy

**Phase 2 (Templates):**
- ✅ Copy-paste templates → compiling code
- ✅ Agent generates simple 2-field entity
- ✅ All generated tests pass
- ✅ Frappe integration works (mocked + real)

**Phase 3 (Documentation):**
- ✅ New developer generates CRUD in <30 min
- ✅ Zero security violations in generated code
- ✅ Code matches checklist
- ✅ PR review: 0 findings

---

## Appendix: Scoring Methodology

**100 = Complete, production-ready, well-documented**
**70-99 = Mostly ready, minor gaps**
**50-69 = Functional but incomplete**
**30-49 = Significant gaps**
**0-29 = Missing or broken**

**Category Scoring:**

| Category | Criteria |
|----------|----------|
| **Architecture** | Patterns exist, codebase follows consistently, easy to extend |
| **Security** | Authorization gates present, tenant isolation enforced, secrets managed |
| **Validation** | Multi-layer validation, error handling, custom exceptions |
| **Testing** | Tests exist, coverage >80%, patterns clear, CI/CD passing |
| **Documentation** | Implicit conventions documented, examples provided, guides comprehensive |
| **Frappe** | HTTP client, error translation, multi-tenant support, audit trail |
| **Agent Readiness** | % of CRUD agents can safely generate without manual intervention |

---

**End of Document**
