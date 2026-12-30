# Agent Instructions - Updated for BFF-First Design

**Last Updated:** 2026-01-29  
**Applies to:** print-full-stack-generator-orchestrator, print-bff-crud-generator, print-ui-module-generator

---

## For print-bff-crud-generator

### What Changed
Previously: Generate C# code (last step done)  
Now: Generate C# code AND output JSON contract

### New Requirement: Generate api-contract.json

**After creating all C# files, MUST do:**

1. Create file: `{BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json`

2. Document all 5 CRUD endpoints:
   ```json
   {
     "endpoints": [
       {
         "id": "list_products",
         "path": "/api/v1/products",
         "method": "GET",
         "query": ["page", "pageSize", ...],
         "response": { "type": "ProductPageResponse", "shape": {...} },
         "errors": [400, 500]
       },
       {
         "id": "get_product",
         "path": "/api/v1/products/{id}",
         "method": "GET",
         "response": { "type": "ProductDto" },
         "errors": [404, 500]
       },
       {
         "id": "create_product",
         "path": "/api/v1/products",
         "method": "POST",
         "request": { "type": "CreateProductDto" },
         "response": { "type": "ProductDto" },
         "errors": [400, 409, 500]
       },
       {
         "id": "update_product",
         "path": "/api/v1/products/{id}",
         "method": "PUT",
         "request": { "type": "UpdateProductDto" },
         "response": { "type": "ProductDto" },
         "errors": [400, 404, 409, 412, 500]
       },
       {
         "id": "delete_product",
         "path": "/api/v1/products/{id}",
         "method": "DELETE",
         "response": null,
         "errors": [404, 500]
       }
     ]
   }
   ```

3. Document all DTOs with field definitions:
   ```json
   {
     "dtos": {
       "ProductDto": {
         "fields": {
           "id": { "type": "UUID", "readonly": true },
           "name": { "type": "string", "maxLength": 150, "required": true },
           "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true }
         }
       },
       "CreateProductDto": {
         "fields": {
           "name": { "type": "string", "maxLength": 150, "required": true },
           "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true }
         }
       },
       "UpdateProductDto": {
         "fields": {
           "name": { "type": "string", "maxLength": 150, "required": true },
           "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true },
           "version": { "type": "number", "required": true }
         }
       }
     }
   }
   ```

4. Document pagination shape:
   ```json
   {
     "pagination": {
       "pageParam": "page",
       "pageSizeParam": "pageSize",
       "defaultPageSize": 20,
       "responseShape": {
         "items": "T[]",
         "page": "number",
         "pageSize": "number",
         "totalCount": "number",
         "totalPages": "number"
       }
     }
   }
   ```

5. Document all error codes:
   ```json
   {
     "errors": {
       "400": "Bad Request - Validation failed",
       "404": "Not Found",
       "409": "Conflict - Duplicate constraint",
       "412": "Precondition Failed - Version mismatch",
       "500": "Internal Server Error"
     }
   }
   ```

### Validation Before Returning

```powershell
# 1. Contract file must exist
Test-Path "{BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json"

# 2. JSON must be parseable
$contract = Get-Content "...api-contract.json" | ConvertFrom-Json

# 3. All required sections present
@('endpoints', 'dtos', 'pagination', 'errors') | ForEach-Object {
  if (!$contract.$_) { throw "Missing: $_" }
}

# 4. Must have all 5 endpoints
$contract.endpoints.Count -ge 5

# 5. All DTOs must be documented
# ... verify contract.dtos matches created C# DTOs
```

### Report

When done, report:
```
✅ BFF Module Created
   Location: {BFF_DOMAIN_PATH}/{MODULE_NAME}/
   Files: ProductsModule.cs, Controllers/, Services/, Data/, Contracts/, Validators/

✅ API Contract Generated
   Location: {BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json
   Endpoints: 5 (GET list, GET by ID, POST, PUT, DELETE)
   DTOs: ProductDto, CreateProductDto, UpdateProductDto, ProductPageResponse
   
Next Step: Pass contract to UI generator
```

---

## For print-ui-module-generator

### What Changed
Previously: Generate UI with hardcoded API assumptions  
Now: Read API contract first, fail if missing, generate UI using contract

### New Requirement: Validate Contract Exists

**BEFORE generating ANY UI files:**

1. Check contract exists:
   ```powershell
   $contractPath = "{BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json"
   if (!(Test-Path $contractPath)) {
     throw "FAIL: API contract not found at $contractPath`nBFF must be generated first."
   }
   ```

2. Validate JSON:
   ```powershell
   try {
     $contract = Get-Content $contractPath | ConvertFrom-Json
   } catch {
     throw "FAIL: Contract JSON is malformed: $_"
   }
   ```

3. Check required fields:
   ```powershell
   if (!$contract.endpoints -or !$contract.dtos -or !$contract.pagination) {
     throw "FAIL: Contract missing required sections"
   }
   ```

4. If ANY validation fails:
   - ❌ STOP immediately
   - ❌ Report specific error
   - ❌ Do NOT generate partial UI files
   - ❌ User must fix BFF

### New Requirement: Generate UI Using Contract

**Use contract as single source of truth:**

#### 1. API Service - Use contract.endpoints
```typescript
// ✅ CORRECT: From contract
const API_BASE = '/api/v1';

export class ProductsApiService {
  getProducts(page: number = 1, pageSize: number = 20) {
    // path from contract.endpoints[0].path
    return this.http.get(`${API_BASE}/products`, {
      params: { page, pageSize }  // query from contract.endpoints[0].query
    });
  }
  
  getProduct(id: string) {
    // path from contract.endpoints[1].path
    return this.http.get(`${API_BASE}/products/${id}`);
  }
  
  createProduct(dto: CreateProductDto) {
    // path, request, response from contract.endpoints[2]
    return this.http.post(`${API_BASE}/products`, dto);
  }
  
  updateProduct(id: string, dto: UpdateProductDto) {
    // path, request, response from contract.endpoints[3]
    return this.http.put(`${API_BASE}/products/${id}`, dto);
  }
  
  deleteProduct(id: string) {
    // path from contract.endpoints[4].path
    return this.http.delete(`${API_BASE}/products/${id}`);
  }
}

// ❌ WRONG: Hardcoded paths
// getProducts() { return this.http.get('/api/products/list'); }
```

#### 2. DTOs - Use contract.dtos
```typescript
// ✅ CORRECT: From contract.dtos.ProductDto
export interface ProductDto {
  id: string;        // UUID from contract
  name: string;      // string(150) from contract
  price: number;     // decimal from contract
  status: string;    // enum from contract
}

// ✅ CORRECT: From contract.dtos.CreateProductDto
export interface CreateProductDto {
  name: string;
  price: number;
  status: string;
}

// ❌ WRONG: Assumed fields
// export interface ProductDto {
//   productId: string;  // Different name!
//   title: string;      // Different field!
// }
```

#### 3. Pagination - Use contract.pagination
```typescript
// ✅ CORRECT: From contract.pagination.responseShape
export interface ProductPageResponse {
  items: ProductDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export const productState = signal({
  items: [],
  page: 1,
  pageSize: 20,  // From contract.pagination.defaultPageSize
  totalCount: 0,
  totalPages: 0
});

// ❌ WRONG: Different shape
// export interface ProductPageResponse {
//   results: ProductDto[];
//   current_page: number;
//   per_page: number;
//   total: number;
// }
```

#### 4. Error Handling - Use contract.errors
```typescript
// ✅ CORRECT: All error codes from contract
handleError(error: HttpErrorResponse) {
  switch (error.status) {
    case 400:  // from contract.errors
      this.showToast('error', 'Validation failed');
      break;
    case 404:  // from contract.errors
      this.showToast('error', 'Product not found');
      break;
    case 409:  // from contract.errors
      this.showToast('error', 'Product SKU already exists');
      break;
    case 412:  // from contract.errors
      this.showToast('error', 'Product modified by another user');
      break;
    case 500:  // from contract.errors
      this.showToast('error', 'Server error');
      break;
  }
}

// ❌ WRONG: Hardcoded, missing errors
// if (error.status === 500) { ... }
```

#### 5. Form Validation - Use contract.dtos constraints
```typescript
// ✅ CORRECT: Validators from contract DTO constraints
this.form = this.fb.group({
  name: ['', [
    Validators.required,
    Validators.maxLength(150)  // From contract.dtos.CreateProductDto.fields.name.maxLength
  ]],
  price: ['', [
    Validators.required,
    Validators.min(0.01),      // From contract min
    Validators.max(999999.99)  // From contract max
  ]]
});

// ❌ WRONG: Assumed constraints
// this.form = this.fb.group({
//   name: ['', Validators.required],
//   price: ['', Validators.required]
// });
```

### Validation After Generation

**Before returning, verify:**
```
✅ Contract file was readable
✅ API service uses exact paths from contract
✅ All endpoints covered (5 methods)
✅ DTOs match contract field definitions
✅ Pagination shape matches contract
✅ Error handler covers all contract error codes
✅ Form validators enforce all constraints
```

### Report

When done, report:
```
✅ UI Module Created
   Location: {UI_DOMAIN_PATH}/{MODULE_NAME}/
   Files: 20 (api/, components/, state/, pages/, etc.)

✅ Contract Consumed
   API Service: Uses exact paths from contract
   DTOs: Match contract.dtos shapes
   Pagination: Matches contract pagination shape
   Errors: Handles all contract error codes
   Validation: Enforces all contract constraints

✅ Ready for Build
   Run: npm run build
```

---

## For print-full-stack-generator-orchestrator

### Updated Orchestration Flow

**Phase 1: Generate BFF**
```
1. Call print-bff-crud-generator with module name and fields
2. Wait for completion
3. Verify BFF files created in correct path
4. Verify api-contract.json exists
5. If fails → STOP, report error
```

**Phase 2: Validate Contract**
```
1. Load {BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json
2. Parse JSON
3. Check required fields: endpoints, dtos, pagination, errors
4. Verify 5 endpoints present
5. Verify all DTOs documented
6. If fails → STOP, report specific validation error
```

**Phase 3: Generate UI**
```
1. Call print-ui-module-generator with:
   - BFF_DOMAIN_PATH (so UI can find contract)
   - UI_DOMAIN_PATH
   - MODULE_NAME
2. UI generator will:
   - Read contract from BFF path
   - Validate contract format
   - FAIL if contract missing/invalid (expected behavior)
   - Generate UI using contract
3. Wait for completion
4. If UI gen fails at contract validation → Expected behavior, report to user
5. If UI gen fails for other reason → Unexpected, report error
```

**Phase 4: Final Validation**
```
1. Verify BFF files exist
2. Verify api-contract.json exists and is valid
3. Verify UI files exist
4. Report success with file counts
```

### Success Indicators
```
✅ Phase 1: BFF generated with contract
✅ Phase 2: Contract validation passed
✅ Phase 3: UI generated using contract (or failed due to contract issue)
✅ Phase 4: All files present and validated
```

---

## Testing the Updated Design

**Use Invoices module to test:**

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

**Expected outcome:**
1. BFF module created with api-contract.json
2. UI module created using contract
3. No mismatched API assumptions
4. Build succeeds

---

## Key Rules

✅ **BFF must generate contract** - No contract = UI can't be generated  
✅ **UI must validate contract** - Fail if missing/invalid  
✅ **UI must use contract** - No hardcoded assumptions  
✅ **Contract is single source of truth** - API shape, DTOs, errors, validation rules  
✅ **Sequential, not parallel** - BFF first, then UI  

---

## References

- **Full-Stack Generator Steering:** `.kiro/steering/print-full-stack-generator.md`
- **BFF Contract Spec:** `docs/BFF_API_CONTRACT_SPECIFICATION.md`
- **UI Contract Consumption:** `docs/UI_API_CONTRACT_CONSUMPTION.md`
- **Design Fix Doc:** `docs/FULLSTACK_GENERATOR_DESIGN_FIX.md`
