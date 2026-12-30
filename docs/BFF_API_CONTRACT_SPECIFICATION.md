# BFF API Contract Specification

**Purpose:** Define the JSON contract format that BFF generators must produce for UI consumption

**Location:** `{BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json`

**When:** Generated in Phase 1, used by UI generator in Phase 3

---

## Contract JSON Structure

```json
{
  "module": "{module_name_lowercase}",
  "version": "1.0",
  "baseUrl": "/api/v1",
  "endpoints": [
    {
      "id": "list_{module}",
      "path": "/api/v1/{modules}",
      "method": "GET",
      "description": "List all items with pagination",
      "query": [
        {
          "name": "page",
          "type": "number",
          "required": false,
          "default": 1,
          "description": "Page number (1-indexed)"
        },
        {
          "name": "pageSize",
          "type": "number",
          "required": false,
          "default": 20,
          "description": "Items per page"
        }
      ],
      "response": {
        "type": "{Module}PageResponse",
        "shape": {
          "items": "{Module}Dto[]",
          "page": "number",
          "pageSize": "number",
          "totalCount": "number",
          "totalPages": "number"
        },
        "example": {
          "items": [{"id": "uuid", "name": "Example"}],
          "page": 1,
          "pageSize": 20,
          "totalCount": 42,
          "totalPages": 3
        }
      },
      "errors": [
        { "code": 400, "message": "Bad Request - Invalid pagination parameters" },
        { "code": 500, "message": "Internal Server Error" }
      ]
    },
    {
      "id": "get_{module}",
      "path": "/api/v1/{modules}/{id}",
      "method": "GET",
      "description": "Get single item by ID",
      "pathParams": [
        { "name": "id", "type": "UUID", "required": true }
      ],
      "response": {
        "type": "{Module}Dto",
        "shape": { "id": "UUID", "name": "string", "createdAt": "ISO8601" },
        "example": { "id": "550e8400-e29b-41d4-a716-446655440000", "name": "Example" }
      },
      "errors": [
        { "code": 404, "message": "Not Found" },
        { "code": 500, "message": "Internal Server Error" }
      ]
    },
    {
      "id": "create_{module}",
      "path": "/api/v1/{modules}",
      "method": "POST",
      "description": "Create new item",
      "request": {
        "type": "Create{Module}Dto",
        "shape": {
          "name": { "type": "string", "maxLength": 150, "required": true },
          "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true }
        },
        "example": { "name": "New Product", "price": 99.99 }
      },
      "response": {
        "type": "{Module}Dto",
        "shape": { "id": "UUID", "name": "string" }
      },
      "errors": [
        { "code": 400, "message": "Bad Request - Validation failed" },
        { "code": 409, "message": "Conflict - Duplicate constraint violation" },
        { "code": 500, "message": "Internal Server Error" }
      ]
    },
    {
      "id": "update_{module}",
      "path": "/api/v1/{modules}/{id}",
      "method": "PUT",
      "description": "Update existing item",
      "pathParams": [{ "name": "id", "type": "UUID", "required": true }],
      "request": {
        "type": "Update{Module}Dto",
        "shape": {
          "name": { "type": "string", "maxLength": 150, "required": true },
          "version": { "type": "number", "required": true, "description": "For optimistic concurrency" }
        }
      },
      "response": {
        "type": "{Module}Dto",
        "shape": { "id": "UUID", "name": "string", "version": "number" }
      },
      "errors": [
        { "code": 400, "message": "Bad Request - Validation failed" },
        { "code": 404, "message": "Not Found" },
        { "code": 409, "message": "Conflict - Duplicate constraint violation" },
        { "code": 412, "message": "Precondition Failed - Version mismatch (item modified)" },
        { "code": 500, "message": "Internal Server Error" }
      ]
    },
    {
      "id": "delete_{module}",
      "path": "/api/v1/{modules}/{id}",
      "method": "DELETE",
      "description": "Delete item",
      "pathParams": [{ "name": "id", "type": "UUID", "required": true }],
      "response": null,
      "errors": [
        { "code": 404, "message": "Not Found" },
        { "code": 500, "message": "Internal Server Error" }
      ]
    }
  ],
  "dtos": {
    "{Module}Dto": {
      "description": "Full product response DTO",
      "fields": {
        "id": { "type": "UUID", "readonly": true, "description": "Auto-generated ID" },
        "name": { "type": "string", "maxLength": 150, "required": true },
        "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true },
        "status": { "type": "enum", "values": ["active", "inactive"], "required": true },
        "createdAt": { "type": "ISO8601", "readonly": true },
        "updatedAt": { "type": "ISO8601", "readonly": true },
        "version": { "type": "number", "readonly": true, "description": "For optimistic concurrency" }
      }
    },
    "Create{Module}Dto": {
      "description": "Request DTO for creating new item",
      "fields": {
        "name": { "type": "string", "maxLength": 150, "required": true },
        "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true },
        "status": { "type": "enum", "values": ["active", "inactive"], "required": true }
      }
    },
    "Update{Module}Dto": {
      "description": "Request DTO for updating item",
      "fields": {
        "name": { "type": "string", "maxLength": 150, "required": true },
        "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true },
        "status": { "type": "enum", "values": ["active", "inactive"], "required": true },
        "version": { "type": "number", "required": true }
      }
    },
    "{Module}PageResponse": {
      "description": "Paginated list response",
      "fields": {
        "items": { "type": "{Module}Dto[]", "required": true },
        "page": { "type": "number", "required": true },
        "pageSize": { "type": "number", "required": true },
        "totalCount": { "type": "number", "required": true },
        "totalPages": { "type": "number", "required": true }
      }
    }
  },
  "pagination": {
    "type": "cursor_or_offset",
    "strategy": "offset",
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
    "400": "Bad Request - Validation or invalid input",
    "401": "Unauthorized - Authentication required",
    "403": "Forbidden - Insufficient permissions",
    "404": "Not Found - Resource does not exist",
    "409": "Conflict - Business logic or constraint violation",
    "412": "Precondition Failed - Optimistic concurrency failure (version mismatch)",
    "428": "Precondition Required",
    "500": "Internal Server Error - Unexpected error"
  },
  "auth": {
    "required": false,
    "type": "token",
    "description": "AllowAnonymous for MVP, add auth later"
  },
  "multiTenancy": {
    "enabled": true,
    "strategy": "tenant_isolation_at_repository",
    "softDelete": true
  }
}
```

---

## Rules for BFF Generators

**MUST DO:**
1. ✅ Generate `api-contract.json` after creating all C# files
2. ✅ Include all 5 CRUD endpoints in contract
3. ✅ Document all query parameters, path parameters, request/response shapes
4. ✅ List all possible HTTP error codes from controller
5. ✅ Include DTO field definitions with types, constraints, validators
6. ✅ Place contract in `{BFF_DOMAIN_PATH}/{MODULE_NAME}/api-contract.json`
7. ✅ Validate JSON is parseable before returning
8. ✅ Report contract location to user

**MUST NOT:**
❌ Skip contract generation
❌ Create contract with incomplete endpoint definitions
❌ Use different error codes in controller than documented in contract
❌ Place contract in wrong location
❌ Return malformed JSON

---

## Validation Checklist

**Before returning BFF generation:**

```powershell
$contractPath = "{BFF_DOMAIN_PATH}/{module}/api-contract.json"

# Check file exists
Test-Path $contractPath | Should -Be $true

# Check JSON is valid
$contract = Get-Content $contractPath | ConvertFrom-Json

# Check required fields
$contract.module | Should -Not -BeNullOrEmpty
$contract.endpoints | Should -Not -BeNullOrEmpty
$contract.endpoints.Count | Should -BeGreaterOrEqual 5  # Minimum CRUD

$contract.dtos | Should -Not -BeNullOrEmpty
$contract.pagination | Should -Not -BeNullOrEmpty
$contract.errors | Should -Not -BeNullOrEmpty

# Check endpoints have required fields
$contract.endpoints | ForEach-Object {
  $_.path | Should -Match "/api/v1/"
  $_.method | Should -BeIn "GET", "POST", "PUT", "DELETE"
  $_.response -or $_.method -eq "DELETE" | Should -Be $true
}

# Check DTOs match endpoints
# ... (verify CreateProductDto matches POST request shape, etc.)
```

---

## UI Generator Consumption

UI generator receives contract and:

1. **Reads all endpoint paths** → Configures API service
2. **Reads all DTOs** → Generates TypeScript interfaces
3. **Reads pagination shape** → Implements list pagination
4. **Reads error codes** → Generates error handling
5. **Reads field constraints** → Generates form validators

**If contract is invalid or missing:**
- UI generation **FAILS** with clear error message
- User must fix BFF and regenerate contract
- No partial UI code is returned

---

## Example

For Products module with fields: id, name, sku, price, status

**Contract endpoints should include:**
- GET /api/v1/products (list with pagination)
- GET /api/v1/products/{id} (read)
- POST /api/v1/products (create)
- PUT /api/v1/products/{id} (update with version)
- DELETE /api/v1/products/{id} (delete)

**Contract DTOs should define:**
- ProductDto (5 fields: id, name, sku, price, status + timestamps + version)
- CreateProductDto (3 fields: name, sku, price, status)
- UpdateProductDto (4 fields: name, sku, price, status, version)
- ProductPageResponse (items, page, pageSize, totalCount, totalPages)

**Contract errors should list:**
- 400: Bad Request (validation)
- 404: Not Found
- 409: Conflict (duplicate SKU)
- 412: Precondition Failed (version mismatch)
- 500: Internal Server Error
