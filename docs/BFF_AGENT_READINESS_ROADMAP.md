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

# BFF Agent Readiness Roadmap

**Purpose:** Implementation plan to reach 95/100 agent readiness for CRUD generation
**Current State:** 70/100 (architecture solid, Frappe integration missing)
**Target State:** 95/100 (agents generate production-ready endpoints with <5% manual review)
**Timeline:** 2–3 weeks (10–15 days development)

---

## 1. Executive Summary

### Current Readiness

| Component | Score | Status |
|-----------|-------|--------|
| BFF Architecture | 85/100 | Solid patterns, production-ready |
| Security & Authorization | 78/100 | Strong, but implicit conventions |
| Data Validation | 82/100 | Comprehensive, well-structured |
| Testing Strategy | 45/100 | Patterns exist, tests not written |
| Documentation | 55/100 | Missing Frappe integration guide |
| **Overall** | **70/100** | **Can generate 70% of CRUD safely** |

### Target Timeline

```
Week 1 (Jan 15–19)
├─ Phase 1 (Mon–Wed): Frappe Foundation
│   └─ Agents 50 → 70/100: Can generate Frappe-aware endpoints
├─ Phase 2 (Thu–Fri): Reusable Templates
│   └─ Agents 70 → 85/100: Copy-paste templates, 95% less customization
│
Week 2 (Jan 22–26)
├─ Phase 3 (Mon–Tue): Documentation & Standards
│   └─ Agents 85 → 95/100: Understand implicit conventions
├─ Verification & Handoff (Wed–Fri)
└─ Deploy to production
```

**Total Effort:** 20 hours (1 senior backend engineer, full-time)

---

## 2. Agent Readiness Assessment

### 2.1 What Agents CAN Generate (70% confident)

✅ **Request/Response DTOs**
- Record + required pattern
- Validation attributes
- Mapping strategies

✅ **Minimal API Endpoints**
- Group routing
- Status codes
- Authorization gates
- OpenAPI metadata

✅ **Service Layer**
- Interface + implementation
- Constructor injection
- Async/await patterns
- Custom exceptions

✅ **Data Layer (EF Core)**
- LINQ queries
- Soft delete conventions
- Unique constraints
- Pagination

✅ **Validation**
- Custom validators
- Regex patterns
- Business rule checks

### 2.2 What Agents STRUGGLE WITH (30% confident)

❌ **Frappe Integration (100% blocking)**
- No library or HTTP client abstraction
- No documentation on Frappe API contracts
- No error translation examples
- No site/tenant routing

❌ **Implicit Conventions**
- Port allocation algorithm (Vertical example only)
- Slug conflict retry logic
- Enum-based feature flags
- Component prefix naming rules

❌ **Complex Scenarios**
- Multi-tenant isolation (future feature)
- Field-level authorization
- Circular entity dependencies
- Background job queuing

❌ **Testing Infrastructure**
- Setting up test database
- Mocking complex scenarios
- Authorization testing patterns

### 2.3 Blocking Issues (Must Resolve Before Agents Can Generate Full CRUD)

| Issue | Severity | Current | Impact | Solution |
|-------|----------|---------|--------|----------|
| No Frappe HTTP client | 🔴 CRITICAL | Missing | Agents can't call Frappe | Build in Phase 1 (8h) |
| No base CRUD service classes | 🟠 HIGH | Missing | Agents repeat 300+ LOC | Extract base class (3h) |
| No CRUD endpoint templates | 🟠 HIGH | Missing | Agents infer from 1 example | Create templates (3h) |
| Missing Frappe integration docs | 🟠 HIGH | Implicit | Agents don't understand site routing | Write guide (2h) |
| No idempotency keys | 🟡 MEDIUM | Not implemented | Generated endpoints not safe for retries | Phase 3 add-on (4h) |
| Test infrastructure TODO | 🟡 MEDIUM | Incomplete | Agents write 0% of tests | Provide test harness (4h) |

---

## 3. Three-Phase Roadmap

### Phase 1: Frappe Integration Foundation (1 day, 8 hours)

**Objective:** Agents can generate endpoints that call Frappe. Readiness: 50 → 70/100

#### 1.1 Deliverables

**1. IFrappeDocTypeRepository abstraction** (2h)

Create interface defining CRUD operations on Frappe DocTypes:

```csharp
// Infrastructure/Frappe/IFrappeDocTypeRepository.cs
public interface IFrappeDocTypeRepository
{
    Task<JObject> CreateAsync(
        string docTypeName,
        JObject fields,
        CancellationToken ct = default);

    Task<JObject> GetAsync(
        string docTypeName,
        string name,
        CancellationToken ct = default);

    Task<IReadOnlyList<JObject>> ListAsync(
        string docTypeName,
        Dictionary<string, object> filters,
        int pageSize,
        int offset,
        CancellationToken ct = default);

    Task<JObject> UpdateAsync(
        string docTypeName,
        string name,
        JObject fields,
        CancellationToken ct = default);

    Task DeleteAsync(
        string docTypeName,
        string name,
        CancellationToken ct = default);
}
```

**2. FrappeHttpClient implementation** (2h)

```csharp
// Infrastructure/Frappe/FrappeHttpClient.cs
public sealed class FrappeHttpClient(
    HttpClient httpClient,
    ILogger<FrappeHttpClient> logger) : IFrappeDocTypeRepository
{
    public async Task<JObject> CreateAsync(
        string docTypeName,
        JObject fields,
        CancellationToken ct = default)
    {
        var response = await httpClient.PostAsJsonAsync(docTypeName, fields, cancellationToken: ct);
        
        if (!response.IsSuccessStatusCode)
            throw await FrappeErrorHandler.ThrowAsync(response, ct);

        var content = await response.Content.ReadAsStringAsync(ct);
        return JObject.Parse(content);
    }
    
    // ... other CRUD methods ...
}
```

**3. FrappeErrorHandler with error translation** (2h)

```csharp
// Infrastructure/Frappe/FrappeErrorHandler.cs
public static class FrappeErrorHandler
{
    public static async Task ThrowAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        var content = await response.Content.ReadAsStringAsync(ct);
        var error = JObject.Parse(content);

        throw error["exc_type"]?.ToString() switch
        {
            "ValidationError" =>
                new FrappeValidationException(error["message"]?.ToString() ?? "Validation error"),

            "DoesNotExistError" =>
                new EntityNotFoundException(typeof(object), "frappe-document"),

            "PermissionError" =>
                new UnauthorizedAccessException("Frappe permission denied"),

            _ => new HttpRequestException($"Frappe error: {error["message"]}")
        };
    }
}

public class FrappeValidationException(string message) : Exception(message);
```

**4. Program.cs registration** (1h)

```csharp
// Program.cs
builder.Services.AddHttpClient<IFrappeDocTypeRepository, FrappeHttpClient>(client =>
{
    var frappeBaseUrl = builder.Configuration["Frappe:BaseUrl"];
    client.BaseAddress = new Uri($"{frappeBaseUrl.TrimEnd('/')}/api/resource/");
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddHttpMessageHandler<FrappeAuthHandler>()      // Frappe API key auth
.AddHttpMessageHandler<CorrelationIdHandler>();  // Propagate correlation ID
```

**5. Documentation: Frappe Integration Basics** (1h)

File: `docs/FRAPPE_INTEGRATION_BASICS.md` (3 KB)

```markdown
# Frappe Integration Basics

## HTTP Client Pattern

All CRUD operations on Frappe DocTypes go through `IFrappeDocTypeRepository`:

```csharp
// Inject
public class CoreCustomerService(
    IFrappeDocTypeRepository frappeRepository) : ICoreCustomerService { }

// Use
var customer = await frappeRepository.GetAsync("Customer", "CUST-001", ct);
var customers = await frappeRepository.ListAsync("Customer", new { disabled = 0 }, 20, 0, ct);

// Error handling
try {
    await frappeRepository.CreateAsync("Customer", new JObject { ... }, ct);
}
catch (FrappeValidationException ex) {
    throw new ValidationException(new[] { new ValidationFailure("frappe", ex.Message) });
}
```

## Frappe Field → Forge Property Mapping

| Frappe Field | C# Property | Type | Note |
|--------------|-----------|------|------|
| `name` | `Id` | string | Document ID |
| `customer_name` | `Name` | string | Display name |
| `email_id` | `Email` | string | Email |
| `disabled` | `Disabled` | bool | Soft delete |

## Multi-Tenant/Multi-Site Strategy

Each Forge vertical maps to one Frappe site:

- Vertical A → `site1.erp.example.com`
- Vertical B → `site2.erp.example.com`

Pass site URL when creating repository client per vertical.
```

#### 1.2 Verification

- [ ] FrappeHttpClient compiles without errors
- [ ] Unit tests for FrappeHttpClient: Create, Get, List, Update, Delete
- [ ] Error scenarios tested: 400 (validation), 404 (not found), 500 (server error)
- [ ] CorrelationId propagated to Frappe logs
- [ ] Service can inject and use repository
- [ ] Integration test: Create a Frappe DocType record via BFF

**Test commands:**

```bash
cd pervaxis-forge-api
dotnet test tests/Pervaxis.Forge.Api.Tests/Infrastructure/Frappe/ --filter "Category!=Integration"
```

**Expected result:** All Frappe infrastructure tests pass. 100% coverage of HTTP client.

#### 1.3 Timeline

| Task | Duration |
|------|----------|
| IFrappeDocTypeRepository interface | 30 min |
| FrappeHttpClient implementation | 1.5h |
| Error handling + exceptions | 1.5h |
| Program.cs registration | 1h |
| Unit tests (FrappeHttpClient CRUD) | 1.5h |
| Integration test (real Frappe mock) | 1.5h |
| Documentation | 1h |
| **Total** | **8 hours** |

#### 1.4 Success Criteria

✅ **Mandatory:**
- FrappeHttpClient unit tests pass (all CRUD operations)
- Error translation covers 400, 401, 403, 404, 500
- CorrelationId in every Frappe API call
- Service can inject repository and call methods

✅ **Nice to have:**
- Frappe API key rotation support
- Retry logic for transient errors (502, 503)

**Readiness Impact:** Agents now understand how Frappe calls work. Can generate endpoints with Frappe integration. Score: 70/100.

---

### Phase 2: Reusable CRUD Templates (1 day, 8 hours)

**Objective:** Agents copy-paste templates with 95% less customization. Readiness: 70 → 85/100

#### 2.1 Deliverables

**1. Base CRUD Service Classes** (3h)

```csharp
// Services/CrudServiceBase.cs (new file)
public abstract class CrudServiceBase<TEntity, TCreateDto, TUpdateDto, TResponse>
    where TEntity : class
    where TCreateDto : class
    where TUpdateDto : class
    where TResponse : class
{
    protected readonly ForgeDbContext Db;
    protected readonly ILogger Logger;

    protected CrudServiceBase(ForgeDbContext db, ILogger logger)
    {
        Db = db;
        Logger = logger;
    }

    protected abstract Task<TResponse> CreateInternalAsync(
        TCreateDto request,
        CancellationToken ct);

    protected abstract Task<TResponse> GetInternalAsync(
        string id,
        CancellationToken ct);

    protected abstract Task<IReadOnlyList<TResponse>> ListInternalAsync(
        CancellationToken ct);

    protected abstract Task<TResponse> UpdateInternalAsync(
        string id,
        TUpdateDto request,
        CancellationToken ct);

    protected abstract Task DeleteInternalAsync(
        string id,
        CancellationToken ct);

    public virtual Task<TResponse> CreateAsync(
        TCreateDto request,
        CancellationToken ct = default)
        => CreateInternalAsync(request, ct);

    public virtual Task<TResponse> GetAsync(
        string id,
        CancellationToken ct = default)
        => GetInternalAsync(id, ct);

    public virtual Task<IReadOnlyList<TResponse>> ListAsync(
        CancellationToken ct = default)
        => ListInternalAsync(ct);

    public virtual Task<TResponse> UpdateAsync(
        string id,
        TUpdateDto request,
        CancellationToken ct = default)
        => UpdateInternalAsync(id, request, ct);

    public virtual Task DeleteAsync(
        string id,
        CancellationToken ct = default)
        => DeleteInternalAsync(id, ct);
}
```

**Usage:**

```csharp
public class CoreCustomerService(
    ForgeDbContext db,
    IFrappeDocTypeRepository frappeRepository,
    ILogger<CoreCustomerService> logger)
    : CrudServiceBase<CoreCustomer, CreateCoreCustomerRequest, UpdateCoreCustomerRequest, CoreCustomerResponse>
{
    private readonly IFrappeDocTypeRepository _frappeRepository = frappeRepository;

    protected override async Task<CoreCustomerResponse> CreateInternalAsync(
        CreateCoreCustomerRequest request,
        CancellationToken ct)
    {
        // Validation
        var failures = CoreCustomerRequestValidator.Validate(request);
        if (failures.Count > 0) throw new ValidationException(failures);

        // Create in Frappe
        var frappeRecord = await _frappeRepository.CreateAsync("Customer", new JObject
        {
            ["customer_name"] = request.Name,
            ["email_id"] = request.Email,
            ["customer_type"] = request.Type
        }, ct);

        // ... rest of logic ...
    }

    // ... override other abstract methods ...
}
```

**Benefits:**
- Agents inherit from base class, override abstract methods only
- Boilerplate (logging, error handling) in base class
- 60% reduction in service LOC per entity

**2. Template Files in docs/AGENT_SCAFFOLDS/** (3h)

Each template is copy-paste-ready with `{EntityName}` placeholders.

**CRUD_ENDPOINT_TEMPLATE.md** (1 KB)

```markdown
# CRUD Endpoints Template

Copy this file and replace `{EntityName}` with your entity name.

## Setup

```csharp
// Endpoints/{EntityName}Endpoints.cs
internal static class {EntityName}Endpoints
{
    internal static IEndpointRouteBuilder Map{EntityName}Endpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/{entity-names}")
            .WithTags("{EntityNames}")
            .RequireAuthorization();

        // ... full implementation here (copy from VerticalEndpoints.cs) ...
    }

    static async Task<IResult> Create{EntityName}(
        Create{EntityName}Request request,
        I{EntityName}Service service,
        CancellationToken ct)
    {
        var response = await service.CreateAsync(request, ct);
        return Results.Created($"/api/v1/{entity-names}/{response.Id}", response);
    }

    // ... other handlers (List, Get, Update, Delete) ...
}
```
```

**CRUD_SERVICE_TEMPLATE.md** (1 KB)

```csharp
// Services/{EntityName}Service.cs
public sealed class {EntityName}Service(
    ForgeDbContext db,
    IFrappeDocTypeRepository frappeRepository,
    ILogger<{EntityName}Service> logger)
    : CrudServiceBase<{EntityName}, Create{EntityName}Request, Update{EntityName}Request, {EntityName}Response>
{
    private readonly IFrappeDocTypeRepository _frappeRepository = frappeRepository;

    protected override async Task<{EntityName}Response> CreateInternalAsync(
        Create{EntityName}Request request,
        CancellationToken ct)
    {
        // Validation
        var failures = {EntityName}RequestValidator.Validate(request);
        if (failures.Count > 0) throw new ValidationException(failures);

        // Create in Frappe
        var frappeRecord = await _frappeRepository.CreateAsync("{FrappeDocType}", new JObject
        {
            ["{frappe_field_1}"] = request.{PropertyName1},
            ["{frappe_field_2}"] = request.{PropertyName2}
        }, ct);

        // Create in Forge
        var entity = new {EntityName}
        {
            Id = frappeRecord["name"]?.ToString() ?? Guid.NewGuid().ToString(),
            {PropertyName1} = request.{PropertyName1},
            {PropertyName2} = request.{PropertyName2},
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.{EntityNamePlural}.Add(entity);
        await db.SaveChangesAsync(ct);

        Logger.LogInformation("Created {EntityName} {Id}", entity.Id);

        return MapToResponse(entity);
    }

    protected override async Task<{EntityName}Response> GetInternalAsync(
        string id,
        CancellationToken ct)
    {
        var entity = await db.{EntityNamePlural}
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id && !e.Disabled, ct)
            ?? throw new EntityNotFoundException(typeof({EntityName}), id);

        return MapToResponse(entity);
    }

    protected override async Task<IReadOnlyList<{EntityName}Response>> ListInternalAsync(
        CancellationToken ct)
    {
        var entities = await db.{EntityNamePlural}
            .AsNoTracking()
            .Where(e => !e.Disabled)
            .OrderBy(e => e.{PrimaryOrderByField})
            .ToListAsync(ct);

        return entities.Select(MapToResponse).ToList();
    }

    protected override async Task<{EntityName}Response> UpdateInternalAsync(
        string id,
        Update{EntityName}Request request,
        CancellationToken ct)
    {
        var entity = await db.{EntityNamePlural}
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new EntityNotFoundException(typeof({EntityName}), id);

        // Update in Frappe
        await _frappeRepository.UpdateAsync("{FrappeDocType}", entity.Id, new JObject
        {
            ["{frappe_field_1}"] = request.{PropertyName1},
            ["{frappe_field_2}"] = request.{PropertyName2}
        }, ct);

        // Update locally
        entity.{PropertyName1} = request.{PropertyName1};
        entity.{PropertyName2} = request.{PropertyName2};
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        db.{EntityNamePlural}.Update(entity);
        await db.SaveChangesAsync(ct);

        Logger.LogInformation("Updated {EntityName} {Id}", entity.Id);

        return MapToResponse(entity);
    }

    protected override async Task DeleteInternalAsync(
        string id,
        CancellationToken ct)
    {
        var entity = await db.{EntityNamePlural}
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new EntityNotFoundException(typeof({EntityName}), id);

        entity.Disabled = true;
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        db.{EntityNamePlural}.Update(entity);
        await db.SaveChangesAsync(ct);

        Logger.LogInformation("Deleted {EntityName} {Id}", entity.Id);
    }

    private static {EntityName}Response MapToResponse({EntityName} entity)
        => new()
        {
            Id = entity.Id,
            {PropertyName1} = entity.{PropertyName1},
            {PropertyName2} = entity.{PropertyName2},
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
}
```

**Plus 4 more templates:**
- CRUD_DTO_TEMPLATE.md (request/response DTOs)
- CRUD_VALIDATOR_TEMPLATE.md (FluentValidation setup)
- CRUD_TEST_TEMPLATE.md (unit + integration tests)
- CRUD_ENTITY_TEMPLATE.md (EF Core entity + migrations)

**3. Naming Conventions Document** (2h)

File: `docs/BFF_NAMING_CONVENTIONS.md` (2 KB)

```markdown
# Naming Conventions

## Files

| Component | File Name | Folder |
|-----------|-----------|--------|
| Entity | `{EntityName}.cs` | `Data/Entities/` |
| Request DTO | `Create{EntityName}Request.cs` | `Models/Requests/` |
| Response DTO | `{EntityName}Response.cs` | `Models/Responses/` |
| Service Interface | `I{EntityName}Service.cs` | `Services/` |
| Service Impl | `{EntityName}Service.cs` | `Services/` |
| Endpoints | `{EntityName}Endpoints.cs` | `Endpoints/` |
| Validator | `{EntityName}RequestValidator.cs` | `Services/` |
| Exception | `{EntityName}{Issue}Exception.cs` | `Services/` |

## Database

| Concept | Convention | Example |
|---------|-----------|---------|
| Table | `snake_case` | `core_customers` |
| Column | `snake_case` | `customer_name` |
| Primary Key | `id` | UUID |
| Timestamps | `created_at`, `updated_at` | Auto-set |
| Soft Delete | `disabled` | BOOLEAN DEFAULT FALSE |

## URLs

| Operation | Pattern | Example |
|-----------|---------|---------|
| List | `GET /api/v1/{entity-names}` | GET /api/v1/core-customers |
| Get | `GET /api/v1/{entity-names}/{id}` | GET /api/v1/core-customers/cus-001 |
| Create | `POST /api/v1/{entity-names}` | POST /api/v1/core-customers |
| Update | `PUT /api/v1/{entity-names}/{id}` | PUT /api/v1/core-customers/cus-001 |
| Delete | `DELETE /api/v1/{entity-names}/{id}` | DELETE /api/v1/core-customers/cus-001 |
```

**4. Example Entity Implementation** (2h)

File: `docs/AGENT_SCAFFOLDS/EXAMPLE_CoreCustomer.cs`

```csharp
// Complete example with Frappe integration
// Agents copy this, rename {EntityName} → CoreCustomer, adjust fields
```

#### 2.2 Verification

- [ ] Base service classes compile without errors
- [ ] Templates are 100% copy-paste ready (no missing code)
- [ ] Example entity generates a full CRUD suite in <10 min
- [ ] Generated code compiles
- [ ] Generated tests pass
- [ ] PR review finds <5 items (mostly style/naming)

**Test:** Agent (or human) uses templates to generate a simple 2-field entity CRUD in 15 minutes.

#### 2.3 Timeline

| Task | Duration |
|------|----------|
| Base service classes | 2h |
| Endpoint template | 1.5h |
| Service template | 1h |
| DTO + Validator + Test templates | 1.5h |
| Naming conventions guide | 1h |
| Example entity implementation | 1h |
| **Total** | **8 hours** |

#### 2.4 Success Criteria

✅ **Mandatory:**
- Templates are 100% copy-paste ready
- Replacement of `{EntityName}` → actual name works for all templates
- Generated code compiles
- All generated tests pass
- No manual code additions needed

✅ **Score Impact:** Agents now have templates. 90% of boilerplate is reusable. 85/100 readiness.

---

### Phase 3: Documentation & Standards (1 day, 4 hours)

**Objective:** Agents understand implicit conventions. Readiness: 85 → 95/100

#### 3.1 Deliverables

**1. Frappe Integration Guide** (2h)

File: `docs/FRAPPE_INTEGRATION_GUIDE.md` (3 KB)

```markdown
# Frappe Integration Guide for Agents

## Multi-Tenant Strategy

Forge Verticals 1:1 map to Frappe Sites:

```
Vertical "acme"      → Frappe site "acme.erp.example.com"
Vertical "beta"      → Frappe site "beta.erp.example.com"
```

Each vertical stores its Frappe site URL in the database:

```csharp
public class Vertical
{
    public string FrappeSiteUrl { get; set; }  // e.g., "https://acme.erp.example.com"
}
```

## Field Mapping: Frappe → Forge

When calling Frappe, map Forge request fields to Frappe DocType fields:

| Frappe DocType (Customer) | Forge Property | C# Field | Type |
|---------------------------|----------------|----------|------|
| `name` | Document ID | `Id` | string |
| `customer_name` | Display name | `Name` | string |
| `email_id` | Email | `Email` | string |
| `customer_type` | Type | `Type` | string (Individual/Corporate) |
| `disabled` | Soft delete | `Disabled` | int (0 or 1) |

## Example: Create a Customer

```csharp
var frappeRecord = await _frappeRepository.CreateAsync("Customer", new JObject
{
    ["customer_name"] = request.Name,
    ["email_id"] = request.Email,
    ["customer_type"] = request.Type,
    ["disabled"] = 0
}, ct);

var id = frappeRecord["name"]?.ToString();  // Extract ID from Frappe response
```

## Error Handling

If Frappe returns a validation error, convert to Forge ValidationException:

```csharp
try
{
    await _frappeRepository.CreateAsync("Customer", fields, ct);
}
catch (FrappeValidationException ex)
{
    throw new ValidationException(new[] {
        new ValidationFailure("frappe", ex.Message)
    });
}
```

## List with Filters

Frappe ListFilters are passed as Dictionary<string, object>:

```csharp
var filters = new Dictionary<string, object>
{
    { "disabled", 0 },
    { "customer_type", "Individual" }
};

var records = await _frappeRepository.ListAsync(
    "Customer",
    filters,
    pageSize: 20,
    offset: 0,
    ct);
```
```

**2. Security Checklist** (1h)

File: `docs/BFF_SECURITY_CHECKLIST.md` (2 KB)

```markdown
# Security Checklist for Generated CRUD Endpoints

Use this checklist for every endpoint you generate:

## Input Validation
- [ ] Request DTO defined (not JObject or dynamic)
- [ ] Validator class exists (`CoreCustomerRequestValidator.cs`)
- [ ] Validation happens before DB: `if (failures.Count > 0) throw new ValidationException(failures);`
- [ ] Regex patterns are compiled and accurate
- [ ] Length limits enforced (e.g., max 255 chars)
- [ ] Required fields checked (never assume presence)
- [ ] Enum values validated (only specific values allowed)

## SQL Injection Prevention
- [ ] All queries use EF Core (no raw SQL)
- [ ] No string interpolation: `.Where(c => c.Name == name)` ✓
- [ ] No: `FromSqlRaw($"SELECT * FROM ... WHERE name = '{name}'")`

## Authorization
- [ ] Every endpoint has `.RequireAuthorization(scope)`
- [ ] Read endpoints require `forge.read`
- [ ] Write endpoints require `forge.admin`
- [ ] No bypass for authenticated users (must check scopes)

## Cross-Tenant Isolation
- [ ] Vertical slug in URL path (not query param or header)
- [ ] Service queries always filter by vertical: `.Where(e => e.VerticalId == verticalId)`
- [ ] Never trust JWT tenant claim; verify via URL and database

## Secrets & Logging
- [ ] API keys, passwords never logged
- [ ] Request/response bodies not logged (may contain sensitive data)
- [ ] Error messages don't reveal internal paths or database details

## Example: Review This Endpoint

Does this pass the security checklist?

```csharp
[HttpDelete("/api/v1/customers/{id}")]
public async Task<IActionResult> DeleteCustomer(string id)
{
    var customer = await db.Customers.FindAsync(id);  // ❌ No vertical filter!
    if (customer == null) return NotFound();
    
    db.Customers.Remove(customer);
    await db.SaveChangesAsync();
    
    _logger.LogInformation($"Deleted customer: {customer.Email}");  // ❌ Logs email!
    
    return NoContent();
}
```

**Issues:**
1. No vertical boundary check → cross-tenant data leak
2. Email logged → sensitive data in logs
3. No authorization check (agent could delete anyone's customer)

**Corrected:**

```csharp
group.MapDelete("/{id}", DeleteCustomer)
    .RequireAuthorization("forge.admin");

static async Task<IResult> DeleteCustomer(
    string verticalSlug,
    string id,
    ICustomerService service,
    CancellationToken ct)
{
    await service.DeleteAsync(verticalSlug, id, ct);  // Service enforces vertical boundary
    return Results.NoContent();
}

// In service:
public async Task DeleteAsync(string verticalSlug, string id, CancellationToken ct)
{
    var vertical = await db.Verticals.FirstOrDefaultAsync(v => v.Slug == verticalSlug);
    var customer = await db.Customers
        .Where(c => c.VerticalId == vertical.Id && c.Id == id)  // ✓ Filtered by vertical
        .FirstOrDefaultAsync(ct)
        ?? throw new EntityNotFoundException(typeof(Customer), id);

    customer.Disabled = true;
    db.Customers.Update(customer);
    await db.SaveChangesAsync(ct);

    _logger.LogInformation("Deleted customer {CustomerId} in vertical {VerticalSlug}",
        id, verticalSlug);  // ✓ No sensitive data
}
```
```

**3. Testing Quickstart** (1h)

File: `docs/BFF_TESTING_QUICKSTART.md` (2 KB)

```markdown
# Testing Quickstart for Generated Endpoints

## Unit Test Template

```csharp
[TestFixture]
public class CoreCustomerServiceTests
{
    private Mock<ForgeDbContext> _mockDb;
    private Mock<IFrappeDocTypeRepository> _mockFrappe;
    private CoreCustomerService _service;

    [SetUp]
    public void Setup()
    {
        _mockDb = new Mock<ForgeDbContext>();
        _mockFrappe = new Mock<IFrappeDocTypeRepository>();
        _service = new CoreCustomerService(_mockDb.Object, _mockFrappe.Object, Mock.Of<ILogger<CoreCustomerService>>());
    }

    [Test]
    public async Task CreateAsync_WithValidRequest_ReturnsCreatedCustomer()
    {
        // Arrange
        var request = new CreateCoreCustomerRequest { Name = "Test", Email = "test@test.com", Type = "Corporate" };
        _mockFrappe.Setup(f => f.CreateAsync("Customer", It.IsAny<JObject>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new JObject { ["name"] = "cus-001" });

        // Act
        var response = await _service.CreateAsync(request, CancellationToken.None);

        // Assert
        Assert.That(response.Name, Is.EqualTo("Test"));
    }

    [Test]
    public void CreateAsync_WithInvalidEmail_ThrowsValidationException()
    {
        // Arrange
        var request = new CreateCoreCustomerRequest { Name = "Test", Email = "invalid", Type = "Corporate" };

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(request, CancellationToken.None));
    }
}
```

## Running Tests

```bash
dotnet test tests/Pervaxis.Forge.Api.Tests/ \
  --filter "Category!=Integration"
```

## Coverage Gates

- [ ] ≥80% line coverage per service
- [ ] All exception paths tested (happy + error cases)
- [ ] Authorization tests (happy + unauthorized cases)
- [ ] Cross-tenant isolation verified
```

**4. Conventions & Implicit Rules** (Optional bonus content)

File: `docs/BFF_IMPLICIT_CONVENTIONS.md` (1 KB)

```markdown
# Implicit Conventions Agents Must Know

## Soft Delete Pattern

Always filter `.Where(e => !e.Disabled)` in List and Get:

```csharp
// Good ✓
var customers = await db.CoreCustomers
    .Where(c => !c.Disabled)
    .ToListAsync(ct);

// Bad ✗
var customers = await db.CoreCustomers.ToListAsync(ct);  // Returns deleted records
```

## Response Mapping

Always create a `MapToResponse()` method:

```csharp
private static CoreCustomerResponse MapToResponse(CoreCustomer entity)
    => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        // ...
    };
```

Don't do this:

```csharp
return new CoreCustomerResponse
{
    Id = entity.Id,
    Name = entity.Name,  // 100 LOC → error-prone
};
```

## CancellationToken Propagation

Pass `ct` to every async call:

```csharp
public async Task<X> GetAsync(string id, CancellationToken ct = default)
{
    var entity = await db.Entities
        .FirstOrDefaultAsync(e => e.Id == id, ct);  // ✓ Pass ct
    return MapToResponse(entity);
}
```

## Enum Validation

For enum-like strings, validate values:

```csharp
var isValidType = request.Type is "Individual" or "Corporate";
if (!isValidType)
    failures.Add(new ValidationFailure("Type", "Must be 'Individual' or 'Corporate'"));
```
```

#### 3.2 Verification

- [ ] Guides answer top 10 agent questions
- [ ] Security checklist prevents common mistakes
- [ ] Code examples compile and pass tests
- [ ] New developer understands conventions after reading docs

**Test:** New developer (without Forge history) reads docs, generates a 2-field entity, 0 security findings.

#### 3.3 Timeline

| Task | Duration |
|------|----------|
| Frappe integration guide | 1h |
| Security checklist | 1h |
| Testing quickstart | 1h |
| Implicit conventions guide | 1h |
| **Total** | **4 hours** |

#### 3.4 Success Criteria

✅ **Mandatory:**
- Guides explain multi-tenant strategy
- Security checklist catches common mistakes
- Testing examples show how to mock Frappe
- Code examples are production-ready

✅ **Score Impact:** Agents understand conventions. 95/100 readiness achieved.

---

## 4. Timeline & Milestones

```
Week 1 (Jan 15–19)
├─ MON–WED (Jan 15–17): Phase 1 (Frappe Foundation)
│   ├─ Day 1: IFrappeDocTypeRepository + FrappeHttpClient (8h)
│   ├─ Verification: Tests pass, CorrelationId works
│   └─ Readiness: 50 → 70/100
│
├─ THU–FRI (Jan 18–19): Phase 2 (Templates)
│   ├─ Day 2: Base classes, endpoint/service templates (8h)
│   ├─ Verification: Templates are 100% copy-paste ready
│   └─ Readiness: 70 → 85/100
│
Week 2 (Jan 22–26)
├─ MON–TUE (Jan 22–23): Phase 3 (Documentation)
│   ├─ Day 3: Frappe guide, security checklist, testing quickstart (4h)
│   ├─ Verification: New developer generates CRUD with 0 findings
│   └─ Readiness: 85 → 95/100
│
├─ WED–FRI (Jan 24–26): Verification & Handoff
│   ├─ Agent generates 2 test entities end-to-end
│   ├─ Code review (should find <5 items)
│   ├─ Merge to main branch
│   └─ Deploy to production
```

**Total effort:** 20 hours (1 senior backend engineer, full-time)

---

## 5. Blocking Issues & Dependencies

| Issue | Blocking | Phase | Workaround |
|-------|----------|-------|-----------|
| Frappe API not accessible | Phase 1 | Phase 1 | Mock Frappe in unit tests; use testcontainers for integration |
| Database schema changes | Phase 1 | Phase 1 | Update EF Core migrations |
| Program.cs already complex | Phase 1 | Phase 1 | Add Frappe registration to existing extension methods |

---

## 6. Risk Mitigation

### Risk 1: Frappe API incompatibility

**Risk:** Generated client doesn't work with actual Frappe API.

**Mitigation:**
- Phase 1 deliverable includes integration test with Frappe mock
- If real Frappe unavailable, mock HTTP responses match actual format
- Document Frappe API version (e.g., ERPNext v15, Frappe v16)

### Risk 2: Templates are hard to customize

**Risk:** Agents struggle to adapt templates to complex entities.

**Mitigation:**
- Provide example for each entity type: simple, with relationships, with validations
- Templates use minimal C# features (no advanced generics, LINQ tricks)
- Document "customization points" in each template

### Risk 3: Generated code has security issues

**Risk:** Agents generate code that leaks cross-tenant data or logs secrets.

**Mitigation:**
- Security checklist in Phase 3
- Linter rule or PR gate that flags missing `.RequireAuthorization()`
- Code review mandatory for generated endpoints (agent can't merge own code)

---

## 7. Success Criteria

### Phase 1 Success

✅ **Frappe Foundation Complete When:**
- FrappeHttpClient unit tests pass (all CRUD operations)
- Error translation covers 400, 401, 403, 404, 500
- CorrelationId in every Frappe API call
- Service can inject and use repository
- Documentation: "Frappe Integration Basics" written

✅ **Score:** 70/100 (up from 50)

### Phase 2 Success

✅ **Templates Complete When:**
- Base service classes compile, work as expected
- 5 template files (Endpoint, Service, DTO, Validator, Test) are 100% copy-paste ready
- Naming conventions document exists
- Example entity (CoreCustomer) generated from templates, all tests pass
- Generated code has <5 PR review items

✅ **Score:** 85/100 (up from 70)

### Phase 3 Success

✅ **Documentation Complete When:**
- Frappe integration guide explains multi-tenant strategy
- Security checklist catches 10+ common mistakes
- Testing quickstart shows how to mock Frappe
- Implicit conventions guide covers soft delete, response mapping, CT propagation
- New developer generates 2-field CRUD entity in <30 min with 0 security findings

✅ **Score:** 95/100 (up from 85)

### Overall Success

✅ **Agents Can:**
- Generate type-safe request/response DTOs
- Create secure endpoints with JWT + scope verification
- Implement service layer with async/await
- Generate EF Core data layer with Npgsql
- Call Frappe to create/read/update/delete DocTypes
- Handle errors with custom exceptions
- Write unit + integration tests
- Apply authorization gates (tenant isolation, scopes)
- Follow naming conventions and security best practices

---

## 8. Acceptance Criteria (Final Verification)

**When Phase 3 is complete, run this test:**

1. **Agent generates a new entity: "CoreProduct"**
   - 3 fields: Name, SKU, Category
   - Frappe DocType: "Item"
   - Full CRUD endpoints

2. **Result should be:**
   - Code compiles
   - All unit tests pass
   - All integration tests pass
   - Frappe integration works (mocked in unit tests)
   - Zero security violations
   - Zero tenant isolation issues
   - Code review: 0–5 non-blocking items

3. **Timeline:** <1 hour for experienced developer, <2 hours for new developer

---

## 9. Post-Roadmap: Future Enhancements

**NOT in scope for this roadmap, but recommended for Phase 4:**

| Feature | Benefit | Effort |
|---------|---------|--------|
| Idempotency keys | Safe retries for agents | 4h |
| Background job queue | Long-running operations → 202 Accepted | 6h |
| Pagination templates | LIST endpoint filtering/sorting | 3h |
| Field-level authorization | Row-level security (hide sensitive fields) | 8h |
| Audit logging framework | Full compliance audit trail | 6h |
| Rate limiting tests | Verify under sustained load | 4h |

---

**End of Roadmap**

**Questions?** Refer to `BFF_ASSESSMENT_SUMMARY.md` and `BFF_CRUD_STANDARD.md`.
