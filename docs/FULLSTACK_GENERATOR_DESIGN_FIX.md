# Full-Stack Generator Design Fix: BFF-First with Contract Passing

**Date:** 2026-01-29  
**Issue:** UI and BFF generated in parallel → Mismatched API contracts  
**Solution:** Sequential generation with JSON contract passing (BFF → Contract → UI)

---

## Problem Statement

**Old Design (Broken):**
```
print-full-stack-generator-orchestrator
  ├─ print-bff-crud-generator (independent)
  │   └─ Generates C# code, controller endpoints
  └─ print-ui-module-generator (independent)
      └─ Assumes API contract, generates UI

Result: UI assumes API shape ≠ Actual BFF API shape
  - Different pagination format
  - Different error codes
  - Different field names
  - Validation rules don't match
```

**Why This Happened:**
- Both generators ran in parallel
- UI had no way to know what BFF produced
- UI generator made hardcoded assumptions
- No shared contract between layers

---

## Solution: BFF-First Sequential Pipeline

**New Design (Fixed):**
```
print-full-stack-generator-orchestrator

Phase 1: Generate BFF
  print-bff-crud-generator
    ├─ Creates C# module, controllers, services, DTOs
    ├─ Exports api-contract.json ← KEY ADDITION
    └─ Reports contract location

Phase 2: Validate Contract
  Orchestrator checks:
    ✅ Contract file exists
    ✅ JSON is valid
    ✅ All required fields present (endpoints, dtos, pagination, errors)
    ❌ FAIL if any validation fails

Phase 3: Generate UI (IF contract valid)
  print-ui-module-generator
    ├─ Reads api-contract.json
    ├─ Validates contract format
    ├─ FAILS if contract missing or invalid ← KEY SAFETY
    └─ Generates UI using contract as single source of truth
      - API service paths from contract
      - DTOs from contract
      - Pagination shape from contract
      - Error handling from contract
      - Form validators from contract constraints

Phase 4: Final Validation
  Orchestrator confirms:
    ✅ All files generated
    ✅ Contract was used by UI
    ✅ No hardcoded assumptions in UI
```

---

## Changes Made

### 1. Steering File Updated
**File:** `.kiro/steering/print-full-stack-generator.md`

**Changes:**
- Documented new BFF-first pipeline (Phases 1-4)
- Specified contract JSON format and location
- Added contract validation rules (Phase 2)
- Specified UI contract consumption requirements (Phase 3)
- Added success indicators and common mistakes

### 2. API Contract Specification Document
**File:** `docs/BFF_API_CONTRACT_SPECIFICATION.md`

**Contents:**
- Complete JSON contract schema with all fields
- Rules for BFF generators (must generate contract)
- Validation checklist before returning BFF code
- Example contract for reference

**Key Requirements:**
- ✅ Contract placed in `{BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json`
- ✅ All 5 CRUD endpoints documented
- ✅ All DTOs with field definitions and constraints
- ✅ Pagination shape defined
- ✅ All possible HTTP errors listed
- ✅ JSON must be parseable

### 3. UI Contract Consumption Guide
**File:** `docs/UI_API_CONTRACT_CONSUMPTION.md`

**Contents:**
- Mandatory contract validation before UI generation
- How to read and use each part of contract
- Code examples (what's right, what's wrong)
- Checklist to verify UI consumed contract
- Error handling for missing/invalid contract

**Key Requirements:**
- ✅ Validate contract exists before generating UI
- ✅ FAIL if contract missing or invalid
- ✅ Read API paths from contract (not hardcoded)
- ✅ Read DTOs from contract (not assumed)
- ✅ Read pagination from contract
- ✅ Read error codes from contract
- ✅ Read field constraints from contract
- ✅ No assumptions about API shape

### 4. This Design Fix Document
**File:** `docs/FULLSTACK_GENERATOR_DESIGN_FIX.md`

**Contents:**
- Problem statement
- Solution explanation
- Changes made
- Updated sub-agent instructions
- Verification steps

---

## Updated Sub-Agent Instructions

### For print-bff-crud-generator

**Add to prompt (after code generation):**

```
## Phase 1 Output: Generate API Contract

After creating all C# files, generate the API contract JSON.

**Location:** {BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json

**Contract must include:**
1. All 5 CRUD endpoints (GET list, GET by ID, POST create, PUT update, DELETE)
2. Each endpoint must have:
   - path: exact URL pattern (e.g., "/api/v1/products")
   - method: HTTP method (GET, POST, PUT, DELETE)
   - query/path parameters with types and descriptions
   - request/response shapes with exact field definitions
   - all possible error codes that controller returns

3. DTOs section documenting all data transfer objects
   - ProductDto: full response shape
   - CreateProductDto: create request shape
   - UpdateProductDto: update request shape (with version)
   - ProductPageResponse: pagination response shape

4. Pagination section with:
   - pageParam: query parameter name
   - pageSizeParam: query parameter name
   - defaultPageSize: default number of items
   - responseShape: exact structure returned by GET list endpoint

5. Errors section listing all HTTP status codes
   - 400: Bad Request
   - 404: Not Found
   - 409: Conflict (duplicates, constraints)
   - 412: Precondition Failed (version mismatch)
   - 500: Internal Server Error
   - etc.

**Validation before returning:**
- Contract file must exist
- JSON must be parseable
- All required sections present
- Endpoints match entity fields
- DTOs match validation rules

**Report:**
- Location: {BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json
- Status: Contract generated and validated
```

### For print-ui-module-generator

**Add to beginning of prompt:**

```
## Phase 3 Input: Read API Contract

UI generation is CONDITIONAL on BFF contract.

**Contract location:** {BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json

**Before generating ANY UI files:**

1. Validate contract exists
   - If missing: FAIL with clear error message
   - Do NOT generate partial UI
   - User must generate BFF first

2. Validate contract format
   - Read JSON file
   - Check for required sections: endpoints, dtos, pagination, errors
   - If invalid: FAIL with specific validation error

3. Use contract as single source of truth for:
   - API service: endpoint paths, query parameters
   - DTOs: TypeScript interfaces with exact field names and types
   - Pagination: response shape (items, page, pageSize, totalCount, totalPages)
   - Error handling: all HTTP status codes and error messages
   - Form validation: field constraints (maxLength, min, max, required)

**Code generation rules:**
- API service must use exact paths from contract.endpoints[].path
- DTOs must have exact fields from contract.dtos
- Pagination must match contract.pagination.responseShape
- Error handler must switch on all codes from contract.errors
- Form validators must enforce all constraints from contract.dtos

**What NOT to do:**
- Do NOT hardcode API paths
- Do NOT assume field names
- Do NOT invent pagination shape
- Do NOT miss error codes
- Do NOT proceed if contract missing
```

### For print-full-stack-generator-orchestrator

**Update orchestration logic:**

```
## Updated Orchestration

Phase 1: Generate BFF
  - Call print-bff-crud-generator
  - Verify contract.json created
  - If fails: STOP, report error to user

Phase 2: Validate Contract
  - Load contract JSON
  - Validate required fields
  - Validate endpoint definitions
  - Validate DTO shapes
  - If validation fails: STOP, report specific error

Phase 3: Generate UI (ONLY if Phase 2 passes)
  - Pass BFF domain path to print-ui-module-generator
  - UI generator will validate contract exists
  - If contract missing/invalid: UI generation FAILS (expected behavior)
  - If contract valid: UI generator generates code using contract

Phase 4: Final Validation
  - Verify all files generated
  - Verify contract was consumed by UI
  - Report success or specific failures
```

---

## Verification Steps

**When testing the fix:**

1. **Run full-stack generation with invoices module:**
   ```
   /print-full-stack-generator-orchestrator
   UI_DOMAIN_PATH: C:\Anand\deletefull\ui\apps\fiat-punto-ui\src\app\domains
   BFF_DOMAIN_PATH: C:\Anand\deletefull\bff\src\Pervaxis.Fit.FiatPuntoApi\Domains
   MODULE_NAME: invoices
   ```

2. **Verify Phase 1 (BFF generation):**
   ```powershell
   Test-Path "C:\Anand\deletefull\bff\src\Pervaxis.Fit.FiatPuntoApi\Domains\Invoices\api-contract.json"
   # Should return: True
   
   # Verify JSON is valid
   $contract = Get-Content "...api-contract.json" | ConvertFrom-Json
   $contract.endpoints | Measure-Object
   # Should show: Count: 5 (GET list, GET by ID, POST, PUT, DELETE)
   ```

3. **Verify Phase 2 (Contract validation):**
   - Orchestrator reports "✅ Contract validation passed"
   - All 5 endpoints documented
   - All DTOs present
   - Pagination defined

4. **Verify Phase 3 (UI generation):**
   - UI generator reads contract successfully
   - UI files created with no errors
   - API service uses exact paths from contract

5. **Verify Phase 4 (Final validation):**
   - Orchestrator reports "✅ Full-stack generation complete"
   - All files count correct
   - Contract was consumed by UI

6. **Manual inspection:**
   ```typescript
   // Check products.api.ts uses contract path
   // Should match contract.endpoints[0].path
   
   // Check products.model.ts DTOs
   // Should match contract.dtos shapes
   
   // Check products.state.ts pagination
   // Should match contract.pagination.responseShape
   
   // Check error handler
   // Should have cases for all contract.errors keys
   ```

---

## Testing the Fix

**Run the test with Invoices module:**
```
/print-full-stack-generator-orchestrator

UI_DOMAIN_PATH: C:\Anand\deletefull\ui\apps\fiat-punto-ui\src\app\domains
BFF_DOMAIN_PATH: C:\Anand\deletefull\bff\src\Pervaxis.Fit.FiatPuntoApi\Domains

MODULE_NAME: invoices

FIELDS:
  - id: string (readonly, auto-generated UUID)
  - invoiceNumber: string (required, unique, max 50)
  - clientName: string (required, max 200)
  - amount: decimal (required, min 0.01, max 999999.99)
  - dueDate: DateTime (required)
  - status: enum['draft', 'sent', 'paid', 'overdue', 'cancelled'] (required)
  - description: string (optional, max 1000)
  - createdAt: DateTime (readonly, auto-generated)
  - updatedAt: DateTime (readonly, auto-generated)
```

**Expected outcomes:**
1. ✅ BFF module created with Invoices folder
2. ✅ api-contract.json created in Invoices folder
3. ✅ Contract validation passes
4. ✅ UI module created using contract
5. ✅ API service calls match contract endpoints
6. ✅ DTOs match contract shapes
7. ✅ No build errors

---

## Impact

**Before this fix:**
- ❌ UI and BFF mismatched
- ❌ API shapes hardcoded in UI
- ❌ Error handling incomplete
- ❌ Validation rules duplicated

**After this fix:**
- ✅ Single source of truth (contract)
- ✅ UI always matches BFF
- ✅ All error codes handled
- ✅ Validation rules centralized
- ✅ Clear sequential pipeline
- ✅ Explicit failure if contract missing
- ✅ No assumptions in UI generation

---

## References

- **Full-Stack Generator Steering:** `.kiro/steering/print-full-stack-generator.md`
- **BFF Contract Spec:** `docs/BFF_API_CONTRACT_SPECIFICATION.md`
- **UI Contract Consumption:** `docs/UI_API_CONTRACT_CONSUMPTION.md`
- **Test Module:** Invoices (sample at bottom of steering file)
