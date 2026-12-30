# UI API Contract Consumption Guide

**Purpose:** Define how UI generator MUST consume BFF API contract for phase 3 generation

**Location of Contract:** `{BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json`

**When:** Phase 3 generation - AFTER BFF and contract are generated

---

## Contract Validation (MANDATORY - FAILS IF MISSING)

**Before UI generation starts:**

```powershell
# Construct contract path from BFF domain path
$contractPath = Join-Path $BFF_DOMAIN_PATH $MODULE_NAME "api-contract.json"

# VALIDATION #1: File exists
if (!(Test-Path $contractPath)) {
  Write-Error "FAIL: API contract not found at $contractPath"
  Write-Error "BFF module must be generated first with Phase 1."
  exit 1
}

# VALIDATION #2: JSON is parseable
try {
  $contract = Get-Content $contractPath | ConvertFrom-Json
} catch {
  Write-Error "FAIL: API contract JSON is malformed: $_"
  exit 1
}

# VALIDATION #3: Required fields exist
@('module', 'endpoints', 'dtos', 'pagination', 'errors') | ForEach-Object {
  if (!$contract.$_) {
    Write-Error "FAIL: API contract missing required field: $_"
    exit 1
  }
}

# VALIDATION #4: Endpoints are valid
if ($contract.endpoints.Count -lt 5) {
  Write-Error "FAIL: API contract must have at least 5 endpoints (CRUD)"
  exit 1
}

$contract.endpoints | ForEach-Object {
  if (!$_.path -or !$_.method -or !$_.id) {
    Write-Error "FAIL: Endpoint missing required fields: id, path, method"
    exit 1
  }
}

Write-Host "✅ Contract validation passed"
```

**If ANY validation fails:**
- ❌ STOP immediately
- ❌ Report specific validation error
- ❌ Do NOT generate UI files
- ❌ User must fix BFF issues

---

## Reading Contract Data

### 1. API Service Generation

**Read from contract:**
```json
"endpoints": [
  {
    "path": "/api/v1/products",
    "method": "GET",
    "query": [
      {"name": "page", "default": 1},
      {"name": "pageSize", "default": 20}
    ]
  }
]
```

**Generate API service method:**
```typescript
// ✅ CORRECT: Use exact path from contract
getProducts(page: number = 1, pageSize: number = 20): Observable<ProductPageResponse> {
  return this.http.get<ProductPageResponse>(
    `${this.API_BASE}/products`,  // Path from contract
    { params: { page, pageSize } }  // Query params from contract
  );
}

// ❌ WRONG: Hardcoded assumptions
// getProducts(): Observable<any> {
//   return this.http.get('/api/products/list', ...);  // Different path!
// }
```

### 2. DTO Type Generation

**Read from contract:**
```json
"dtos": {
  "ProductDto": {
    "fields": {
      "id": {"type": "UUID", "readonly": true},
      "name": {"type": "string", "maxLength": 150},
      "price": {"type": "decimal", "min": 0.01, "max": 999999.99}
    }
  }
}
```

**Generate TypeScript interfaces:**
```typescript
// ✅ CORRECT: Types from contract
export interface ProductDto {
  id: string;  // UUID
  name: string;
  price: number;
  readonly?: boolean;
}

// ❌ WRONG: Hardcoded types
// export interface ProductDto {
//   id: string;
//   productName: string;  // Different field name!
//   amount: number;
// }
```

### 3. Pagination Shape Generation

**Read from contract:**
```json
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
```

**Generate state management:**
```typescript
// ✅ CORRECT: Pagination shape from contract
export interface ProductPageResponse {
  items: ProductDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

// Generate state signal
export const productState = signal({
  items: [] as ProductDto[],
  page: 1,
  pageSize: 20,  // From contract.pagination.defaultPageSize
  totalCount: 0,
  totalPages: 0
});

// ❌ WRONG: Different pagination shape
// export interface ProductPageResponse {
//   results: ProductDto[];
//   currentPage: number;
//   perPage: number;
//   total: number;
// }
```

### 4. Error Handling Generation

**Read from contract:**
```json
"errors": {
  "400": "Bad Request - Validation failed",
  "404": "Not Found",
  "409": "Conflict - Duplicate SKU",
  "412": "Precondition Failed - Version mismatch",
  "500": "Internal Server Error"
}
```

**Generate error handler:**
```typescript
// ✅ CORRECT: Handle exact errors from contract
handleError(error: HttpErrorResponse): void {
  switch (error.status) {
    case 400:
      this.showToast('error', 'Validation failed: ' + error.error.message);
      break;
    case 404:
      this.showToast('error', 'Product not found');
      break;
    case 409:
      this.showToast('error', 'Product SKU already exists');
      break;
    case 412:
      this.showToast('error', 'Product was modified by another user. Please refresh.');
      break;
    case 500:
      this.showToast('error', 'Server error. Please try again later.');
      break;
    default:
      this.showToast('error', 'An unexpected error occurred');
  }
}

// ❌ WRONG: Missing error codes from contract
// handleError(error: HttpErrorResponse): void {
//   if (error.status === 500) {
//     this.showToast('error', 'Error');
//   }
// }
```

### 5. Form Validation Generation

**Read from contract:**
```json
"dtos": {
  "CreateProductDto": {
    "fields": {
      "name": {"type": "string", "maxLength": 150, "required": true},
      "price": {"type": "decimal", "min": 0.01, "max": 999999.99, "required": true}
    }
  }
}
```

**Generate form validators:**
```typescript
// ✅ CORRECT: Validators from contract constraints
this.form = this.fb.group({
  name: ['', [
    Validators.required,
    Validators.maxLength(150)  // From contract
  ]],
  price: ['', [
    Validators.required,
    Validators.min(0.01),      // From contract
    Validators.max(999999.99)  // From contract
  ]]
});

// ❌ WRONG: Hardcoded validators
// this.form = this.fb.group({
//   name: ['', Validators.required],
//   price: ['', Validators.required]
// });
```

---

## Checklist: Verify UI Consumes Contract

**After UI generation completes, verify:**

```typescript
// 1. API Service uses contract endpoints
// Check: products.api.ts
//   - GET path matches contract.endpoints[0].path
//   - Query params match contract.endpoints[0].query
//   - Return type matches contract.endpoints[0].response.type

// 2. DTOs match contract shapes
// Check: products.model.ts
//   - ProductDto fields == contract.dtos.ProductDto.fields
//   - CreateProductDto fields == contract.dtos.CreateProductDto.fields

// 3. Pagination matches contract
// Check: products.state.ts
//   - Response shape == contract.pagination.responseShape
//   - Default pageSize == contract.pagination.defaultPageSize

// 4. Error handling covers contract errors
// Check: products-list.component.ts
//   - Switch cases cover all contract.errors keys
//   - Error messages match contract descriptions

// 5. Form validators match contract constraints
// Check: products-form.component.ts
//   - Validators cover all constraints from contract.dtos.CreateProductDto
//   - Max lengths, min/max values match contract
```

---

## What NOT to Do

❌ **Hardcode API paths**
```typescript
// WRONG
this.http.get('/api/products/list')

// RIGHT
this.http.get(contract.endpoints[0].path)
```

❌ **Assume pagination shape**
```typescript
// WRONG
interface Response { results: T[]; current_page: number; }

// RIGHT
interface Response = contract.pagination.responseShape
```

❌ **Miss error codes from contract**
```typescript
// WRONG
if (error.status === 500) { ... }

// RIGHT
Object.keys(contract.errors).forEach(code => {
  case Number(code): ...
})
```

❌ **Assume field names or constraints**
```typescript
// WRONG
form = fb.group({ productName: required, amount: required })

// RIGHT
form = fb.group({
  [fieldName]: [validators]  // From contract
})
```

❌ **Proceed if contract is missing**
```typescript
// WRONG - Silent failure
if (!fs.existsSync(contractPath)) {
  generateDefaultUI();  // Assumption-based UI!
}

// RIGHT - Explicit failure
if (!fs.existsSync(contractPath)) {
  throw new Error("Contract required");
}
```

---

## Success Indicators

✅ Contract file exists and is readable  
✅ All 5 validations pass  
✅ API service uses exact paths from contract  
✅ DTOs match contract field definitions  
✅ Pagination shape matches contract  
✅ Error handling covers all contract errors  
✅ Form validators match contract constraints  
✅ No hardcoded assumptions about API  
✅ All imports relative (no absolute paths)  
✅ Build succeeds (`npm run build`)

---

## If Contract is Invalid

**UI generator MUST:**
1. Detect contract issue
2. Report specific validation failure
3. Exit with error code
4. Suggest user action (e.g., "Regenerate BFF module")
5. NOT generate partial UI files

**Example:**
```
ERROR: API contract validation failed
  - Missing field: pagination
  - Expected: contract.pagination.responseShape

Action: Regenerate BFF module to create valid contract
  $ /print-full-stack-generator-orchestrator
    BFF_DOMAIN_PATH: ...
    MODULE_NAME: products
```

---

## Reference

- **BFF Contract Specification:** `docs/BFF_API_CONTRACT_SPECIFICATION.md`
- **Full-Stack Generator Steering:** `.kiro/steering/print-full-stack-generator.md`
- **Phase 3 Requirements:** Sequential generation requires contract as input
