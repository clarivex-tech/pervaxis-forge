# Full-Stack Generator - Pre-Delivery Validation Checklist

**Purpose**: Sub-agent validation before returning generated code  
**When to Run**: After code generation, before delivering to user  
**Success Criteria**: All 10 checks PASS

---

## Critical Issues from Employee Module Generation

### Issue #0: BFF Domain Structure Missing (BFF)
**Problem**: Generated BFF has flat structure without Module.cs or Core sub-module
**Files Affected**: Domain root structure  
**Expected Pattern**:
```
Domains/Employees/
├── EmployeesModule.cs                    ← DOMAIN ORCHESTRATOR
└── Core/
    ├── Controllers/
    ├── Services/
    ├── Data/
    ├── Contracts/
    ├── Constants/
    └── Validators/
```
**Validation**: 
- Check `Domains/{Entity}/{Entity}Module.cs` exists
- Check `Domains/{Entity}/Core/` directory exists
- Check all 6+ subdirectories inside Core/ populated
- Verify Module.cs implements `IDomainModule` interface

**Reference**: `docs/BFF_DOMAIN_PATTERN_REFERENCE.md`

---

### Issue #1: Template Literal Escaping (UI/Angular)
**Problem**: Scriban templates generate `\${variable}` instead of `${variable}`  
**Files Affected**: `*.api.ts`, `*.state.ts`, `*.component.ts`  
**Fix**: Search for `\$` and replace with `$` in all TypeScript files  
**Validation**:
```bash
grep -r '\${' src/app/domains/ | wc -l
# Should return 0
```

---

### Issue #2: HTML Self-Closing Tags (UI/Angular)
**Problem**: Generated templates have `<button />` which is invalid Angular syntax  
**Files Affected**: `*.component.html`  
**Fix**: Replace `<button />` with `<button></button>`, `<div />` with `</div>`, etc.  
**Validation**:
```bash
grep -r ' />' src/app/domains/ | wc -l
# Should return 0
```

---

### Issue #3: HttpClient Wrong Contract (UI)
**Problem**: Generated API service uses wrong interface (`DomainHttpResponseV1` instead of `DomainHttpV1`)  
**Files Affected**: `list/api/{entity}.api.ts`  
**Expected Pattern**:
```typescript
// WRONG:
private readonly http = inject(DomainHttpResponseV1);
this.http.get<DomainHttpResponseV1<Employee>>('...')

// RIGHT:
private readonly http = inject(DomainHttpV1);
this.http.getResponse<Employee>('...')
this.http.postResponse<Employee>(...)
this.http.putResponse<Employee>(...)
this.http.deleteResponse(...)
```
**Validation**: Search for `DomainHttpResponseV1` - should find 0 results

---

### Issue #4: C# String Interpolation Escaping (BFF)
**Problem**: Generated C# has `\$"message"` instead of `$"message"`  
**Files Affected**: `Services/*.cs`, `Controllers/*.cs`  
**Fix**: Replace `\$"` with `$"`  
**Validation**:
```powershell
Get-ChildItem src/Pervaxis.Fit.FiatPuntoApi -Recurse -Include "*.cs" | 
  Select-String '\$"' | wc -l
# Should return 0
```

---

### Issue #5: DbContext Namespace Mismatch (BFF)
**Problem**: Generated code references wrong DbContext namespace  
**Files Affected**: `Services/*.cs`, `Controllers/*.cs`  
**Expected**:
```csharp
// WRONG:
using Perpaxis.Fit.FiatPuntoApi.Infrastructure.Data.FiatPuntoDbContext;

// RIGHT:
using Perpaxis.Fit.FiatPuntoApi.Platform.Data;
```
**Validation**: Check namespace matches actual DbContext location

---

### Issue #6: Missing EF Core Entity Configuration (BFF)
**Problem**: Generated entities lack `IEntityTypeConfiguration<T>` configuration  
**Files Affected**: `Domains/{Entity}/Data/`  
**Expected File**: `{Entity}Configuration.cs`
```csharp
public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employees", "fiat_punto");
        builder.HasKey(e => e.Id);
        // ... all field mappings
    }
}
```
**Validation**: Grep for `IEntityTypeConfiguration` - should find 1+ matches

---

### Issue #7: HTTP Header Method Wrong (BFF)
**Problem**: Generated uses `Response.Headers.Add()` which throws if header exists  
**Files Affected**: `Controllers/*.cs`  
**Fix**: Use `Response.Headers.Append()` instead  
**Expected**:
```csharp
// WRONG:
Response.Headers.Add("X-Total-Count", totalCount.ToString());

// RIGHT:
Response.Headers.Append("X-Total-Count", totalCount.ToString());
```
**Validation**: Grep for `Headers.Add` - should find 0 results

---

### Issue #8: Missing DI Service Registration (BFF)
**Problem**: Services not registered in dependency injection container  
**Files Affected**: `ServiceCollectionExtensions.cs` or `Program.cs`  
**Expected**:
```csharp
services.AddScoped<IEmployeeService, EmployeeService>();
services.AddScoped<IEmployeeRepository, EmployeeRepository>();
```
**Validation**: Check that all custom services appear in AddScoped/AddSingleton

---

### Issue #9: CORS Not Configured for Dev (BFF)
**Problem**: CORS not allowing localhost:4203  
**Files Affected**: `appsettings.Development.json`  
**Expected**:
```json
{
  "Forge": {
    "Cors": {
      "AllowedOrigins": ["http://localhost:4203"]
    }
  }
}
```
**Validation**: Verify appsettings has UI port in AllowedOrigins

---

### Issue #10: Missing Using Statements (BFF)
**Problem**: Generated code references namespaces without `using` statements  
**Files Affected**: `Services/*.cs`  
**Common Missing**:
```csharp
using Perpaxis.Fit.FiatPuntoApi.Domains.{Entity}.Data;
using Perpaxis.Fit.FiatPuntoApi.Domains.{Entity}.Models;
using Perpaxis.Fit.FiatPuntoApi.Domains.{Entity}.Dtos;
```
**Validation**: Build should compile with 0 errors

---

## Pre-Delivery Validation Steps

**Run these in order before returning code to user:**

### Step 1: UI Validation

**Structure Check (Universal Pattern)**
```bash
cd {uiProject}/apps/{appName}
# Verify domain folder structure
dir src/app/domains/{domain}/
# Expected: config files + entity folder(s) + shared/components
# Single-entity: 20 files minimum
# Multi-entity: 30+ files
```

**Code Quality Checks**
```bash
# Check for template escaping issues
grep -r '\${' src/app/domains/ && echo "FAIL: Template literals" || echo "PASS"
# Check for self-closing tags
grep -r ' />' src/app/domains/ && echo "FAIL: Self-closing tags" || echo "PASS"
# Check HttpClient contract
grep -r 'DomainHttpResponseV1' src/app/domains/ && echo "FAIL: Wrong HttpClient" || echo "PASS"
# Check no Material imports
grep -r '@angular/material' src/app/domains/ && echo "FAIL: Material detected" || echo "PASS"
# Check no any types
grep -r ': any' src/app/domains/ && echo "FAIL: Any types found" || echo "PASS"
# Build
npm run domains:prepare && npm run build
```

### Step 2: BFF Validation
```bash
cd {bffProject}/src/{projectName}
# Check for C# string escaping
Get-ChildItem -Recurse -Include "*.cs" | Select-String '\$"' && echo "FAIL: String escape" || echo "PASS"
# Check DbContext references
Get-ChildItem -Recurse -Include "*.cs" | Select-String 'using.*Infrastructure.Data' && echo "FAIL: DbContext namespace" || echo "PASS"
# Check Headers.Add vs Append
Get-ChildItem -Recurse -Include "*.cs" | Select-String 'Headers.Add' && echo "FAIL: Headers.Add" || echo "PASS"
# Build
dotnet build {project}.slnx
```

### Step 3: Database Validation
```bash
cd {bffProject}
# Check migration file
Get-ChildItem Migrations -Include "*{Entity}*.cs" | Select-Object Name
# Verify file has valid syntax
dotnet ef dbcontext info
```

---

## UI Layer Validation (Universal Pattern)

### Folder Structure
- [ ] Domain folder exists: `domains/{domain}/`
- [ ] Root config files present: `domain.json`, `domain.config.json`, `routes.ts`, `README.md`
- [ ] Entity folder(s) exist: `{domain}/{entity}/` (1+ entities)
- [ ] Each entity has subfolders: `api/`, `components/`, `constants/`, `contracts/`, `pages/`, `state/`
- [ ] `shared/components/` folder exists (even if empty for single-entity)
- Run: `dir domains/{domain}` and verify structure matches `docs/UI_DOMAIN_PATTERN_REFERENCE.md`

### File Count
- [ ] Single-entity: 20 files minimum
- [ ] Multi-entity: 30+ files (20 per entity + shared)
- [ ] All `.ts` files have `.spec.ts` counterpart for api, state, and components
- Run: `dir /s domains/{domain}/*.ts` and count

### Template Literals
- [ ] No `\${` in any `.ts` file
- Run: `grep -r '\${' domains/{domain}/` → should return 0
- Fix: Replace `\${` with `${`

### HTML Structure
- [ ] All HTML elements have closing tags (no self-closing like `<button />`)
- Run: `grep -r ' />' domains/{domain}/` → should return 0
- Fix: Change `<tag />` to `<tag></tag>`

### HttpClient Service
- [ ] Inject `DomainHttpV1`, NOT `DomainHttpResponseV1`
- [ ] All HTTP methods return correct response shapes
- Run: `grep 'DomainHttpResponseV1' domains/{domain}/` → should return 0
- Fix: Import and inject `DomainHttpV1` from core/api

### Component Structure
- [ ] All components are standalone
- [ ] All components use PrimeNG (never Material)
- [ ] No `@Input()`, `@Output()`, or `@NgModule()` decorators in standalone components
- [ ] Form components: use Reactive Forms + validators
- [ ] Status badge components: standalone, no template
- Run: `grep -r '@angular/material' domains/{domain}/` → should return 0
- Run: `grep -r 'PrimeNG' domains/{domain}/` → should return >0
- Fix: Import from `primeng/*` instead of `@angular/material`

### Type Safety
- [ ] No `any` types in any file
- [ ] All entity contracts defined in `{entity}/contracts/{entity}.model.ts`
- [ ] All constants defined in `{entity}/constants/{entity}.constants.ts`
- Run: `grep -r ': any' domains/{domain}/` → should return 0
- Fix: Use proper TypeScript interfaces from contracts

### Forms
- [ ] Form components use Reactive Forms + validators
- [ ] Email fields have email validator
- [ ] Required fields have required validator
- Example valid form:
  ```typescript
  this.form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    name: ['', Validators.required],
  });
  ```

### Error Handling
- [ ] API service catches and handles errors
- [ ] Handle codes: 401, 403, 404, 412, 428, 500+
- Example:
  ```typescript
  .pipe(
    catchError((error) => {
      if (error.status === 401) { /* handle */ }
      if (error.status === 403) { /* handle */ }
      // ... etc
      return throwError(() => error);
    })
  )
  ```

### License Headers
- [ ] All `.ts` files start with Clarivex license header
- Example:
  ```typescript
  /**
   * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
   * ...
   */
  ```

### Import Paths
- [ ] All imports use correct relative depth (`../`, `../../`, etc.)
- [ ] No absolute paths like `src/app/...`
- Run: `grep -r "from 'src/" domains/{domain}/` → should return 0
- Fix: Use relative paths only

### Routing
- [ ] `routes.ts` exports `DOMAIN_ROUTES` constant
- [ ] Routes are lazy-loaded
- [ ] Each entity has its own route configuration

### Build & Tests
- [ ] UI builds without errors: `npm run domains:prepare && npm run build`
- [ ] All tests pass or are properly stubbed: `npm test`
- [ ] No broken import statements
- [ ] No unused imports

---

✅ **All 11 checks pass before delivery**

| Check | Status | File Count Expected |
|-------|--------|-------------------|
| BFF domain structure | PASS | Module.cs exists, Core/ present |
| Template escaping | PASS | 0 matches |
| Self-closing tags | PASS | 0 matches |
| HttpClient contract | PASS | 0 matches |
| C# string escaping | PASS | 0 matches |
| DbContext namespace | PASS | Correct path |
| Entity configuration | PASS | 1+ `IEntityTypeConfiguration` |
| Headers method | PASS | 0 `Headers.Add` |
| DI registration | PASS | All services registered |
| CORS config | PASS | UI port in AllowedOrigins |
| Using statements | PASS | Build compiles 0 errors |

---

## If Any Check Fails

**DO NOT deliver code.**

1. Identify the failing check number
2. Apply the fix listed above
3. Re-run all 10 checks
4. Deliver only when all pass

---

## Reference: Issue Summary

| # | Issue | Layer | Severity | Fix |
|---|-------|-------|----------|-----|
| 0 | BFF domain structure | BFF | Critical | Create Module.cs + Core/ |
| 1 | Template escaping | UI | Critical | sed `\${` → `${` |
| 2 | Self-closing tags | UI | Critical | HTML → valid syntax |
| 3 | HttpClient contract | UI | Critical | Use DomainHttpV1 |
| 4 | C# string escaping | BFF | Critical | `\$"` → `$"` |
| 5 | DbContext namespace | BFF | High | Use Platform.Data |
| 6 | Entity configuration | BFF | High | Add IEntityTypeConfiguration |
| 7 | Headers method | BFF | Medium | Append not Add |
| 8 | DI registration | BFF | High | AddScoped services |
| 9 | CORS config | BFF | High | AllowedOrigins |
| 10 | Using statements | BFF | Critical | Add all required imports |

---

**Last Updated**: 2026-01-26  
**Employee Module Issues**: 11 total, 11 preventable with this checklist  
**Sub-Agent**: print-full-stack-generator  
**Reference**: `docs/BFF_DOMAIN_PATTERN_REFERENCE.md`

