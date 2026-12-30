# BFF Generator Instructions
**Complete Guide for Generating Perpaxis Forge BFF CRUD Modules**

**Reference:** `BFF_GENERATOR_LEARNINGS.md`, `BFF_GENERATOR_VALIDATION_CHECKLIST.md`, `BFF_DOMAIN_PATTERN_REFERENCE.md`  
**Used by:** print-full-stack-generator-orchestrator, human reviewers  
**Last Updated:** 2026-12-26

---

## Overview

This guide provides step-by-step instructions for generating a complete BFF CRUD module that:
- Compiles cleanly (0 errors, 0 warnings)
- Follows Perpaxis architecture patterns with **Module.cs orchestrator + Core sub-module**
- Matches Workspace domain structure (reference implementation)
- Requires no post-generation manual fixes

**Estimated generation time:** 2-3 minutes  
**Post-generation fixes required:** 0 (goal: 1-shot success)

---

## Table of Contents

1. [Domain Structure (MANDATORY)](#1-domain-structure-mandatory)
2. [Pre-Generation Setup](#2-pre-generation-setup)
3. [Generation Steps](#3-generation-steps)
4. [File Generation Specifications](#4-file-generation-specifications)
5. [Validation & Build](#5-validation--build)
6. [Quick Reference](#6-quick-reference)

---

## 1. Domain Structure (MANDATORY)

**EVERY generated BFF domain MUST follow this hierarchy. This is not optional.**

### 1.1 Structure Pattern

```
Domains/
└── {Entity}Plural/                                 ← e.g., Employees
    ├── {Entity}PluralModule.cs                    ← DOMAIN ORCHESTRATOR
    └── Core/                                      ← PRIMARY FEATURE SUB-MODULE
        ├── Controllers/
        │   └── {Entity}PluralController.cs
        ├── Services/
        │   ├── I{Entity}Service.cs
        │   └── {Entity}Service.cs
        ├── Data/
        │   ├── Repositories/
        │   │   ├── I{Entity}Repository.cs
        │   │   └── {Entity}Repository.cs
        │   ├── Entities/
        │   │   └── {Entity}.cs
        │   └── Configurations/
        │       └── {Entity}Configuration.cs
        ├── Contracts/
        │   ├── Requests/
        │   │   ├── Create{Entity}Request.cs
        │   │   ├── Update{Entity}Request.cs
        │   │   └── List{Entity}PluralRequest.cs
        │   └── Responses/
        │       ├── {Entity}Response.cs
        │       └── {Entity}PageResponse.cs
        ├── Constants/
        │   └── {Entity}Constants.cs
        └── Validators/
            ├── Create{Entity}Validator.cs
            ├── Update{Entity}Validator.cs
            └── List{Entity}PluralValidator.cs
```

### 1.2 Module.cs (Domain Orchestrator)

**File:** `Domains/{EntityPlural}/{EntityPlural}Module.cs`  
**Must be at domain root (NOT inside Core/)**

**Template:**
```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pervaxis.Forge.Contracts.V1;
using Pervaxis.Fit.FiatPuntoApi.Domains.{EntityPlural}.Core.Chat;
using Pervaxis.Fit.FiatPuntoApi.Domains.{EntityPlural}.Core.Controllers;
using Pervaxis.Fit.FiatPuntoApi.Domains.{EntityPlural}.Core.Data.Repositories;
using Pervaxis.Fit.FiatPuntoApi.Domains.{EntityPlural}.Core.Services;
using Pervaxis.Fit.FiatPuntoApi.Domains.{EntityPlural}.Core.Validators;

namespace Pervaxis.Fit.FiatPuntoApi.Domains.{EntityPlural};

public sealed class {EntityPlural}Module : IDomainModule
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<I{Entity}Service, {Entity}Service>();
        services.AddScoped<I{Entity}Repository, {Entity}Repository>();
        services.AddScoped<Create{Entity}Validator>();
        services.AddScoped<Update{Entity}Validator>();
        services.AddScoped<List{EntityPlural}Validator>();
        // Add chat tools if applicable:
        // services.TryAddEnumerable(ServiceDescriptor.Scoped<IChatTool, {Entity}ChatTools.List{EntityPlural}>());
    }
}
```

**Rules:**
- Implements `IDomainModule` interface (required)
- Has `Register(IServiceCollection, IConfiguration)` method
- Registers all feature services with `AddScoped`
- Registers validators with `AddScoped`
- Uses `TryAddSingleton` for infrastructure (TimeProvider)
- Uses `TryAddEnumerable` + `ServiceDescriptor` for chat tools only
- Located at domain root, NOT inside Core/

### 1.3 Directory Creation

Before generating code, create ALL directories:

```powershell
mkdir -p Domains/{EntityPlural}/Core/Controllers
mkdir -p Domains/{EntityPlural}/Core/Services
mkdir -p Domains/{EntityPlural}/Core/Data/Repositories
mkdir -p Domains/{EntityPlural}/Core/Data/Entities
mkdir -p Domains/{EntityPlural}/Core/Data/Configurations
mkdir -p Domains/{EntityPlural}/Core/Contracts/Requests
mkdir -p Domains/{EntityPlural}/Core/Contracts/Responses
mkdir -p Domains/{EntityPlural}/Core/Constants
mkdir -p Domains/{EntityPlural}/Core/Validators
mkdir -p Domains/{EntityPlural}/Core/Chat
mkdir -p Domains/{EntityPlural}/Core/Mappings
```

---

## 2. Pre-Generation Setup

### 1.1 Input Validation

Before starting code generation, validate user input:

```csharp
var input = new {
    EntityName = "Supplier",        // Singular, PascalCase
    EntityPlural = "Suppliers",     // Plural, PascalCase
    ApiRoute = "/api/v1/suppliers", // Lowercase plural
    Fields = new[] {
        new { Name = "FirstName", Type = "string", Required = true },
        new { Name = "LastName", Type = "string", Required = true },
        new { Name = "Email", Type = "string", Required = true },
        new { Name = "PhoneNumber", Type = "string?", Required = false },
        new { Name = "Address", Type = "string?", Required = false },
        new { Name = "Status", Type = "string", Required = true, Values = new[] { "Active", "Inactive", "Suspended" } }
    }
};

// Validation
if (!input.EntityName[0].IsUpper()) throw new InvalidOperationException("EntityName must be PascalCase");
if (!input.EntityPlural[0].IsUpper()) throw new InvalidOperationException("EntityPlural must be PascalCase");
if (!input.ApiRoute.StartsWith("/api/v1/")) throw new InvalidOperationException("ApiRoute must start with /api/v1/");
if (input.Fields.Length < 3) throw new InvalidOperationException("Must have at least 3 fields");
```

### 1.2 Project Discovery

Scan the project to discover critical paths:

```csharp
var projectRoot = "c:\\...\\fiat-punto-bff";
var srcPath = Path.Combine(projectRoot, "src", "Pervaxis.Fit.FiatPuntoApi");

// Discover DbContext
var dbContextPath = FindFile(srcPath, "*DbContext.cs");
var dbContextNamespace = ExtractNamespace(dbContextPath);
// Expected: "Pervaxis.Fit.FiatPuntoApi.Platform.Data"

// Verify project namespace
var projectNamespace = ExtractProjectNamespace(srcPath);
// Expected: "Pervaxis.Fit.FiatPuntoApi" (NOT "Perpaxis")

// Load Customer domain as reference
var customerDomainPath = Path.Combine(srcPath, "Domains", "Customers");
var customerService = LoadInterface(Path.Combine(customerDomainPath, "Services", "ICustomerService.cs"));
var customerRepository = LoadInterface(Path.Combine(customerDomainPath, "Data", "Repositories", "ICustomerRepository.cs"));
var customerController = LoadFile(Path.Combine(customerDomainPath, "Controllers", "CustomersController.cs"));
```

### 1.3 Directory Setup

Create the target domain structure:

```bash
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers/Constants
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers/Contracts/Requests
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers/Contracts/Responses
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers/Data/Entities
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers/Data/Repositories
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers/Services
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers/Mappings
mkdir -p src/Pervaxis.Fit.FiatPuntoApi/Domains/Suppliers/Controllers
```

---

## 2. Generation Steps

### Step 1: Generate Namespace (All Files)

**Rule:** Every generated file MUST use correct namespace based on file location.

**Pattern:**
```
File location: Domains/Suppliers/Contracts/Responses/SupplierResponse.cs
✅ Namespace: Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses

File location: Domains/Suppliers/Data/Repositories/SupplierRepository.cs
✅ Namespace: Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Repositories
```

**Template validation:**
```csharp
string GetExpectedNamespace(string filePath, string entityPlural)
{
    var parts = filePath.Split(Path.DirectorySeparatorChar);
    var fromDomains = Array.IndexOf(parts, "Domains");
    var relateTo = parts.Skip(fromDomains + 1);
    return $"Pervaxis.Fit.FiatPuntoApi.Domains.{entityPlural}." + 
           string.Join(".", relateTo.Where(p => p != Path.GetFileName(filePath)));
}
```

### Step 2: Generate Constants File (1 file)

**File:** `Domains/Suppliers/Constants/SupplierStatus.cs`

**Content:**
```csharp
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

namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Constants;

public static class SupplierStatus
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";
    public const string Suspended = "Suspended";

    public static readonly string[] ValidStatuses = [Active, Inactive, Suspended];
}
```

**Rules:**
- Include license header (all files)
- Use `public static class`
- One constant per status
- Include `ValidStatuses` array for validation

### Step 3: Generate Entity (1 file)

**File:** `Domains/Suppliers/Data/Entities/Supplier.cs`

**Content:**
```csharp
/*
 *** License header (28 lines) ***
 */

namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Entities;

public sealed class Supplier
{
    public required Guid Id { get; init; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public required string Status { get; set; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; set; }
    public required Guid Version { get; set; }
    public required Guid TenantId { get; init; }
}
```

**Rules:**
- Use `sealed class` (no inheritance)
- All fields use `required` or `?` (no uninitialized fields)
- Id, CreatedAt, TenantId: `init` only (immutable)
- FirstName, LastName, Email, Status, UpdatedAt, Version: `set` allowed (mutable)
- PhoneNumber, Address: `?` nullable (optional)
- Use modern C# (nullable reference types enabled)

### Step 4: Generate Contracts (5 files)

#### 4.1 CreateSupplierRequest

**File:** `Domains/Suppliers/Contracts/Requests/CreateSupplierRequest.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Requests;

public sealed record CreateSupplierRequest
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Address { get; init; }
    public required string Status { get; init; }
}
```

**Rules:**
- Use `record` (not class)
- All properties use `{ get; init; }` (immutable)
- Required properties: FirstName, LastName, Email, Status
- Optional properties: PhoneNumber, Address

#### 4.2 UpdateSupplierRequest

**File:** `Domains/Suppliers/Contracts/Requests/UpdateSupplierRequest.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Requests;

public sealed record UpdateSupplierRequest
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Address { get; init; }
    public required string Status { get; init; }
}
```

**Rules:**
- Same as Create request
- Do NOT make properties optional (they're required for the update)
- Version matching handled by controller (If-Match header)

#### 4.3 ListSuppliersRequest

**File:** `Domains/Suppliers/Contracts/Requests/ListSuppliersRequest.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Requests;

public sealed record ListSuppliersRequest
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Status { get; init; }
}
```

**Rules:**
- Provide defaults: Page=1, PageSize=20
- Status is optional filter

#### 4.4 SupplierResponse

**File:** `Domains/Suppliers/Contracts/Responses/SupplierResponse.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses;

public sealed record SupplierResponse
{
    public required Guid Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Address { get; init; }
    public required string Status { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; init; }
    public required Guid Version { get; init; }
}
```

**Rules:**
- Include Version field (for ETag/If-Match handling)
- Include timestamps (CreatedAt, UpdatedAt)
- Do NOT include TenantId (not sent to client)

#### 4.5 SupplierPageResponse

**File:** `Domains/Suppliers/Contracts/Responses/SupplierPageResponse.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses;

public sealed record SupplierPageResponse
{
    public required IEnumerable<SupplierResponse> Items { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public required bool HasMore { get; init; }
}
```

**Rules:**
- Include HasMore for client-side pagination
- Immutable record

### Step 5: Generate Repository (2 files)

#### 5.1 ISupplierRepository

**File:** `Domains/Suppliers/Data/Repositories/ISupplierRepository.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Repositories;

using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Entities;

public interface ISupplierRepository
{
    Task<Supplier?> GetByIdAsync(Guid id);
    Task<(IEnumerable<Supplier> Items, int Total)> ListAsync(int page, int pageSize, string? status = null);
    Task<Supplier?> GetByEmailAsync(string email);
    Task AddAsync(Supplier supplier);
    Task UpdateAsync(Supplier supplier);
    Task DeleteAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
}
```

**🚨 CRITICAL RULES:**
- NO `Guid tenantId` parameters
- NO `CancellationToken` parameters
- Tenant extraction handled at DbContext/middleware level
- Methods work with Supplier entity, not DTOs

#### 5.2 SupplierRepository Implementation

**File:** `Domains/Suppliers/Data/Repositories/SupplierRepository.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Repositories;

using Microsoft.EntityFrameworkCore;
using Pervaxis.Fit.FiatPuntoApi.Platform.Data;        // ✅ CORRECT PATH
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Entities;

public sealed class SupplierRepository : ISupplierRepository
{
    private readonly FiatPuntoApiServiceDbContext _context;

    public SupplierRepository(FiatPuntoApiServiceDbContext context)
    {
        _context = context;
    }

    public async Task<Supplier?> GetByIdAsync(Guid id)
    {
        return await _context.Set<Supplier>()
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<(IEnumerable<Supplier> Items, int Total)> ListAsync(int page, int pageSize, string? status = null)
    {
        var query = _context.Set<Supplier>().AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(s => s.Status == status);
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(s => s.FirstName)
            .ThenBy(s => s.LastName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<Supplier?> GetByEmailAsync(string email)
    {
        return await _context.Set<Supplier>()
            .FirstOrDefaultAsync(s => s.Email == email);
    }

    public async Task AddAsync(Supplier supplier)
    {
        await _context.Set<Supplier>().AddAsync(supplier);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Supplier supplier)
    {
        _context.Set<Supplier>().Update(supplier);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var supplier = await GetByIdAsync(id);
        if (supplier != null)
        {
            _context.Set<Supplier>().Remove(supplier);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(Guid id)
    {
        return await _context.Set<Supplier>()
            .AnyAsync(s => s.Id == id);
    }
}
```

**🚨 CRITICAL RULES:**
- Import DbContext from: `Pervaxis.Fit.FiatPuntoApi.Platform.Data` (NOT `.Data`)
- Use `_context.Set<Supplier>()` for all queries
- Call `SaveChangesAsync()` after Add/Update/Delete
- Sorting: FirstName → LastName (consistent order)
- Status filtering optional

### Step 6: Generate Service (2 files)

#### 6.1 ISupplierService

**File:** `Domains/Suppliers/Services/ISupplierService.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Services;

using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Requests;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses;

public interface ISupplierService
{
    Task<SupplierResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<SupplierPageResponse> ListAsync(ListSuppliersRequest request, CancellationToken cancellationToken);
    Task<SupplierResponse> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken);
    Task<SupplierResponse?> UpdateAsync(Guid id, Guid expectedVersion, UpdateSupplierRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, Guid expectedVersion, CancellationToken cancellationToken);
}
```

**🚨 CRITICAL RULES:**
- NO `Guid tenantId` parameters
- ALL methods have `CancellationToken cancellationToken`
- Accept Request objects (ListSuppliersRequest, CreateSupplierRequest, etc.)
- Update/Delete methods accept `Guid expectedVersion` for optimistic locking
- Return Response objects (SupplierResponse, SupplierPageResponse)

#### 6.2 SupplierService Implementation

**File:** `Domains/Suppliers/Services/SupplierService.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Services;

using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Repositories;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Entities;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Requests;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Mappings;

public sealed class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _repository;

    public SupplierService(ISupplierRepository repository)
    {
        _repository = repository;
    }

    public async Task<SupplierResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var supplier = await _repository.GetByIdAsync(id);
        return supplier == null ? null : SupplierMappings.ToResponse(supplier);
    }

    public async Task<SupplierPageResponse> ListAsync(ListSuppliersRequest request, CancellationToken cancellationToken)
    {
        var page = request.Page > 0 ? request.Page : 1;
        var pageSize = request.PageSize > 0 ? request.PageSize : 20;
        
        var (items, total) = await _repository.ListAsync(page, pageSize, request.Status);
        return new SupplierPageResponse
        {
            Items = items.Select(SupplierMappings.ToResponse).ToList(),
            Page = page,
            PageSize = pageSize,
            HasMore = (page * pageSize) < total,
        };
    }

    public async Task<SupplierResponse> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            Address = request.Address,
            Status = request.Status,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Version = Guid.NewGuid(),
            TenantId = Guid.Empty,  // Extracted at middleware level
        };

        await _repository.AddAsync(supplier);
        return SupplierMappings.ToResponse(supplier);
    }

    public async Task<SupplierResponse?> UpdateAsync(Guid id, Guid expectedVersion, UpdateSupplierRequest request, CancellationToken cancellationToken)
    {
        var supplier = await _repository.GetByIdAsync(id);
        if (supplier == null) return null;

        if (supplier.Version != expectedVersion) return null;  // Version mismatch

        supplier.FirstName = request.FirstName;
        supplier.LastName = request.LastName;
        supplier.Email = request.Email;
        supplier.PhoneNumber = request.PhoneNumber;
        supplier.Address = request.Address;
        supplier.Status = request.Status;
        supplier.UpdatedAt = DateTime.UtcNow;
        supplier.Version = Guid.NewGuid();

        await _repository.UpdateAsync(supplier);
        return SupplierMappings.ToResponse(supplier);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid expectedVersion, CancellationToken cancellationToken)
    {
        var supplier = await _repository.GetByIdAsync(id);
        if (supplier == null) return false;

        if (supplier.Version != expectedVersion) return false;  // Version mismatch

        await _repository.DeleteAsync(id);
        return true;
    }
}
```

**Rules:**
- Thin service: minimal logic, delegates to repository
- Mapping uses `SupplierMappings` static class
- Version validation for Update/Delete (optimistic locking)
- TenantId set to Guid.Empty (will be overridden at middleware)

### Step 7: Generate Mappings (1 file)

**File:** `Domains/Suppliers/Mappings/SupplierMappings.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Mappings;

using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Entities;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses;

public static class SupplierMappings
{
    public static SupplierResponse ToResponse(Supplier supplier)
    {
        return new SupplierResponse
        {
            Id = supplier.Id,
            FirstName = supplier.FirstName,
            LastName = supplier.LastName,
            Email = supplier.Email,
            PhoneNumber = supplier.PhoneNumber,
            Address = supplier.Address,
            Status = supplier.Status,
            CreatedAt = supplier.CreatedAt,
            UpdatedAt = supplier.UpdatedAt,
            Version = supplier.Version,
        };
    }
}
```

**Rules:**
- Static class with static methods
- One method per entity→response mapping
- Do NOT include TenantId in response

### Step 8: Generate Controller (1 file)

**File:** `Domains/Suppliers/Controllers/SuppliersController.cs`

```csharp
namespace Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Services;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Requests;

[ApiController]
[Route("api/v1/suppliers")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SuppliersController(ISupplierService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        if (Request.Query.Count != 0) return BadRequest("Query parameters not allowed.");
        var result = await service.CreateAsync(request, cancellationToken);
        Response.Headers.ETag = $"\"{result.Version:N}\"";
        return Created($"/api/v1/suppliers/{result.Id:D}", result);
    }

    [HttpGet]
    public async Task<IActionResult> ListAsync([FromQuery] ListSuppliersRequest request, CancellationToken cancellationToken)
    {
        var validParams = new[] { "page", "pageSize", "status" };
        if (Request.Query.Any(p => !validParams.Contains(p.Key))) return BadRequest("Invalid query parameters.");
        return Ok(await service.ListAsync(request, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (Request.Query.Count != 0) return BadRequest("Query parameters not allowed.");
        var result = await service.GetByIdAsync(id, cancellationToken);
        if (result is null) return NotFound();
        Response.Headers.ETag = $"\"{result.Version:N}\"";
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(SupplierResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(428)]
    public async Task<IActionResult> UpdateAsync(Guid id, [FromBody] UpdateSupplierRequest request, CancellationToken cancellationToken)
    {
        if (Request.Query.Count != 0) return BadRequest("Query parameters not allowed.");
        
        var ifMatch = Request.Headers.IfMatch.FirstOrDefault();
        if (string.IsNullOrEmpty(ifMatch)) return StatusCode(428, "If-Match header required.");
        
        var version = Guid.TryParse(ifMatch.Trim('"'), out var v) ? v : Guid.Empty;
        if (version == Guid.Empty) return BadRequest("Invalid If-Match format.");

        var supplier = await service.UpdateAsync(id, version, request, cancellationToken);
        if (supplier is null) return NotFound();
        
        Response.Headers.ETag = $"\"{supplier.Version:N}\"";
        return Ok(supplier);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var ifMatch = Request.Headers.IfMatch.FirstOrDefault();
        if (string.IsNullOrEmpty(ifMatch)) return StatusCode(428, "If-Match header required.");
        
        var version = Guid.TryParse(ifMatch.Trim('"'), out var v) ? v : Guid.Empty;
        if (version == Guid.Empty) return BadRequest("Invalid If-Match format.");

        var success = await service.DeleteAsync(id, version, cancellationToken);
        if (!success) return NotFound();
        
        return NoContent();
    }
}
```

**🚨 CRITICAL RULES:**

**Class declaration:**
- Use property injection: `SuppliersController(ISupplierService service)`
- NO `ValidatedUserContext` injection
- Include attributes:
  - `[ApiController]`
  - `[Route("api/v1/[entity]s")]`
  - `[Authorize]`
  - `[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]`

**GET endpoints:**
- Validate query parameters
- Return ETag header
- Return 404 if not found

**POST endpoint:**
- Return 201 Created with ETag header
- Full URL in Location header

**PUT endpoint:**
- Require If-Match header (return 428 if missing)
- Parse version from If-Match
- Return ETag header
- Include `[ProducesResponseType]` attributes
- Return 412 on version mismatch

**DELETE endpoint:**
- Require If-Match header
- Return 204 NoContent on success

---

## 3. File Generation Specifications

### Summary Table

| Component | Files | Required | Key Dependencies |
|-----------|-------|----------|------------------|
| Constants | 1 | ✅ | None |
| Entity | 1 | ✅ | DbContext |
| Contracts | 5 | ✅ | None |
| Repository | 2 | ✅ | DbContext, Entity |
| Service | 2 | ✅ | Repository, Contracts |
| Mappings | 1 | ✅ | Entity, Response |
| Controller | 1 | ✅ | Service |
| **Total** | **13** | | |

### Critical Import Paths (Namespace Rules)

**DbContext import (Repository only):**
```csharp
using Pervaxis.Fit.FiatPuntoApi.Platform.Data;  // ✅ CORRECT
using Pervaxis.Fit.FiatPuntoApi.Data;           // ❌ WRONG
```

**Entity import (Repository & Mappings):**
```csharp
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Entities;
```

**Service import (Controller):**
```csharp
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Services;
```

**Contracts import (Controller & Service):**
```csharp
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Requests;
using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses;
```

---

## 4. Validation & Build

### Pre-Build Validation

Run all checks from `BFF_GENERATOR_VALIDATION_CHECKLIST.md` section "Code Generation Checks":
- [ ] File count correct (13 files)
- [ ] Namespace validation (all files)
- [ ] Import path validation (all files)
- [ ] Service interface validation
- [ ] Repository interface validation
- [ ] Controller validation
- [ ] Service implementation validation
- [ ] Repository implementation validation
- [ ] Entity validation

### Build & Test

```bash
cd C:\Anand\Practices\Play Around\frappe\fiat-punto-bff

# Build
dotnet build 2>&1 | tee build.log

# Expected output:
# Build succeeded.
#     0 Warning(s)
#     0 Error(s)
```

### Post-Build Validation

- [ ] 0 compilation errors
- [ ] 0 warnings
- [ ] DLL generated: `bin/Debug/net10.0/Pervaxis.Bff.dll`
- [ ] No build artifacts in src/ folder

---

## 5. Quick Reference

### Namespace Pattern

```
File: Domains/{EntityPlural}/{Category}/{Subcategory}/{File}.cs
Namespace: Pervaxis.Fit.FiatPuntoApi.Domains.{EntityPlural}.{Category}.{Subcategory}

Example:
File: Domains/Suppliers/Data/Repositories/SupplierRepository.cs
Namespace: Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Repositories
```

### License Header (All Files)

```csharp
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
```

### Common Mistakes Checklist

- ❌ Namespace uses `Perpaxis` (typo) → ✅ Use `Pervaxis`
- ❌ DbContext imported from `.Data` → ✅ Import from `.Platform.Data`
- ❌ Service has `Guid tenantId` parameter → ✅ Remove it
- ❌ Repository has `Guid tenantId` parameter → ✅ Remove it
- ❌ Controller injects `ValidatedUserContext` → ✅ Remove it
- ❌ PUT/DELETE no If-Match handling → ✅ Add header validation
- ❌ Controller missing `[ResponseCache]` → ✅ Add it
- ❌ Service properties optional → ✅ Make required

---

**Last Updated:** 2026-12-26  
**Version:** 1.0  
**Next Review:** After next module generation  
**Owner:** Full-Stack Generation team

