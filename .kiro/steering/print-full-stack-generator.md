# Steering for print-full-stack-generator

**Purpose**: Orchestrate full-stack generation with **BFF-first approach** using JSON contract passing to ensure UI/BFF alignment

**Last Updated**: 2026-01-29  
**Critical Change**: Switched from parallel UI+BFF generation to sequential BFF→Contract→UI pipeline

---

## ⚠️ CRITICAL DESIGN: BFF-First with Contract Passing

**The Problem (Old Design):**
- UI and BFF generated independently in parallel
- UI made assumptions about API contracts
- Result: Mismatched response shapes, pagination formats, error codes

**The Solution (New Design):**
```
Phase 1: Generate BFF → Creates endpoints, DTOs, validators
           ↓
Phase 2: Extract API Contract → Export as JSON (endpoints, DTOs, pagination, errors)
           ↓
Phase 3: Pass Contract to UI → UI generator consumes contract, generates matching code
           ↓
Phase 4: Validate Alignment → Contract must exist and be valid or UI generation FAILS
```

**Key Rule:** UI generation is **BLOCKED** if BFF contract is missing or invalid.

---

## Developer Input Format

**Developers MUST provide full paths to domain folders:**

```
/print-full-stack-generator-orchestrator

UI_DOMAIN_PATH: C:\Anand\todelete\ui\apps\fiat-punto-ui\src\app\domains
BFF_DOMAIN_PATH: C:\Anand\todelete\bff\src\Pervaxis.Fit.FiatPuntoApi\Domains

MODULE_NAME: products

FIELDS:
  - id: string (readonly, auto-generated UUID)
  - name: string (required, max 150)
  - [...]
```

**Why full paths:**
- Verticals have different structures (fiat-punto, fit-vertical, etc.)
- No auto-detection can account for all variations
- Developer verifies paths exist before providing them
- Clear accountability for where files are generated

---

## Orchestration Flow (NEW: Sequential BFF→UI)

### Phase 1: BFF Generation (print-bff-crud-generator)
**Output:** 
- **21 C# files** (complete domain module with separation of concerns)
  - 1 Module registration file
  - 1 Controller (5 CRUD endpoints)
  - 2 Service files (interface + implementation)
  - 3 Data files (EF config, interface, repository)
  - 2 Model files (entity + status enum)
  - 4 DTO files (read, create, update, paginated response)
  - 3 Validator files (create, update, list)
  - 1 Constants file
  - 1 Mappings file
  - 1 Chat tools file
  - 1 README
- **API Contract JSON:** `{BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json`

**Reference:** See `docs/BFF_MODULE_STRUCTURE_21FILES.md` for complete file breakdown

**Contract Format:**
```json
{
  "module": "products",
  "version": "1.0",
  "endpoints": [
    {
      "path": "/api/v1/products",
      "method": "GET",
      "query": ["page", "pageSize", "search", "status"],
      "response": {
        "type": "ProductPageResponse",
        "shape": {
          "items": "ProductDto[]",
          "page": "number",
          "pageSize": "number",
          "totalCount": "number",
          "totalPages": "number"
        }
      },
      "errors": [400, 500]
    },
    {
      "path": "/api/v1/products/{id}",
      "method": "GET",
      "response": {
        "type": "ProductDto",
        "shape": { "id": "UUID", "name": "string", "price": "decimal" }
      },
      "errors": [404, 500]
    },
    {
      "path": "/api/v1/products",
      "method": "POST",
      "request": {
        "type": "CreateProductDto",
        "shape": { "name": "string(150)", "price": "decimal(0.01-999999.99)" }
      },
      "response": { "type": "ProductDto", "shape": { "id": "UUID", "name": "string" } },
      "errors": [400, 409, 500]
    },
    {
      "path": "/api/v1/products/{id}",
      "method": "PUT",
      "request": { "type": "UpdateProductDto", "shape": { "name": "string", "version": "number" } },
      "response": { "type": "ProductDto" },
      "errors": [400, 404, 409, 412, 500]
    },
    {
      "path": "/api/v1/products/{id}",
      "method": "DELETE",
      "response": null,
      "errors": [404, 500]
    }
  ],
  "dtos": {
    "ProductDto": {
      "id": { "type": "UUID", "readonly": true },
      "name": { "type": "string", "maxLength": 150, "required": true },
      "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true },
      "status": { "type": "enum", "values": ["active", "inactive"], "required": true }
    },
    "CreateProductDto": {
      "name": { "type": "string", "maxLength": 150, "required": true },
      "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true }
    }
  },
  "pagination": {
    "pageParam": "page",
    "pageSizeParam": "pageSize",
    "defaultPageSize": 20,
    "maxPageSize": 100,
    "responseShape": {
      "items": "T[]",
      "page": "number",
      "pageSize": "number",
      "totalCount": "number",
      "totalPages": "number"
    }
  },
  "errors": {
    "400": "Bad Request",
    "404": "Not Found",
    "409": "Conflict",
    "412": "Precondition Failed (version mismatch)",
    "500": "Internal Server Error"
  }
}
```

### Phase 2: Contract Validation (Orchestrator)
**Validation checks:**
- ✅ `api-contract.json` exists
- ✅ JSON is valid and parseable
- ✅ All required fields present (endpoints, dtos, pagination, errors)
- ✅ Endpoint paths match `/api/v1/{module}` pattern
- ✅ DTOs match entity fields

**If validation fails:**
- ❌ STOP - Do NOT proceed to UI generation
- ❌ Report error with specific failure
- ❌ User must fix BFF issues first

### Phase 3: UI Generation (print-ui-module-generator)
**Input:** BFF module folder path (contains `api-contract.json`)

**Validation (MUST PASS or generation FAILS):**
```powershell
$contractPath = "{BFF_DOMAIN_PATH}/{module}/api-contract.json"
if (!(Test-Path $contractPath)) {
  throw "FAIL: API contract not found. BFF must be generated first."
}
$contract = Get-Content $contractPath | ConvertFrom-Json
if (!$contract.endpoints -or !$contract.dtos -or !$contract.pagination) {
  throw "FAIL: API contract missing required sections"
}
```

**UI Generation uses contract to:**
- Generate API service with exact endpoint paths from contract
- Type DTOs based on contract shapes
- Implement pagination matching contract format
- Handle exact error codes from contract
- Create form validators matching DTO constraints

**Output:**
- 20 UI files in `{UI_DOMAIN_PATH}/{module}/`
- All API calls match contract exactly
- State management matches contract shapes
- Error handling covers all contract error codes

### Phase 4: Final Validation (Orchestrator)
**Checks:**
- ✅ BFF files exist
- ✅ Contract JSON exists and is valid
- ✅ UI files exist
- ✅ UI generation consumed contract correctly
- ✅ No hardcoded assumptions in UI about API

---

## ⚠️ CRITICAL: Path Resolution Rules

**The generator MUST use provided paths EXACTLY as given. NO intermediate folder creation.**

### Correct Path Usage

**BFF Example:**
- Developer provides: `BFF_DOMAIN_PATH: C:\...\Pervaxis.Fit.FiatPuntoApi\Domains`
- Generator creates: `{BFF_DOMAIN_PATH}\Products\ProductsModule.cs`
- Generator creates: `{BFF_DOMAIN_PATH}\Products\api-contract.json`
- ✅ CORRECT: Files placed directly in provided path

**UI Example:**
- UI reads: `{BFF_DOMAIN_PATH}\Products\api-contract.json`
- Developer provides: `UI_DOMAIN_PATH: C:\...\fiat-punto-ui\src\app\domains`
- Generator creates: `{UI_DOMAIN_PATH}\products\api\products.api.ts`
- ✅ CORRECT: Domain placed directly in provided path

### What NOT to Do

❌ **DO NOT create intermediate folders**
❌ **DO NOT skip contract generation in BFF**
❌ **DO NOT proceed with UI generation if contract is missing**
❌ **DO NOT hardcode API assumptions in UI**

✅ **DO generate BFF first with contract**
✅ **DO validate contract in Phase 2**
✅ **DO fail UI generation if contract missing**
✅ **DO read contract in UI generation**

---

## Success Indicators

✅ BFF generates first with valid api-contract.json
✅ Contract validation passes all checks
✅ UI generation fails if contract missing (as intended)
✅ UI uses contract for all API integration
✅ Build succeeds for both UI and BFF
✅ No hardcoded assumptions in UI

---

## Reference

**BFF Contract Specification**: Phase 1 output format above  
**UI Contract Consumption**: Phase 3 validation and generation rules  
**When This Applies**: Every full-stack generation for Perpaxis Forge projects  
**Scope**: BFF → Contract → UI (sequential, not parallel)
