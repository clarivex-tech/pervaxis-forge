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

# BFF CRUD Implementation Standard

**Purpose:** Detailed specification for agents generating backend CRUD endpoints
**Status:** Production Template
**Scope:** Forge BFF endpoints, services, DTOs, validation, security, testing
**Last Updated:** January 2026

---

## 1. Introduction

### 1.1 Design Principles

This standard codifies the relationship between three tiers:

```
┌─────────────────────────────────────────────────────────────┐
│ Frappe (ERP Backend)                                        │
│ ├─ DocType schema (e.g., Customer, Supplier)                │
│ ├─ Field definitions and validation rules                   │
│ ├─ Permission model (read, write, submit)                   │
│ ├─ Database persistence (Frappe PostgreSQL)                 │
│ └─ Business logic (workflows, automation)                   │
└───────────────────────┬─────────────────────────────────────┘
                        ↓ HTTP REST API
┌─────────────────────────────────────────────────────────────┐
│ Forge BFF (Backend for Frontend)                            │
│ ├─ API contracts (OpenAPI, Swagger)                         │
│ ├─ Request/response mapping                                 │
│ ├─ JWT authentication + scopes                              │
│ ├─ Tenant routing (site ID)                                 │
│ ├─ Field-level filtering (hide sensitive data)              │
│ ├─ Audit logging (who, what, when)                          │
│ └─ Rate limiting + caching                                  │
└───────────────────────┬─────────────────────────────────────┘
                        ↓ HTTP + WebSocket
┌─────────────────────────────────────────────────────────────┐
│ Angular UI (Frontend)                                       │
│ ├─ Forms (create, edit)                                     │
│ ├─ Tables (list, search, filter)                            │
│ ├─ Validation feedback                                      │
│ └─ User notifications                                       │
└─────────────────────────────────────────────────────────────┘
```

**Responsibility boundaries:**

| Component | Owns | Does NOT own |
|-----------|------|-------------|
| **Frappe** | DocType schema, field validation, permissions, workflows | API contracts, HTTP status codes, tenant routing |
| **BFF** | API contracts, JWT auth, tenant isolation, audit | DocType schema, business logic, persistence |
| **UI** | Forms, validation feedback, user experience | Business rules, permission enforcement |

### 1.2 Naming: Frappe DocType → BFF Entity

**Convention:** BFF entities match Frappe DocTypes but with Forge naming.

| Frappe DocType | BFF Entity | BFF Files | Endpoints |
|----------------|-----------|-----------|-----------|
| Customer | CoreCustomer | CoreCustomer*.cs | `/api/v1/core-customers` |
| Supplier | CoreSupplier | CoreSupplier*.cs | `/api/v1/core-suppliers` |
| Item | CoreProduct | CoreProduct*.cs | `/api/v1/core-products` |
| Sales Order | TransactionSalesOrder | TransactionSalesOrder*.cs | `/api/v1/transactions/sales-orders` |

**Rationale:** Forge may rename to avoid conflicts; BFF must match Frappe DocType exactly in Frappe calls.

---

## 2. Standard Endpoint Patterns

### 2.1 List (GET /api/v1/{resource})

**Purpose:** Retrieve multiple records with pagination, filtering, sorting.

**Contract:**

```csharp
GET /api/v1/core-customers
  ?page=1
  &pageSize=20
  &orderBy=name
  &filter=disabled:false,type:Individual
```

**Response:**

```json
{
  "items": [
    {
      "id": "cus-001",
      "name": "ACME Corporation",
      "email": "contact@acme.com",
      "type": "Corporate",
      "disabled": false
    },
    {
      "id": "cus-002",
      "name": "Beta Ltd",
      "email": "hello@beta.com",
      "type": "Individual",
      "disabled": false
    }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 20,
    "total": 150,
    "pageCount": 8,
    "hasPreviousPage": false,
    "hasNextPage": true
  }
}
```

**Status codes:**
- `200 OK` - Success
- `400 Bad Request` - Invalid query parameters
- `401 Unauthorized` - No JWT token
- `403 Forbidden` - Lacks `forge.read` scope

**Implementation (service layer):**

```csharp
public async Task<PaginatedResponse<CoreCustomerSummaryResponse>> ListAsync(
    int page = 1,
    int pageSize = 20,
    string orderBy = "name",
    string? filter = null,
    CancellationToken ct = default)
{
    var query = db.CoreCustomers.AsNoTracking();

    // Apply filters
    if (!string.IsNullOrEmpty(filter))
    {
        var filters = ParseFilterString(filter);  // "disabled:false,type:Individual"
        foreach (var (key, value) in filters)
        {
            query = key switch
            {
                "disabled" => query.Where(c => c.Disabled == bool.Parse(value)),
                "type" => query.Where(c => c.Type == value),
                _ => query  // Ignore unknown filters
            };
        }
    }

    // Apply sort
    query = orderBy switch
    {
        "name" => query.OrderBy(c => c.Name),
        "created" => query.OrderBy(c => c.CreatedAt),
        _ => query.OrderBy(c => c.Name)
    };

    // Count total (before pagination)
    var total = await query.CountAsync(ct);

    // Paginate
    var items = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(ct);

    return new PaginatedResponse<CoreCustomerSummaryResponse>
    {
        Items = items.Select(MapToSummaryResponse).ToList(),
        Pagination = new PaginationMetadata
        {
            Page = page,
            PageSize = pageSize,
            Total = total,
            PageCount = (total + pageSize - 1) / pageSize,
            HasPreviousPage = page > 1,
            HasNextPage = page < (total + pageSize - 1) / pageSize
        }
    };
}
```

**Implementation (endpoint):**

```csharp
group.MapGet("/", ListCoreCustomers)
    .WithName("ListCoreCustomers")
    .WithSummary("List core customers")
    .WithOpenApi(operation =>
    {
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "page",
            In = ParameterLocation.Query,
            Description = "Page number (1-indexed)",
            Schema = new OpenApiSchema { Type = "integer", Default = new OpenApiInteger(1) }
        });
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "pageSize",
            In = ParameterLocation.Query,
            Description = "Items per page (1-100)",
            Schema = new OpenApiSchema { Type = "integer", Default = new OpenApiInteger(20) }
        });
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "orderBy",
            In = ParameterLocation.Query,
            Description = "Sort field (name, created)",
            Schema = new OpenApiSchema { Type = "string", Default = new OpenApiString("name") }
        });
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "filter",
            In = ParameterLocation.Query,
            Description = "Filter string (e.g., disabled:false,type:Individual)",
            Schema = new OpenApiSchema { Type = "string" }
        });
        return operation;
    })
    .Produces<PaginatedResponse<CoreCustomerSummaryResponse>>()
    .RequireAuthorization("forge.read");

static async Task<IResult> ListCoreCustomers(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    [FromQuery] string orderBy = "name",
    [FromQuery] string? filter = null,
    ICoreCustomerService service,
    CancellationToken ct)
{
    var response = await service.ListAsync(page, pageSize, orderBy, filter, ct);
    return Results.Ok(response);
}
```

### 2.2 Get (GET /api/v1/{resource}/{id})

**Purpose:** Retrieve a single record by ID.

**Contract:**

```csharp
GET /api/v1/core-customers/{id}
```

**Response:**

```json
{
  "id": "cus-001",
  "name": "ACME Corporation",
  "email": "contact@acme.com",
  "type": "Corporate",
  "disabled": false,
  "address": "123 Main St, Anytown",
  "phone": "+1-555-0100",
  "createdAt": "2026-01-15T10:30:00Z",
  "updatedAt": "2026-01-15T14:45:00Z"
}
```

**Status codes:**
- `200 OK` - Success
- `404 Not Found` - ID doesn't exist or is inactive
- `401 Unauthorized` / `403 Forbidden`

**Implementation (service):**

```csharp
public async Task<CoreCustomerResponse> GetAsync(
    string id,
    CancellationToken ct = default)
{
    var entity = await db.CoreCustomers
        .AsNoTracking()
        .FirstOrDefaultAsync(c => c.Id == id && !c.Disabled, ct)
        ?? throw new EntityNotFoundException(typeof(CoreCustomer), id);

    return MapToResponse(entity);
}
```

**Implementation (endpoint):**

```csharp
group.MapGet("/{id}", GetCoreCustomer)
    .WithName("GetCoreCustomer")
    .WithSummary("Get a core customer by ID")
    .Produces<CoreCustomerResponse>()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .RequireAuthorization("forge.read");

static async Task<IResult> GetCoreCustomer(
    string id,
    ICoreCustomerService service,
    CancellationToken ct)
{
    var response = await service.GetAsync(id, ct);
    return Results.Ok(response);
}
```

### 2.3 Create (POST /api/v1/{resource})

**Purpose:** Create a new record.

**Contract:**

```csharp
POST /api/v1/core-customers
Content-Type: application/json

{
  "name": "New Corp",
  "email": "new@corp.com",
  "type": "Corporate"
}
```

**Response:** `201 Created`

```json
{
  "id": "cus-003",
  "name": "New Corp",
  "email": "new@corp.com",
  "type": "Corporate",
  "disabled": false,
  "createdAt": "2026-01-15T15:00:00Z",
  "updatedAt": "2026-01-15T15:00:00Z"
}
```

**Status codes:**
- `201 Created` - Success. Location header includes new resource URL.
- `400 Bad Request` - Validation failed
- `409 Conflict` - Duplicate (name, email, etc.)
- `401 Unauthorized` / `403 Forbidden`

**Implementation (DTO):**

```csharp
public record CreateCoreCustomerRequest
{
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Type { get; init; }  // "Individual" or "Corporate"
    public string? Address { get; init; }
    public string? Phone { get; init; }
}
```

**Implementation (service):**

```csharp
public async Task<CoreCustomerResponse> CreateAsync(
    CreateCoreCustomerRequest request,
    CancellationToken ct = default)
{
    // Validation
    var failures = CoreCustomerRequestValidator.Validate(request);
    if (failures.Count > 0) throw new ValidationException(failures);

    // Check for duplicates
    if (await db.CoreCustomers.AnyAsync(
        c => c.Name == request.Name && !c.Disabled, ct))
        throw new CoreCustomerNameConflictException(request.Name);

    // Create Frappe record (example with Frappe integration)
    var frappeRecord = await _frappeRepository.CreateAsync("Customer", new JObject
    {
        ["customer_name"] = request.Name,
        ["email_id"] = request.Email,
        ["customer_type"] = request.Type,
        ["customer_address"] = request.Address ?? "",
        ["phone"] = request.Phone ?? ""
    }, ct);

    // Store in Forge
    var entity = new CoreCustomer
    {
        Id = frappeRecord["name"]?.ToString() ?? Guid.NewGuid().ToString(),
        FrappeId = frappeRecord["name"]?.ToString(),
        Name = request.Name,
        Email = request.Email,
        Type = request.Type,
        Address = request.Address,
        Phone = request.Phone,
        Disabled = false,
        CreatedAt = DateTimeOffset.UtcNow
    };

    db.CoreCustomers.Add(entity);
    await db.SaveChangesAsync(ct);

    return MapToResponse(entity);
}
```

**Implementation (endpoint):**

```csharp
group.MapPost("/", CreateCoreCustomer)
    .WithName("CreateCoreCustomer")
    .WithSummary("Create a new core customer")
    .Produces<CoreCustomerResponse>(StatusCodes.Status201Created)
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status409Conflict)
    .RequireAuthorization("forge.admin");

static async Task<IResult> CreateCoreCustomer(
    CreateCoreCustomerRequest request,
    ICoreCustomerService service,
    CancellationToken ct)
{
    var response = await service.CreateAsync(request, ct);
    return Results.Created($"/api/v1/core-customers/{response.Id}", response);
}
```

### 2.4 Update (PATCH or PUT /api/v1/{resource}/{id})

**Purpose:** Modify an existing record.

**Distinction:**

- **PATCH:** Partial update. Only provided fields are changed.
- **PUT:** Full replacement. Entire record must be provided; immutable fields rejected.

Forge uses PUT for simplicity (all fields in request, no partial semantics).

**Contract:**

```csharp
PUT /api/v1/core-customers/{id}
Content-Type: application/json

{
  "name": "ACME Corp",
  "email": "updated@acme.com",
  "type": "Corporate",
  "address": "456 Oak Ave",
  "phone": "+1-555-0200"
}
```

**Response:** `200 OK`

```json
{
  "id": "cus-001",
  "name": "ACME Corp",
  "email": "updated@acme.com",
  "type": "Corporate",
  "address": "456 Oak Ave",
  "phone": "+1-555-0200",
  "disabled": false,
  "createdAt": "2026-01-15T10:30:00Z",
  "updatedAt": "2026-01-15T15:30:00Z"
}
```

**Status codes:**
- `200 OK` - Success
- `400 Bad Request` - Validation failed
- `404 Not Found` - ID doesn't exist
- `409 Conflict` - Duplicate after update
- `401 Unauthorized` / `403 Forbidden`

**Implementation (DTO):**

```csharp
public record UpdateCoreCustomerRequest
{
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Type { get; init; }
    public string? Address { get; init; }
    public string? Phone { get; init; }
    // Note: No ID field. ID is in URL path.
}
```

**Implementation (service):**

```csharp
public async Task<CoreCustomerResponse> UpdateAsync(
    string id,
    UpdateCoreCustomerRequest request,
    CancellationToken ct = default)
{
    // Validation
    var failures = CoreCustomerRequestValidator.Validate(request);
    if (failures.Count > 0) throw new ValidationException(failures);

    // Find entity
    var entity = await db.CoreCustomers
        .FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new EntityNotFoundException(typeof(CoreCustomer), id);

    // Check for name conflicts (excluding current record)
    if (entity.Name != request.Name &&
        await db.CoreCustomers.AnyAsync(
            c => c.Name == request.Name && c.Id != id && !c.Disabled, ct))
        throw new CoreCustomerNameConflictException(request.Name);

    // Update Frappe
    await _frappeRepository.UpdateAsync("Customer", entity.FrappeId!, new JObject
    {
        ["customer_name"] = request.Name,
        ["email_id"] = request.Email,
        ["customer_type"] = request.Type,
        ["customer_address"] = request.Address ?? "",
        ["phone"] = request.Phone ?? ""
    }, ct);

    // Update local
    entity.Name = request.Name;
    entity.Email = request.Email;
    entity.Type = request.Type;
    entity.Address = request.Address;
    entity.Phone = request.Phone;
    entity.UpdatedAt = DateTimeOffset.UtcNow;

    db.CoreCustomers.Update(entity);
    await db.SaveChangesAsync(ct);

    return MapToResponse(entity);
}
```

**Implementation (endpoint):**

```csharp
group.MapPut("/{id}", UpdateCoreCustomer)
    .WithName("UpdateCoreCustomer")
    .WithSummary("Update a core customer")
    .Produces<CoreCustomerResponse>()
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .RequireAuthorization("forge.admin");

static async Task<IResult> UpdateCoreCustomer(
    string id,
    UpdateCoreCustomerRequest request,
    ICoreCustomerService service,
    CancellationToken ct)
{
    var response = await service.UpdateAsync(id, request, ct);
    return Results.Ok(response);
}
```

### 2.5 Delete (DELETE /api/v1/{resource}/{id})

**Purpose:** Remove a record (soft delete).

**Contract:**

```csharp
DELETE /api/v1/core-customers/{id}
```

**Response:** `204 No Content`

**Status codes:**
- `204 No Content` - Success (no body)
- `404 Not Found` - ID doesn't exist
- `401 Unauthorized` / `403 Forbidden`

**Implementation (service):**

```csharp
public async Task DeleteAsync(
    string id,
    CancellationToken ct = default)
{
    // Find entity
    var entity = await db.CoreCustomers
        .FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new EntityNotFoundException(typeof(CoreCustomer), id);

    // Soft delete (set Disabled = true)
    entity.Disabled = true;
    entity.UpdatedAt = DateTimeOffset.UtcNow;

    db.CoreCustomers.Update(entity);
    await db.SaveChangesAsync(ct);

    // Optional: Disable in Frappe too
    // await _frappeRepository.UpdateAsync("Customer", entity.FrappeId!, new JObject { ["disabled"] = 1 }, ct);
}
```

**Implementation (endpoint):**

```csharp
group.MapDelete("/{id}", DeleteCoreCustomer)
    .WithName("DeleteCoreCustomer")
    .WithSummary("Delete a core customer (soft delete)")
    .Produces(StatusCodes.Status204NoContent)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .RequireAuthorization("forge.admin");

static async Task<IResult> DeleteCoreCustomer(
    string id,
    ICoreCustomerService service,
    CancellationToken ct)
{
    await service.DeleteAsync(id, ct);
    return Results.NoContent();
}
```

---

## 3. DTO Conventions

### 3.1 Request DTOs: Create, Update

**Pattern:** Immutable records with `required` properties.

```csharp
public record CreateCoreCustomerRequest
{
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Type { get; init; }  // Enum: "Individual", "Corporate"
    public string? Address { get; init; }       // Optional
    public string? Phone { get; init; }         // Optional
}

public record UpdateCoreCustomerRequest
{
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Type { get; init; }
    public string? Address { get; init; }
    public string? Phone { get; init; }
}
```

**Convention:**
- Use `required` for mandatory fields (match Frappe DocType requirements)
- Use `?` for optional fields (can be null)
- Use default values only for non-semantic data (e.g., `Status = "Draft"`)
- No validation attributes; validation is in service layer

### 3.2 Response DTOs: Full and Summary

```csharp
// Full response (GET by ID, POST create, PUT update)
public record CoreCustomerResponse
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Type { get; init; }
    public string? Address { get; init; }
    public string? Phone { get; init; }
    public required bool Disabled { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}

// Summary response (LIST endpoint)
public record CoreCustomerSummaryResponse
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Type { get; init; }
}
```

**Convention:**
- Summary includes only "identifying" fields (ID, name, type)
- Full response includes all fields + timestamps
- Timestamps always present and readonly

### 3.3 Pagination and Error DTOs

```csharp
// Pagination metadata
public record PaginationMetadata
{
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public required int Total { get; init; }
    public required int PageCount { get; init; }
    public required bool HasPreviousPage { get; init; }
    public required bool HasNextPage { get; init; }
}

// List response envelope
public record PaginatedResponse<T> where T : class
{
    public required IReadOnlyList<T> Items { get; init; }
    public required PaginationMetadata Pagination { get; init; }
}

// Error response (from ExceptionHandlerMiddleware)
public record ProblemDetails
{
    public required string Type { get; init; }  // RFC 7807 URI
    public required string Title { get; init; }  // "Validation Error"
    public required int Status { get; init; }    // 400, 409, 500
    public string? Detail { get; init; }         // Human-readable message
    public string? ErrorId { get; init; }        // Server-side lookup
    public string? CorrelationId { get; init; }  // Cross-service tracing
}
```

### 3.4 Mapping Strategies

**Service layer responsibility: entity ↔ DTO conversion**

```csharp
// Frappe record → Forge entity → response DTO
private static CoreCustomerResponse MapToResponse(CoreCustomer entity)
    => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Email = entity.Email,
        Type = entity.Type,
        Address = entity.Address,
        Phone = entity.Phone,
        Disabled = entity.Disabled,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };

// Request DTO → Frappe API call
var frappeRecord = await _frappeRepository.CreateAsync("Customer", new JObject
{
    ["customer_name"] = request.Name,
    ["email_id"] = request.Email,
    ["customer_type"] = request.Type,
    ["customer_address"] = request.Address ?? "",
    ["phone"] = request.Phone ?? ""
}, ct);
```

---

## 4. Service Layer Pattern

### 4.1 Single Responsibility Principle

**Rule:** One service per entity. Service owns CRUD operations and business rules.

```csharp
// Good: Single-entity service
public interface ICoreCustomerService
{
    Task<CoreCustomerResponse> CreateAsync(...);
    Task<CoreCustomerResponse> GetAsync(...);
    Task<PaginatedResponse<CoreCustomerSummaryResponse>> ListAsync(...);
    Task<CoreCustomerResponse> UpdateAsync(...);
    Task DeleteAsync(...);
}

// Bad: Multi-entity service (violates SRP)
public interface ICustomerAndSupplierService
{
    Task<CoreCustomerResponse> CreateCustomer(...);
    Task<CoreSupplierResponse> CreateSupplier(...);
    // ...  Too many responsibilities
}
```

### 4.2 Dependency Injection via Constructor

```csharp
public sealed class CoreCustomerService(
    ForgeDbContext db,
    IFrappeDocTypeRepository frappeRepository,
    ILogger<CoreCustomerService> logger) : ICoreCustomerService
{
    // Dependencies injected and readonly
    // No service locator, no static methods
}
```

**Registration (Program.cs):**

```csharp
builder.Services.AddScoped<ICoreCustomerService, CoreCustomerService>();
builder.Services.AddScoped<IFrappeDocTypeRepository, FrappeDocTypeRepository>();
```

### 4.3 Async/Await Throughout

```csharp
public sealed class CoreCustomerService(...) : ICoreCustomerService
{
    public async Task<CoreCustomerResponse> CreateAsync(
        CreateCoreCustomerRequest request,
        CancellationToken ct = default)
    {
        // Async all the way down
        var failures = await ValidateAsync(request, ct);  // If validation is async
        if (failures.Count > 0) throw new ValidationException(failures);

        var frappeRecord = await _frappeRepository.CreateAsync(..., ct);
        var entity = new CoreCustomer { ... };

        db.CoreCustomers.Add(entity);
        await db.SaveChangesAsync(ct);

        return MapToResponse(entity);
    }
}
```

**CancellationToken propagation:**
- Every async method accepts `CancellationToken ct = default`
- Pass `ct` to all async calls
- Respect client disconnect (OperationCanceledException)

### 4.4 Error Handling: Throw, Let Middleware Handle

**Philosophy:** Service throws custom exceptions. Middleware maps to HTTP.

```csharp
// Service layer
public async Task<CoreCustomerResponse> GetAsync(string id, CancellationToken ct = default)
{
    var entity = await db.CoreCustomers
        .FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new EntityNotFoundException(typeof(CoreCustomer), id);

    return MapToResponse(entity);
}

// Custom exception
public class EntityNotFoundException : Exception
{
    public Type EntityType { get; }
    public string Id { get; }

    public EntityNotFoundException(Type entityType, string id)
        : base($"{entityType.Name} with ID '{id}' not found.")
    {
        EntityType = entityType;
        Id = id;
    }
}

// Middleware maps it
catch (EntityNotFoundException ex) when (ex.EntityType == typeof(CoreCustomer))
    => ProblemDetails with { Status = 404, Title = "Not Found" }
```

**Benefits:**
- Service logic decoupled from HTTP concerns
- Middleware centralizes status code logic
- Easy to add logging, monitoring, error tracking

### 4.5 Code Example: Full Service

```csharp
/*
 ✓ License header
 ✓ Sealed class (no inheritance)
 ✓ Constructor injection
 ✓ Async throughout
 ✓ Validation first
 ✓ Custom exceptions
 ✓ Frappe integration
 ✓ Logging
 ✓ CancellationToken propagation
 */
public sealed class CoreCustomerService(
    ForgeDbContext db,
    IFrappeDocTypeRepository frappeRepository,
    ILogger<CoreCustomerService> logger) : ICoreCustomerService
{
    public async Task<CoreCustomerResponse> CreateAsync(
        CreateCoreCustomerRequest request,
        CancellationToken ct = default)
    {
        // Validation
        var failures = CoreCustomerRequestValidator.Validate(request);
        if (failures.Count > 0) throw new ValidationException(failures);

        // Business rule: check for duplicates
        if (await db.CoreCustomers.AnyAsync(
            c => c.Email == request.Email && !c.Disabled, ct))
            throw new CoreCustomerEmailConflictException(request.Email);

        // Call Frappe
        var frappeRecord = await frappeRepository.CreateAsync("Customer", new JObject
        {
            ["customer_name"] = request.Name,
            ["email_id"] = request.Email,
            ["customer_type"] = request.Type,
            ["customer_address"] = request.Address ?? "",
            ["phone"] = request.Phone ?? ""
        }, ct);

        var frappeId = frappeRecord["name"]?.ToString()
            ?? throw new InvalidOperationException("Frappe did not return a name.");

        // Create Forge entity
        var entity = new CoreCustomer
        {
            Id = frappeId,
            FrappeId = frappeId,
            Name = request.Name,
            Email = request.Email,
            Type = request.Type,
            Address = request.Address,
            Phone = request.Phone,
            Disabled = false,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        db.CoreCustomers.Add(entity);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Created customer {CustomerId} {CustomerName} (Frappe: {FrappeId})",
            entity.Id, entity.Name, frappeId);

        return MapToResponse(entity);
    }

    private static CoreCustomerResponse MapToResponse(CoreCustomer entity)
        => new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Email = entity.Email,
            Type = entity.Type,
            Address = entity.Address,
            Phone = entity.Phone,
            Disabled = entity.Disabled,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
}
```

---

## 5. Data Access Layer

### 5.1 EF Core + Npgsql Context Usage

**DbContext pattern:**

```csharp
// Program.cs: DbContext pooling
builder.Services.AddDbContextPool<ForgeDbContext>((provider, options) =>
    options.UseNpgsql(
        connectionString,
        npgsql => npgsql.CommandTimeout(10))
        .AddInterceptors(provider.GetRequiredService<DatabaseConnectionInterceptor>()));
```

**Service queries:**

```csharp
// Good: AsNoTracking for read-only
var customers = await db.CoreCustomers
    .AsNoTracking()
    .Where(c => !c.Disabled)
    .OrderBy(c => c.Name)
    .ToListAsync(ct);

// Good: Include for related entities
var customer = await db.CoreCustomers
    .Include(c => c.Orders)
    .FirstOrDefaultAsync(c => c.Id == id, ct);

// Bad: Tracking overhead
var customers = await db.CoreCustomers
    .Where(c => !c.Disabled)
    .ToListAsync(ct);  // Tracks all entities (wasteful)

// Bad: N+1 query
foreach (var customer in customers)  // Loop triggers additional queries
{
    var orders = db.Orders.Where(o => o.CustomerId == customer.Id).ToList();
}
```

### 5.2 DbContext Pooling

**Benefit:** Reuse DbContext instances instead of creating new ones (expensive).

```csharp
// Singleton: One instance per app
var pool = new DbContextPool<ForgeDbContext>(options);

// Service receives pooled instance
public CoreCustomerService(ForgeDbContext db)
{
    // db is obtained from pool, returned when service is disposed
}
```

### 5.3 Query Patterns

**Pattern 1: Filter + Project (minimize data transfer)**

```csharp
var summaries = await db.CoreCustomers
    .Where(c => !c.Disabled)
    .Select(c => new { c.Id, c.Name, c.Email })  // Project only needed columns
    .ToListAsync(ct);
```

**Pattern 2: Pagination**

```csharp
var total = await query.CountAsync(ct);
var items = await query
    .Skip((page - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync(ct);
```

**Pattern 3: Eager loading with Include**

```csharp
var customer = await db.CoreCustomers
    .Include(c => c.Orders)
        .ThenInclude(o => o.LineItems)
    .FirstOrDefaultAsync(c => c.Id == id, ct);
```

**Pattern 4: Batch operations (avoid loops)**

```csharp
// Good: Single UPDATE statement
await db.CoreCustomers
    .Where(c => c.CreatedAt < DateTime.UtcNow.AddDays(-365))
    .ExecuteUpdateAsync(s =>
        s.SetProperty(c => c.Disabled, true), ct);

// Bad: Loop with individual UPDATEs
foreach (var customer in customersToDisable)
{
    customer.Disabled = true;
    db.CoreCustomers.Update(customer);
}
await db.SaveChangesAsync(ct);  // N queries instead of 1
```

### 5.4 Migrations and Schema Versioning

**Create migration:**

```bash
dotnet ef migrations add AddCoreCustomerTable \
  --project pervaxis-forge-api \
  --context ForgeDbContext
```

**Migration file (auto-generated):**

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.CreateTable(
        name: "core_customers",
        columns: table => new
        {
            id = table.Column<string>(maxLength: 100, nullable: false),
            name = table.Column<string>(maxLength: 255, nullable: false),
            email = table.Column<string>(maxLength: 255, nullable: false),
            type = table.Column<string>(maxLength: 50, nullable: false),
            address = table.Column<string>(nullable: true),
            phone = table.Column<string>(nullable: true),
            disabled = table.Column<bool>(defaultValue: false),
            created_at = table.Column<DateTimeOffset>(defaultValueSql: "NOW()", nullable: false),
            updated_at = table.Column<DateTimeOffset>(defaultValueSql: "NOW()", nullable: false)
        },
        constraints: table =>
        {
            table.PrimaryKey("pk_core_customers", x => x.id);
        });

    migrationBuilder.CreateIndex(
        name: "idx_core_customers_email",
        table: "core_customers",
        column: "email",
        unique: true);
}
```

---

## 6. Validation Strategy

### 6.1 Request Validation Layer

**Responsibility:** Catch invalid input before database operations.

```csharp
public static class CoreCustomerRequestValidator
{
    private static readonly Regex EmailRegex = new(
        @"^[^\s@]+@[^\s@]+\.[^\s@]+$",
        RegexOptions.Compiled);

    public static IReadOnlyList<ValidationFailure> Validate(
        CreateCoreCustomerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var failures = new List<ValidationFailure>();

        // Name
        if (string.IsNullOrWhiteSpace(request.Name))
            failures.Add(new ValidationFailure(
                nameof(CreateCoreCustomerRequest.Name),
                "Name is required."));
        else if (request.Name.Length > 255)
            failures.Add(new ValidationFailure(
                nameof(CreateCoreCustomerRequest.Name),
                "Name must not exceed 255 characters."));

        // Email
        if (string.IsNullOrWhiteSpace(request.Email))
            failures.Add(new ValidationFailure(
                nameof(CreateCoreCustomerRequest.Email),
                "Email is required."));
        else if (!EmailRegex.IsMatch(request.Email))
            failures.Add(new ValidationFailure(
                nameof(CreateCoreCustomerRequest.Email),
                "Email must be a valid email address."));

        // Type
        if (!IsValidType(request.Type))
            failures.Add(new ValidationFailure(
                nameof(CreateCoreCustomerRequest.Type),
                "Type must be 'Individual' or 'Corporate'."));

        return failures;
    }

    private static bool IsValidType(string type) =>
        type is "Individual" or "Corporate";
}

public record ValidationFailure
{
    public required string PropertyName { get; init; }
    public required string ErrorMessage { get; init; }
}
```

### 6.2 Business Rule Validation (Service Layer)

**Responsibility:** Enforce domain rules (uniqueness, relationships, state transitions).

```csharp
public async Task<CoreCustomerResponse> CreateAsync(
    CreateCoreCustomerRequest request,
    CancellationToken ct = default)
{
    // Request validation (format)
    var failures = CoreCustomerRequestValidator.Validate(request);
    if (failures.Count > 0) throw new ValidationException(failures);

    // Business rule: email uniqueness
    if (await db.CoreCustomers.AnyAsync(
        c => c.Email == request.Email && !c.Disabled, ct))
        throw new CoreCustomerEmailConflictException(request.Email);

    // Business rule: Frappe record must be created first
    var frappeRecord = await _frappeRepository.CreateAsync("Customer", ...);

    // ... rest of logic ...
}
```

### 6.3 Frappe-Side Validation

**Rule:** Trust Frappe for domain-specific validation. Forge adds HTTP contract validation.

| Validation | Responsibility |
|-----------|-----------------|
| Email format | Forge (request layer) |
| Email uniqueness | Frappe (DocType constraint) |
| Phone format | Forge or Frappe (depends on strictness) |
| Credit limit > 0 | Frappe (business rule) |
| Required fields | Both (Forge upfront, Frappe safety net) |

```csharp
// Frappe returns 400 Bad Request with validation errors
try
{
    var frappeRecord = await _frappeRepository.CreateAsync("Customer", new JObject
    {
        ["customer_name"] = request.Name,
        ["email_id"] = request.Email
    }, ct);
}
catch (FrappeValidationException ex)
{
    // Map Frappe validation error to Forge ValidationException
    throw new ValidationException(new[] {
        new ValidationFailure("frappe", ex.Message)
    });
}
```

### 6.4 Error Response Format (RFC 7807 ProblemDetails)

**Validation error (400):**

```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Validation Error",
  "status": 400,
  "detail": "Name is required. Email must be a valid email address.",
  "errorId": "9b2a3d1c-5e78-4f92-b1d2-7c3e6a9f2b1d",
  "correlationId": "req-20260115-094532-abc123"
}
```

**Conflict error (409):**

```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Conflict",
  "status": 409,
  "detail": "Customer with email 'existing@example.com' already exists.",
  "errorId": "7c2d4e9f-1a3b-4d5e-9c2f-6b8a5e1d3f2a",
  "correlationId": "req-20260115-094532-def456"
}
```

**ExceptionHandlerMiddleware maps custom exceptions:**

```csharp
catch (ValidationException vex)
    => ProblemDetails with { Status = 400, Detail = string.Join(" ", vex.Failures.Select(f => f.ErrorMessage)) }

catch (CoreCustomerEmailConflictException cex)
    => ProblemDetails with { Status = 409, Detail = cex.Message }

catch (EntityNotFoundException ex)
    => ProblemDetails with { Status = 404, Detail = ex.Message }
```

### 6.5 Custom Exceptions

**Pattern: One exception per error condition.**

```csharp
// Services/CoreCustomerEmailConflictException.cs
public class CoreCustomerEmailConflictException(string email)
    : Exception($"Customer with email '{email}' already exists.");

// Services/CoreCustomerNameConflictException.cs
public class CoreCustomerNameConflictException(string name)
    : Exception($"Customer with name '{name}' already exists.");

// Infrastructure/Exceptions/EntityNotFoundException.cs
public class EntityNotFoundException(Type entityType, string id)
    : Exception($"{entityType.Name} with ID '{id}' not found.");

// Add to ExceptionHandlerMiddleware
switch (ex)
{
    case ValidationException vex:
        return new ProblemDetails { Status = 400, ... };
    case CoreCustomerEmailConflictException:
        return new ProblemDetails { Status = 409, ... };
    case EntityNotFoundException:
        return new ProblemDetails { Status = 404, ... };
    default:
        return new ProblemDetails { Status = 500, ... };
}
```

---

## 7. Authorization & Tenant Isolation

### 7.1 JWT Token Structure and Claims

**Token from OIDC provider:**

```json
{
  "sub": "user-123",
  "aud": "forge-api",
  "forge:scope": [ "read", "admin" ],
  "exp": 1705276800,
  "iat": 1705190400
}
```

**Token validation (Program.cs):**

```csharp
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer(options =>
    {
        options.Authority = "https://oidc-provider/.well-known/openid-configuration";
        options.Audience = "forge-api";
        options.TokenValidationParameters.ValidateLifetime = true;
    });
```

### 7.2 Role-Based Authorization with Scopes

**Scope-based gates:**

```csharp
// Endpoints/CoreCustomerEndpoints.cs
group.MapPost("/", CreateCoreCustomer)
    .RequireAuthorization("forge.admin");  // Check for specific scope

group.MapGet("/", ListCoreCustomers)
    .RequireAuthorization("forge.read");   // Check for specific scope

group.MapDelete("/{id}", DeleteCoreCustomer)
    .RequireAuthorization("forge.admin");
```

**Implementation:**

```csharp
// Infrastructure/Extensions/AuthorizationExtensions.cs
public static IEndpointConventionBuilder RequireAuthorization(
    this IEndpointConventionBuilder builder,
    string scope)
{
    builder.AddEndpointFilter(async (context, next) =>
    {
        var user = context.HttpContext.User;
        var userScopes = user.FindAll("forge:scope").Select(c => c.Value);

        if (!userScopes.Contains(scope))
        {
            return Results.Forbid();
        }

        return await next(context);
    });

    return builder;
}
```

**Scope reference (ForgeScopes.cs):**

| Scope | Permits | Use Case |
|-------|---------|----------|
| `read` | List, get, validate | Auditors, CI/CD validation |
| `generate` | Generate service ZIPs | Local development |
| `push` | Generate and push to GitHub | CI/CD pipelines |
| `deploy` | Trigger Press Infra runs | Deployment automation |
| `admin` | Enroll, update, unenroll | Forge operators |

### 7.3 Resource-Level Authorization (Vertical Scoping)

**Pattern: Tenant boundary in URL path.**

```csharp
// Request path includes vertical boundary
GET /api/v1/verticals/{slug}/customers/{id}

// Service enforces tenant boundary
public async Task<CoreCustomerResponse> GetAsync(
    string verticalSlug,
    string customerId,
    CancellationToken ct = default)
{
    // Verify vertical exists
    var vertical = await db.Verticals
        .FirstOrDefaultAsync(v => v.Slug == verticalSlug && v.IsActive, ct)
        ?? throw new VerticalNotFoundException(verticalSlug);

    // Query customer within this vertical
    var customer = await db.CoreCustomers
        .Where(c => c.VerticalId == vertical.Id && c.Id == customerId)
        .FirstOrDefaultAsync(ct)
        ?? throw new EntityNotFoundException(typeof(CoreCustomer), customerId);

    return MapToResponse(customer);
}
```

**Result:** No cross-tenant data leaks. Each vertical is isolated.

### 7.4 Tenant Identity Resolution

**How to determine tenant from request:**

```csharp
// Option 1: URL path (Forge pattern)
GET /api/v1/verticals/{slug}/customers
// context.GetRouteValue("slug") → tenant ID

// Option 2: JWT claim
{
  "sub": "user-123",
  "tenant_id": "vertical-acme"
}
// user.FindFirst("tenant_id")?.Value → tenant ID

// Option 3: Custom header (not recommended)
X-Tenant-ID: vertical-acme
```

### 7.5 Authorization Gate Middleware Integration

**Middleware chain:**

```
Request
  ↓
CorrelationIdMiddleware       (add correlation ID)
  ↓
JwtPropagationMiddleware      (extract JWT claims)
  ↓
ExceptionHandlerMiddleware    (catch exceptions)
  ↓
Routing (URL pattern parsing)
  ↓
Endpoint (get route values: slug, id)
  ↓
Endpoint Filter (RequireAuthorization(scope))
  ↓
Handler (get vertical, customer, etc.)
  ↓
Service
```

---

## 8. Error Handling

### 8.1 HTTP Status Codes

| Code | Scenario | Example |
|------|----------|---------|
| **200 OK** | Successful read or update | GET /{id}, PUT /{id} |
| **201 Created** | Successful creation | POST / (with Location header) |
| **204 No Content** | Successful deletion | DELETE /{id} |
| **400 Bad Request** | Validation failed | Invalid email format, missing required field |
| **401 Unauthorized** | No authentication | Missing Authorization header |
| **403 Forbidden** | Authorized but lacks permission | Has JWT but not "forge.admin" scope |
| **404 Not Found** | Resource doesn't exist | GET /customers/nonexistent |
| **409 Conflict** | Duplicate or state violation | POST with duplicate email |
| **500 Internal Server Error** | Unexpected error | Unhandled exception |
| **503 Service Unavailable** | External service down (Frappe) | Circuit breaker open |

### 8.2 ProblemDetails Response Format

**RFC 7807 compliant:**

```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Validation Error",
  "status": 400,
  "detail": "Name is required.",
  "errorId": "unique-per-request",
  "correlationId": "request-correlation-id"
}
```

**ExceptionHandlerMiddleware construction:**

```csharp
var responseBody = new
{
    type = problemDetails.Type,
    title = problemDetails.Title,
    status = problemDetails.Status,
    detail = problemDetails.Detail,
    errorId,
    correlationId
};

await context.Response.WriteAsJsonAsync(responseBody);
```

### 8.3 Correlation ID Propagation

**Flow:**

```
Client Request (optionally includes X-Correlation-Id header)
  ↓
CorrelationIdMiddleware (generates if missing)
  ↓
context.Items["CorrelationId"] = "req-20260115-..."
  ↓
Every log line includes correlation ID
  ↓
HTTP response includes X-Correlation-Id header
  ↓
If error, ProblemDetails includes correlationId
```

**Logging example:**

```csharp
_logger.LogInformation(
    "Created customer {CustomerId}",
    entity.Id);

// Output (Serilog):
// [2026-01-15 09:45:32 INF] CorrelationId=req-20260115-094532-abc
//   Created customer CustomerId=cus-001
```

### 8.4 Error Logging with Structured Fields

**Structured logging best practices:**

```csharp
// Good: Named fields
_logger.LogWarning(
    "Duplicate customer email {Email} for vertical {VerticalId}",
    request.Email,
    vertical.Id);

// Bad: String interpolation (hard to parse)
_logger.LogWarning($"Duplicate email: {request.Email}");

// Good: Include context
_logger.LogError(
    ex,
    "Failed to create customer {CustomerName} in vertical {VerticalId}. Error: {ExceptionType}",
    request.Name,
    vertical.Id,
    ex.GetType().Name);
```

### 8.5 Client-Friendly Error Messages

**Rule:** Never expose implementation details to clients.

```csharp
// Bad: Exposes SQL, paths, internals
{
  "detail": "SqlException: syntax error at 'INSERT INTO core_customers (...)'"
}

// Good: User-friendly, actionable
{
  "detail": "Failed to create customer. Email must be unique. Please try a different email address."
}
```

**Implementation:**

```csharp
// Development: include stack trace
if (_environment.IsDevelopment())
{
    problemDetails.Detail = $"{ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}";
}
else
{
    problemDetails.Detail = "An unexpected error occurred.";
}
```

---

## 9. Response Format & Contracts

### 9.1 Pagination Metadata

**Query string:**

```
GET /api/v1/core-customers?page=2&pageSize=50&orderBy=name
```

**Response envelope:**

```json
{
  "items": [ ... ],
  "pagination": {
    "page": 2,
    "pageSize": 50,
    "total": 500,
    "pageCount": 10,
    "hasPreviousPage": true,
    "hasNextPage": true
  }
}
```

**Calculation:**

```csharp
var total = await query.CountAsync();
var pageCount = (total + pageSize - 1) / pageSize;  // Ceiling division
var hasPreviousPage = page > 1;
var hasNextPage = page < pageCount;
```

### 9.2 List Response Envelope

```json
{
  "items": [
    { "id": "cus-001", "name": "ACME", ... },
    { "id": "cus-002", "name": "Beta", ... }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 20,
    "total": 150,
    "pageCount": 8,
    "hasPreviousPage": false,
    "hasNextPage": true
  }
}
```

### 9.3 Single Resource Response

```json
{
  "id": "cus-001",
  "name": "ACME Corporation",
  "email": "contact@acme.com",
  "type": "Corporate",
  "disabled": false,
  "createdAt": "2026-01-15T10:30:00Z",
  "updatedAt": "2026-01-15T14:45:00Z"
}
```

### 9.4 OpenAPI/Swagger Documentation

**Automatic generation from endpoint metadata:**

```csharp
group.MapGet("/", ListCoreCustomers)
    .WithName("ListCoreCustomers")
    .WithSummary("List core customers with pagination")
    .WithOpenApi(operation =>
    {
        operation.Summary = "Get all core customers";
        operation.Description = "Returns a paginated list of core customers";
        operation.Tags.Add(new OpenApiTag { Name = "Core Customers" });
        return operation;
    })
    .Produces<PaginatedResponse<CoreCustomerSummaryResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status401Unauthorized)
    .RequireAuthorization("forge.read");
```

**UI access:** `https://api.example.com/swagger/index.html`

---

## 10. Testing Requirements

### 10.1 Unit Test Structure (Services)

```csharp
[TestFixture]
public class CoreCustomerServiceTests
{
    private Mock<ForgeDbContext> _mockDb;
    private Mock<IFrappeDocTypeRepository> _mockFrappe;
    private Mock<ILogger<CoreCustomerService>> _mockLogger;
    private CoreCustomerService _service;

    [SetUp]
    public void Setup()
    {
        _mockDb = new Mock<ForgeDbContext>();
        _mockFrappe = new Mock<IFrappeDocTypeRepository>();
        _mockLogger = new Mock<ILogger<CoreCustomerService>>();

        _service = new CoreCustomerService(_mockDb.Object, _mockFrappe.Object, _mockLogger.Object);
    }

    [Test]
    public async Task CreateAsync_WithValidRequest_ReturnsCreatedCustomer()
    {
        // Arrange
        var request = new CreateCoreCustomerRequest
        {
            Name = "Test Corp",
            Email = "test@corp.com",
            Type = "Corporate"
        };

        var frappeResponse = new JObject { ["name"] = "cus-001" };
        _mockFrappe
            .Setup(f => f.CreateAsync("Customer", It.IsAny<JObject>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(frappeResponse);

        // Act
        var response = await _service.CreateAsync(request, CancellationToken.None);

        // Assert
        Assert.That(response.Name, Is.EqualTo("Test Corp"));
        Assert.That(response.Email, Is.EqualTo("test@corp.com"));

        _mockFrappe.Verify(
            f => f.CreateAsync("Customer", It.IsAny<JObject>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public void CreateAsync_WithInvalidEmail_ThrowsValidationException()
    {
        // Arrange
        var request = new CreateCoreCustomerRequest
        {
            Name = "Test",
            Email = "invalid-email",  // No @ sign
            Type = "Corporate"
        };

        // Act & Assert
        var ex = Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(request, CancellationToken.None));

        Assert.That(ex.Failures, Is.Not.Empty);
    }
}
```

### 10.2 Integration Test Structure (Endpoints)

```csharp
[TestFixture]
public class CoreCustomerEndpointsIntegrationTests : IAsyncLifetime
{
    private WebApplication _app;
    private HttpClient _client;
    private ForgeDbContext _db;

    public async Task InitializeAsync()
    {
        // Build test app with in-memory database
        var builder = WebApplication.CreateBuilder();

        // Use in-memory SQLite for testing
        builder.Services.AddDbContext<ForgeDbContext>(options =>
            options.UseSqlite("Data Source=:memory:"));

        // Add services
        builder.Services.AddScoped<ICoreCustomerService, CoreCustomerService>();

        _app = builder.Build();
        _app.MapCoreCustomerEndpoints();

        // Create schema
        _db = _app.Services.GetRequiredService<ForgeDbContext>();
        await _db.Database.EnsureCreatedAsync();

        _client = new HttpClient { BaseAddress = new Uri("http://localhost") };
    }

    [Test]
    public async Task ListCoreCustomers_ReturnsOkWithPagination()
    {
        // Arrange: Seed test data
        var customer1 = new CoreCustomer { Id = "cus-001", Name = "ACME", ... };
        var customer2 = new CoreCustomer { Id = "cus-002", Name = "Beta", ... };
        _db.CoreCustomers.AddRange(customer1, customer2);
        await _db.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync("/api/v1/core-customers?page=1&pageSize=20");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var content = await response.Content.ReadAsAsync<PaginatedResponse<CoreCustomerSummaryResponse>>();
        Assert.That(content.Items, Has.Count.EqualTo(2));
        Assert.That(content.Pagination.Total, Is.EqualTo(2));
    }

    [Test]
    public async Task CreateCoreCustomer_WithValidRequest_Returns201Created()
    {
        // Arrange
        var request = new CreateCoreCustomerRequest
        {
            Name = "New Corp",
            Email = "new@corp.com",
            Type = "Corporate"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/core-customers", request);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Headers.Location?.ToString(), Does.Contain("/api/v1/core-customers/"));

        var result = await response.Content.ReadAsAsync<CoreCustomerResponse>();
        Assert.That(result.Name, Is.EqualTo("New Corp"));
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        _app?.Dispose();
        _client?.Dispose();
        await _db.Database.EnsureDeletedAsync();
        _db?.Dispose();
    }
}
```

### 10.3 Mocking Patterns

**Mock Frappe repository:**

```csharp
var mockFrappe = new Mock<IFrappeDocTypeRepository>();

// Setup successful creation
mockFrappe
    .Setup(f => f.CreateAsync(
        "Customer",
        It.IsAny<JObject>(),
        It.IsAny<CancellationToken>()))
    .ReturnsAsync(new JObject { ["name"] = "cus-001" });

// Setup Frappe validation error
mockFrappe
    .Setup(f => f.CreateAsync(
        "Customer",
        It.Is<JObject>(j => j["email_id"]?.ToString() == "invalid"),
        It.IsAny<CancellationToken>()))
    .ThrowsAsync(new FrappeValidationException("Email must be unique"));

// Setup service (should throw)
_service = new CoreCustomerService(_mockDb.Object, mockFrappe.Object, _mockLogger.Object);

var ex = Assert.ThrowsAsync<ValidationException>(
    () => _service.CreateAsync(request, CancellationToken.None));
```

### 10.4 Tenant Isolation Tests

```csharp
[Test]
public async Task GetCoreCustomer_WithDifferentVertical_Returns404()
{
    // Arrange: Customer belongs to vertical A
    var verticalA = new Vertical { Id = Guid.NewGuid(), Slug = "vertical-a", ... };
    var customerInA = new CoreCustomer { Id = "cus-001", VerticalId = verticalA.Id, ... };

    _db.Verticals.Add(verticalA);
    _db.CoreCustomers.Add(customerInA);
    await _db.SaveChangesAsync();

    // Act: Try to access from vertical B
    var response = await _client.GetAsync("/api/v1/verticals/vertical-b/core-customers/cus-001");

    // Assert: 404, not 200 (tenant isolation enforced)
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
}
```

### 10.5 Authorization Tests

```csharp
[Test]
public async Task CreateCoreCustomer_WithoutAdminScope_Returns403Forbidden()
{
    // Arrange: Request with "read" scope only
    var request = new CreateCoreCustomerRequest { ... };

    var client = new HttpClient();
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token_with_read_scope);

    // Act
    var response = await client.PostAsJsonAsync("/api/v1/core-customers", request);

    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
}

[Test]
public async Task ListCoreCustomers_WithoutToken_Returns401Unauthorized()
{
    // Arrange: No Authorization header
    var client = new HttpClient();  // No default auth header

    // Act
    var response = await client.GetAsync("/api/v1/core-customers");

    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
}
```

---

## 11. Naming Conventions

### 11.1 File and Folder Naming

| Component | File | Folder |
|-----------|------|--------|
| **Entity class** | `CoreCustomer.cs` | `Data/Entities/` |
| **Request DTO** | `CreateCoreCustomerRequest.cs` | `Models/Requests/` |
| **Update DTO** | `UpdateCoreCustomerRequest.cs` | `Models/Requests/` |
| **Response DTO** | `CoreCustomerResponse.cs` | `Models/Responses/` |
| **Summary DTO** | `CoreCustomerSummaryResponse.cs` | `Models/Responses/` |
| **Service interface** | `ICoreCustomerService.cs` | `Services/` |
| **Service impl** | `CoreCustomerService.cs` | `Services/` |
| **Validator** | `CoreCustomerRequestValidator.cs` | `Services/` |
| **Exception** | `CoreCustomerNameConflictException.cs` | `Services/` |
| **Endpoints** | `CoreCustomerEndpoints.cs` | `Endpoints/` |

### 11.2 Namespace Naming

```csharp
// Entity
namespace Pervaxis.Forge.Api.Data.Entities;
public class CoreCustomer { ... }

// Request DTO
namespace Pervaxis.Forge.Api.Models.Requests;
public record CreateCoreCustomerRequest { ... }

// Service
namespace Pervaxis.Forge.Api.Services;
public interface ICoreCustomerService { ... }
public class CoreCustomerService : ICoreCustomerService { ... }

// Endpoints
namespace Pervaxis.Forge.Api.Endpoints;
internal static class CoreCustomerEndpoints { ... }
```

### 11.3 Database Table and Column Naming

**Convention:** `snake_case` for tables and columns.

```csharp
modelBuilder.Entity<CoreCustomer>(e =>
{
    e.ToTable("core_customers");

    e.Property(c => c.Id).HasColumnName("id");
    e.Property(c => c.Name).HasColumnName("name");
    e.Property(c => c.Email).HasColumnName("email");
    e.Property(c => c.Type).HasColumnName("type");
    e.Property(c => c.Disabled).HasColumnName("disabled");
    e.Property(c => c.CreatedAt).HasColumnName("created_at");
    e.Property(c => c.UpdatedAt).HasColumnName("updated_at");
});
```

**SQL result:**

```sql
CREATE TABLE core_customers (
    id VARCHAR(100) PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    email VARCHAR(255) NOT NULL UNIQUE,
    type VARCHAR(50) NOT NULL,
    disabled BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

CREATE INDEX idx_core_customers_email ON core_customers(email);
```

---

## 12. Frappe Integration Pattern

### 12.1 HTTP Client Pattern for Frappe Calls

**Interface (abstraction):**

```csharp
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

**Implementation (HttpClient wrapper):**

```csharp
public sealed class FrappeDocTypeRepository(
    HttpClient httpClient,
    ILogger<FrappeDocTypeRepository> logger) : IFrappeDocTypeRepository
{
    public async Task<JObject> CreateAsync(
        string docTypeName,
        JObject fields,
        CancellationToken ct = default)
    {
        var payload = new StringContent(
            JsonConvert.SerializeObject(fields),
            Encoding.UTF8,
            "application/json");

        var response = await httpClient.PostAsync(
            $"{docTypeName}",
            payload,
            ct);

        if (!response.IsSuccessStatusCode)
            throw await FrappeErrorHandler.ThrowAsync(response, ct);

        var content = await response.Content.ReadAsStringAsync(ct);
        var result = JObject.Parse(content);

        logger.LogInformation(
            "Created Frappe {DocTypeName} {DocumentId}",
            docTypeName,
            result["name"]);

        return result;
    }

    // ... GetAsync, ListAsync, UpdateAsync, DeleteAsync ...
}
```

**Program.cs registration:**

```csharp
builder.Services.AddHttpClient<IFrappeDocTypeRepository, FrappeDocTypeRepository>(client =>
{
    var frappeBaseUrl = builder.Configuration["Frappe:BaseUrl"];
    client.BaseAddress = new Uri($"{frappeBaseUrl.TrimEnd('/')}/api/resource/");
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddHttpMessageHandler<FrappeAuthHandler>()      // Frappe authentication
.AddHttpMessageHandler<CorrelationIdHandler>();  // Propagate correlation ID
```

### 12.2 DocType Mapping Strategy

**Frappe field names → Forge entity properties:**

| Frappe Field | C# Property | Type | Notes |
|--------------|------------|------|-------|
| `name` | `Id` | string | Frappe document name (primary key) |
| `customer_name` | `Name` | string | Customer display name |
| `email_id` | `Email` | string | Email address |
| `customer_type` | `Type` | string | Individual, Corporate, etc. |
| `disabled` | `Disabled` | bool | Soft delete flag |
| `creation` | `CreatedAt` | DateTimeOffset | Frappe creation timestamp |
| `modified` | `UpdatedAt` | DateTimeOffset | Frappe modification timestamp |

**Mapping code:**

```csharp
// Forge entity → Frappe fields (for POST/PUT)
var frappeFields = new JObject
{
    ["customer_name"] = entity.Name,
    ["email_id"] = entity.Email,
    ["customer_type"] = entity.Type,
    ["disabled"] = entity.Disabled ? 1 : 0  // Frappe uses 1/0 for booleans
};

await frappeRepository.CreateAsync("Customer", frappeFields, ct);

// Frappe response → Forge entity (for GET)
private static CoreCustomer MapFromFrappe(JObject frappeRecord)
    => new()
    {
        Id = frappeRecord["name"]!.ToString(),
        Name = frappeRecord["customer_name"]!.ToString(),
        Email = frappeRecord["email_id"]!.ToString(),
        Type = frappeRecord["customer_type"]!.ToString(),
        Disabled = frappeRecord["disabled"]?.Value<int>() == 1,
        CreatedAt = DateTime.Parse(frappeRecord["creation"]!.ToString(), culture: CultureInfo.InvariantCulture),
        UpdatedAt = DateTime.Parse(frappeRecord["modified"]!.ToString(), culture: CultureInfo.InvariantCulture)
    };
```

### 12.3 Tenant/Site Boundaries

**Frappe multi-tenancy strategy:**

Each vertical has its own Frappe site:
- `site1.erp.example.com` → Vertical A
- `site2.erp.example.com` → Vertical B

**Routing:**

```csharp
// Service stores Frappe site URL per vertical
public class Vertical
{
    public string FrappeSiteUrl { get; set; }  // e.g., "https://site1.erp.example.com"
}

// When creating customer, use vertical's Frappe site
public async Task<CoreCustomerResponse> CreateAsync(
    string verticalSlug,
    CreateCoreCustomerRequest request,
    CancellationToken ct = default)
{
    var vertical = await db.Verticals
        .FirstOrDefaultAsync(v => v.Slug == verticalSlug, ct)
        ?? throw new VerticalNotFoundException(verticalSlug);

    // Use tenant-specific HTTP client
    var siteSpecificClient = _httpClientFactory.CreateClient(vertical.FrappeSiteUrl);

    var frappeRecord = await _frappeRepository.CreateAsync("Customer", fields, ct);
    // ...
}
```

### 12.4 Error Translation: Frappe Errors → BFF 4xx/5xx

**Frappe error responses:**

```json
{
  "exc": "frappe.exceptions.ValidationError",
  "exc_type": "ValidationError",
  "message": "Email must be unique"
}
```

**FrappeErrorHandler.cs:**

```csharp
public static class FrappeErrorHandler
{
    public static async Task ThrowAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var content = await response.Content.ReadAsStringAsync(ct);

        var errorResponse = JObject.Parse(content);
        var exceptionType = errorResponse["exc_type"]?.ToString();
        var message = errorResponse["message"]?.ToString() ?? "Unknown Frappe error";

        throw exceptionType switch
        {
            "ValidationError" =>
                new FrappeValidationException(message),

            "DoesNotExistError" =>
                new EntityNotFoundException(typeof(object), "frappe-doctype"),

            "PermissionError" =>
                new UnauthorizedAccessException($"Frappe permission denied: {message}"),

            _ => new HttpRequestException(
                $"Frappe error ({response.StatusCode}): {message}",
                null,
                response.StatusCode)
        };
    }
}

// Custom exception
public class FrappeValidationException(string message) : Exception(message);
```

**Service catches and maps:**

```csharp
try
{
    await _frappeRepository.CreateAsync("Customer", fields, ct);
}
catch (FrappeValidationException ex)
{
    // Map to Forge ValidationException
    throw new ValidationException(new[]
    {
        new ValidationFailure("frappe", ex.Message)
    });
}
```

---

## 13. Security Checklist

### 13.1 Input Validation on Every Endpoint

**Checklist:**

- [ ] Request DTO is defined (not JObject or dynamic)
- [ ] Validator class exists (`VerticalRequestValidator`, etc.)
- [ ] Validation happens before database query: `if (failures.Count > 0) throw new ValidationException(failures);`
- [ ] Regex patterns are compiled and accurate
- [ ] Length limits enforced (e.g., max 255 chars for names)
- [ ] Required fields checked (never assume presence)
- [ ] Enum values validated (only "Individual" or "Corporate", not arbitrary strings)

**Example audit:**

```csharp
// Good ✓
var failures = CoreCustomerRequestValidator.Validate(request);
if (failures.Count > 0) throw new ValidationException(failures);

// Bad ✗
var customer = new CoreCustomer { Name = request.Name, Email = request.Email };  // No validation
db.CoreCustomers.Add(customer);
```

### 13.2 SQL Injection Prevention (Parameterized EF Core)

**Checklist:**

- [ ] All queries use EF Core (no raw SQL)
- [ ] No string interpolation in LINQ queries: `query.Where(c => c.Name == name)` ✓
- [ ] If raw SQL required: `FromSqlInterpolated($"SELECT * FROM ... WHERE name = {name}")` with `FromSql Parameter`
- [ ] Parameter names never come from user input

**Example audit:**

```csharp
// Good ✓
var customers = await db.CoreCustomers
    .Where(c => c.Name == userProvidedName)
    .ToListAsync(ct);

// Bad ✗
var sql = $"SELECT * FROM core_customers WHERE name = '{userProvidedName}'";
var customers = db.CoreCustomers.FromSqlRaw(sql).ToList();
```

### 13.3 Authorization on Every Resource-Level Operation

**Checklist:**

- [ ] Every endpoint has `.RequireAuthorization(scope)`
- [ ] Read-only endpoints require `forge.read`
- [ ] Write endpoints require `forge.admin` or `forge.push`
- [ ] Resource-level checks enforce tenant boundary (e.g., `v => v.Slug == slug && v.IsActive`)
- [ ] No bypass for authenticated users (must check scopes)

**Example audit:**

```csharp
// Good ✓
group.MapDelete("/{id}", DeleteCustomer)
    .RequireAuthorization("forge.admin");

// Bad ✗
group.MapDelete("/{id}", DeleteCustomer)
    .RequireAuthorization();  // Any authenticated user
```

### 13.4 Cross-Tenant Data Isolation

**Checklist:**

- [ ] Vertical slug in URL path (not query parameter or header)
- [ ] Service queries always filter by vertical: `.Where(c => c.VerticalId == vertical.Id)`
- [ ] Integration tests verify cross-tenant isolation (get customer from vertical A while logged in as vertical B → 404)
- [ ] Never trust JWT tenant claim; verify via URL and database

**Example audit:**

```csharp
// Good ✓
var vertical = await db.Verticals.FirstOrDefaultAsync(v => v.Slug == slug);
var customer = await db.CoreCustomers
    .Where(c => c.VerticalId == vertical.Id && c.Id == id)
    .FirstOrDefaultAsync(ct);

// Bad ✗
var customer = await db.CoreCustomers.FindAsync(id);  // No tenant filter
```

### 13.5 Secrets Never Logged

**Checklist:**

- [ ] API keys, passwords, tokens never logged
- [ ] Request/response bodies not logged (may contain sensitive data)
- [ ] Frappe credentials only logged as "[REDACTED]"
- [ ] Error messages don't reveal internal paths or database details

**Example audit:**

```csharp
// Good ✓
_logger.LogInformation("Creating customer {CustomerName}", request.Name);  // Safe

// Bad ✗
_logger.LogInformation("Creating customer {Request}", JsonConvert.SerializeObject(request));
// If request contains credit card, it's now in logs
```

### 13.6 Rate Limiting Enabled

**Checklist:**

- [ ] `ForgeRateLimitingOptions.Enabled = true` in appsettings
- [ ] Rate limit enforced per user or IP address
- [ ] Permit limit appropriate for use case (e.g., 100 req/min for most endpoints)
- [ ] 429 status code returned on exceeded limit

### 13.7 HTTPS Enforcement

**Checklist:**

- [ ] All endpoints use HTTPS in production
- [ ] `app.UseHttpsRedirection()` configured
- [ ] HSTS headers set (Strict-Transport-Security)
- [ ] No sensitive data in query strings (use POST body instead)

### 13.8 CORS Properly Configured

**Checklist:**

- [ ] CORS policy defined with explicit allowed origins
- [ ] No wildcard `*` in production (only localhost in dev)
- [ ] Credentials passed with `AllowAnyHeader()` and `AllowAnyMethod()` only if necessary
- [ ] Preflight requests handled correctly

**Example:**

```csharp
builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Forge:Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:4200"];  // Dev default

    options.AddPolicy("ForgeUi", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});
```

---

**End of Specification**
