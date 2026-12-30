# BFF Generator Validation Checklist
**Pre-Generation, Post-Generation, and Build Verification**

**Reference:** `BFF_GENERATOR_LEARNINGS.md`  
**Used by:** print-full-stack-generator-orchestrator, human reviewers

---

## ✅ PRE-GENERATION CHECKS

Run these before code generation starts.

### Project Structure
- [ ] Project root found at expected path
- [ ] DbContext discovered at `Platform/Data/FiatPuntoApiServiceDbContext.cs`
- [ ] DbContext namespace is `Pervaxis.Fit.FiatPuntoApi.Platform.Data` (not `Perpaxis`)
- [ ] Customer domain exists as reference at `Domains/Customers/`
- [ ] Target domain folder does NOT exist yet (or will be cleared)

### Configuration
- [ ] Entity name provided (singular, e.g., "Supplier")
- [ ] Entity plural name validated (e.g., "Suppliers")
- [ ] API route validated (e.g., `/api/v1/suppliers`)
- [ ] Project namespace is `Pervaxis.Fit.FiatPuntoApi` (not `Perpaxis`)

### Template Validation
- [ ] Customer domain service interface loaded successfully
- [ ] Customer domain repository interface loaded successfully
- [ ] Customer domain controller loaded successfully
- [ ] All 3 signatures extracted without errors

---

## ✅ CODE GENERATION CHECKS

Run these immediately after code generation, before compilation.

### File Count & Structure

Required files (must exist):

**Root config (1 file):**
- [ ] `Domains/[Entity]Plural/[Entity]Module.cs`

**Constants (1 file):**
- [ ] `Domains/[Entity]Plural/Constants/[Entity]Status.cs`

**Contracts (5 files):**
- [ ] `Domains/[Entity]Plural/Contracts/Requests/Create[Entity]Request.cs`
- [ ] `Domains/[Entity]Plural/Contracts/Requests/Update[Entity]Request.cs`
- [ ] `Domains/[Entity]Plural/Contracts/Requests/List[Entity]sRequest.cs`
- [ ] `Domains/[Entity]Plural/Contracts/Responses/[Entity]Response.cs`
- [ ] `Domains/[Entity]Plural/Contracts/Responses/[Entity]PageResponse.cs`

**Data Layer (4 files):**
- [ ] `Domains/[Entity]Plural/Data/Entities/[Entity].cs`
- [ ] `Domains/[Entity]Plural/Data/Repositories/I[Entity]Repository.cs`
- [ ] `Domains/[Entity]Plural/Data/Repositories/[Entity]Repository.cs`

**Service Layer (2 files):**
- [ ] `Domains/[Entity]Plural/Services/I[Entity]Service.cs`
- [ ] `Domains/[Entity]Plural/Services/[Entity]Service.cs`

**Mappings (1 file):**
- [ ] `Domains/[Entity]Plural/Mappings/[Entity]Mappings.cs`

**Controller (1 file):**
- [ ] `Domains/[Entity]Plural/Controllers/[Entity]sController.cs`

**Total: 17+ files required**

### Namespace Validation

For each generated file, verify:
- [ ] Namespace matches file path
- [ ] Namespace starts with `Pervaxis.Fit.FiatPuntoApi` (not `Perpaxis`)
- [ ] Namespace includes domain: `Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers`
- [ ] Namespace includes subfolder: `.Data.Repositories`, `.Contracts.Responses`, etc.

**Example validation:**
```csharp
File: Domains/Suppliers/Contracts/Responses/SupplierResponse.cs
✅ Expected namespace: Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses
✅ Actual namespace: Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Responses
```

### Import Path Validation

For each file, check all `using` statements:

**Repository files:**
- [ ] Import DbContext from: `using Pervaxis.Fit.FiatPuntoApi.Platform.Data;` (NOT `Data`)
- [ ] Import Entity from: `using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Entities;`

**Service files:**
- [ ] Import Repository from: `using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Data.Repositories;`
- [ ] Import Contracts from: `using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.*`
- [ ] No `using Perpaxis.*` (typo)

**Controller files:**
- [ ] Import Service from: `using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Services;`
- [ ] Import Contracts from: `using Pervaxis.Fit.FiatPuntoApi.Domains.Suppliers.Contracts.Requests;`
- [ ] No `using Perpaxis.*` (typo)

### Service Interface Validation

Check `ISupplierService.cs`:
- [ ] Method signature: `Task<SupplierResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);`
- [ ] Method signature: `Task<SupplierPageResponse> ListAsync(ListSuppliersRequest request, CancellationToken cancellationToken);`
- [ ] Method signature: `Task<SupplierResponse> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken);`
- [ ] Method signature: `Task<SupplierResponse?> UpdateAsync(Guid id, Guid expectedVersion, UpdateSupplierRequest request, CancellationToken cancellationToken);`
- [ ] Method signature: `Task<bool> DeleteAsync(Guid id, Guid expectedVersion, CancellationToken cancellationToken);`
- [ ] NO `Guid tenantId` parameters
- [ ] All methods have `CancellationToken cancellationToken` parameter

### Repository Interface Validation

Check `ISupplierRepository.cs`:
- [ ] Method signature: `Task<Supplier?> GetByIdAsync(Guid id);`
- [ ] Method signature: `Task<(IEnumerable<Supplier> Items, int Total)> ListAsync(int page, int pageSize, string? status = null);`
- [ ] Method signature: `Task<Supplier?> GetByEmailAsync(string email);`
- [ ] Method signature: `Task AddAsync(Supplier supplier);`
- [ ] Method signature: `Task UpdateAsync(Supplier supplier);`
- [ ] Method signature: `Task DeleteAsync(Guid id);`
- [ ] Method signature: `Task<bool> ExistsAsync(Guid id);`
- [ ] NO `Guid tenantId` parameters anywhere
- [ ] NO `CancellationToken` parameters (tenant extraction handles this)

### Controller Validation

Check `SuppliersController.cs`:
- [ ] Class declaration: `public sealed class SuppliersController(ISupplierService service) : ControllerBase`
- [ ] Has attribute: `[ApiController]`
- [ ] Has attribute: `[Route("api/v1/suppliers")]`
- [ ] Has attribute: `[Authorize]`
- [ ] Has attribute: `[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]`
- [ ] Constructor uses property injection (not field injection)
- [ ] No `ValidatedUserContext` injection

**GET endpoint (`ListAsync`):**
- [ ] Query parameter validation present
- [ ] Returns `Ok(await service.ListAsync(request, cancellationToken))`

**GET by ID endpoint (`GetAsync`):**
- [ ] Query parameter validation present
- [ ] Calls `service.GetByIdAsync(id, cancellationToken)`
- [ ] Returns 404 if null

**POST endpoint (`CreateAsync`):**
- [ ] Query parameter validation present
- [ ] Calls `service.CreateAsync(request, cancellationToken)`
- [ ] Sets ETag header: `Response.Headers.ETag = $"\"{result.Version:N}\"";`
- [ ] Returns 201 Created: `return Created($"/api/v1/suppliers/{result.Id:D}", result);`

**PUT endpoint (`UpdateAsync`):**
- [ ] Query parameter validation present
- [ ] Checks If-Match header present (returns 428 if missing)
- [ ] Parses version from If-Match: `Guid.TryParse(ifMatch.Trim('"'), out var v)`
- [ ] Calls `service.UpdateAsync(id, version, request, cancellationToken)`
- [ ] Sets ETag header on response
- [ ] Has attributes: `[ProducesResponseType(StatusCodes.Status412PreconditionFailed)]`

**DELETE endpoint (`DeleteAsync`):**
- [ ] Checks If-Match header present (returns 428 if missing)
- [ ] Parses version from If-Match
- [ ] Calls `service.DeleteAsync(id, version, cancellationToken)`
- [ ] Returns 204 NoContent on success

### Service Implementation Validation

Check `SupplierService.cs`:
- [ ] Injects `ISupplierRepository` via constructor
- [ ] No `ValidatedUserContext` injection
- [ ] `ListAsync` accepts `ListSuppliersRequest`, not scattered parameters
- [ ] `CreateAsync` accepts `CreateSupplierRequest`
- [ ] `UpdateAsync` accepts `UpdateSupplierRequest` and validates version
- [ ] `DeleteAsync` validates version before deletion
- [ ] All methods pass through to repository (service is thin)
- [ ] Uses `SupplierMappings` to convert entities to responses

### Repository Implementation Validation

Check `SupplierRepository.cs`:
- [ ] Injects `FiatPuntoApiServiceDbContext _context`
- [ ] DbContext import: `using Pervaxis.Fit.FiatPuntoApi.Platform.Data;`
- [ ] Uses `_context.Set<Supplier>()` for queries
- [ ] `ListAsync` uses `OrderBy(s => s.FirstName).ThenBy(s => s.LastName)`
- [ ] `ListAsync` applies optional status filter
- [ ] No explicit tenant parameter handling (tenant in DbContext)
- [ ] Calls `_context.SaveChangesAsync()` after Add/Update/Delete

### Entity Validation

Check `Supplier.cs` (Data/Entities):
- [ ] Has all required fields: Id, FirstName, LastName, Email, PhoneNumber, Address, Status, CreatedAt, UpdatedAt, Version, TenantId
- [ ] All fields have correct types
- [ ] Fields use `required` keyword where appropriate
- [ ] All properties use init/set syntax (not getters/setters)

---

## ✅ BUILD VERIFICATION CHECKS

Run these after code generation and before commit.

### Pre-Build
- [ ] Run `dotnet build` from fiat-punto-bff root directory
- [ ] No external dependencies added (verify no new NuGet packages)

### Build Success
- [ ] Build completes without errors (exit code 0)
- [ ] 0 compilation errors
- [ ] 0 warnings (or only pre-existing warnings)
- [ ] Build time reasonable (< 15 seconds)

### Build Output
- [ ] DLL generated: `bin/Debug/net10.0/Pervaxis.Bff.dll`
- [ ] No build artifacts in src/ folder (clean output)

### Post-Build Validation
- [ ] Run `dotnet test` to ensure tests still pass (if applicable)
- [ ] Run `dotnet build --configuration Release` to verify release build

---

## ✅ INTEGRATION CHECKS

Run these before final handoff.

### Database Migration
- [ ] Entity is registered in DbContext
- [ ] DbSet<Supplier> exists in FiatPuntoApiServiceDbContext
- [ ] No database migration needed (entity model only, no migration file)

### Dependency Injection
- [ ] Service is registered in startup configuration
- [ ] Repository is registered in startup configuration
- [ ] Controller can be instantiated via DI

### API Discovery
- [ ] Swagger/OpenAPI generates correctly
- [ ] Endpoints appear in API documentation
- [ ] Request/response schemas are correct

---

## 🚨 COMMON ISSUES TO CATCH

| Issue | How to Detect | How to Fix |
|-------|---------------|-----------|
| Namespace typo (Perpaxis) | Search for `Perpaxis` in all files | Replace with `Pervaxis` |
| Wrong DbContext path | Search for `using Pervaxis.Fit.FiatPuntoApi.Data;` | Replace with `Platform.Data` |
| TenantId in service signature | Service methods have `Guid tenantId` parameter | Remove parameter; extract at middleware |
| TenantId in repository signature | Repository methods have `Guid tenantId` parameter | Remove parameter; tenant in DbContext |
| Missing If-Match handling | PUT/DELETE methods don't check headers | Add header validation, return 428 |
| Missing ResponseCache | Controller class has no `[ResponseCache]` | Add to class declaration |
| Wrong import paths | Build fails with `CS0246: type not found` | Fix using statements |
| 4-level relative imports | (UI only) | Use 3 levels, not 4 |

---

## 📋 SIGN-OFF CHECKLIST

Before declaring generation complete:

- [ ] All pre-generation checks passed
- [ ] All code generation checks passed
- [ ] All build verification checks passed
- [ ] All integration checks passed
- [ ] 0 C# compilation errors
- [ ] 0 architecture mismatches vs. Customer domain
- [ ] README updated with new module location
- [ ] Generation completed in first attempt (no manual fixes)

---

**Last Updated:** 2026-12-26  
**Version:** 1.0  
**Owner:** Full-Stack Generation team  
**Next Review:** After next module generation
