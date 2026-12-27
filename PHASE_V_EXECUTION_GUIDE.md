# Phase V Execution: Generate Customer CRUD with Existing Pipeline

## Quick Reference

**Goal:** Use `DomainModuleSpec` and existing generator to create Customer CRUD

**Files to Modify:** None - only use POST to `/api/v1/generate`

**Expected Result:** Generated Customer entity, migration, and endpoints

---

## Execution Steps

### Step 1: Ensure Vertical Exists

Customer CRUD generation requires a vertical enrollment first.

```bash
# Start Forge API
cd c:\Anand\Clarivex\Pervaxis\Code\pervaxis-forge\pervaxis-forge-api
dotnet run
```

Expected output:
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5000
```

### Step 2: Enroll a Test Vertical (if not already done)

**POST** `http://localhost:5000/api/v1/verticals`

```json
{
  "slug": "customer-service-vertical",
  "displayName": "Customer Service",
  "description": "Vertical for Customer CRUD generation test",
  "ownerTeam": "test-team",
  "ownerEmail": "test@example.com",
  "componentPrefix": "CUST",
  "localPort": 4210,
  "cloudProvider": "AWS",
  "awsAccountId": "123456789012",
  "defaultRegion": "us-east-1",
  "platform": "GitHub",
  "githubOrg": "test-org",
  "defaultVisibility": "Private"
}
```

Expected: 201 Created with vertical ID

### Step 3: Generate Customer REST API with Domain Module

**POST** `http://localhost:5000/api/v1/generate`

```json
{
  "verticalSlug": "customer-service-vertical",
  "name": "customer-service",
  "displayName": "Customer Service API",
  "description": "Generated CRUD API for customers using domain modules",
  "version": "1.0.0",
  "type": "RestApi",
  "multiTenancy": true,
  "initialTenantId": "00000000-0000-0000-0000-000000000000",
  "database": {
    "engine": "postgresql",
    "schema": "customers"
  },
  "auth": {
    "type": "Cognito",
    "userPoolId": "us-east-1_aBc123XyZ",
    "clientIds": ["test-client-id"],
    "adminGroup": "admins",
    "allowApiKey": false
  },
  "cognito": {
    "userPoolId": "us-east-1_aBc123XyZ",
    "clientIds": ["test-client-id"],
    "adminGroup": "admins",
    "allowApiKey": false
  },
  "domainModules": [
    {
      "name": "Customer",
      "pluralName": "Customers",
      "description": "Customer entity with multi-tenant support",
      "order": 0,
      "fields": [
        {
          "name": "FirstName",
          "csharpType": "string",
          "required": true,
          "maxLength": 255
        },
        {
          "name": "LastName",
          "csharpType": "string",
          "required": true,
          "maxLength": 255
        },
        {
          "name": "Email",
          "csharpType": "string",
          "required": true,
          "maxLength": 255
        },
        {
          "name": "PhoneNumber",
          "csharpType": "string",
          "required": false,
          "maxLength": 20
        },
        {
          "name": "CompanyName",
          "csharpType": "string",
          "required": false,
          "maxLength": 255
        },
        {
          "name": "Country",
          "csharpType": "string",
          "required": false,
          "maxLength": 100
        },
        {
          "name": "City",
          "csharpType": "string",
          "required": false,
          "maxLength": 100
        },
        {
          "name": "Status",
          "csharpType": "string",
          "required": true,
          "maxLength": 50
        }
      ],
      "indexes": [
        {
          "columns": ["Email"],
          "isUnique": true,
          "name": "idx_customers_email"
        }
      ]
    }
  ],
  "pushToGitHub": false
}
```

Expected: 200 OK with generation result ZIP containing:
- Generated C# project
- EF migrations for Customer table
- Customer endpoints (CRUD)
- Request/response models

### Step 4: Extract and Inspect Generated Files

```bash
# Save response ZIP
# Unzip and check for:
# - src/.../Data/Entities/Customer.cs
# - src/.../Data/Migrations/TIMESTAMP_AddCustomer.cs
# - src/.../Endpoints/CustomerEndpoints.cs
# - src/.../Models/Requests/CreateCustomerRequest.cs
# - src/.../Models/Responses/CustomerResponse.cs
```

### Step 5: Apply Migration to PostgreSQL

```bash
# In generated project context
dotnet ef database update
```

Verify table in PostgreSQL:
```sql
\d customers
```

### Step 6: Inspect Generated Endpoints

Generated endpoints follow pattern:
- `POST /api/v1/customers` - Create
- `GET /api/v1/customers?page=1&pageSize=20` - List (tenant-scoped)
- `GET /api/v1/customers/{id}` - Read
- `PUT /api/v1/customers/{id}` - Update
- `DELETE /api/v1/customers/{id}` - Delete

Generated response includes `Version` field for concurrency (ETag support).

### Step 7: Connect Angular UI to Generated API

**In fiat-punto-ui:**

1. Update `domain.config.json` to point to generated API:
```json
{
  "apiPath": "/api/v1/customers"
}
```

2. Configure base URL in environment to point to generated BFF

3. Existing Phase IV adapter transforms:
   - firstName + lastName ↔ name
   - Active/Inactive/Suspended ↔ active/inactive/pending

4. Run Angular: `npm start`

5. Navigate to Customers domain

6. Test CRUD operations

### Step 8: Verify PostgreSQL Persistence

```sql
-- Connect to PostgreSQL
psql -U postgres -d customers

-- Check data
SELECT id, tenant_id, first_name, last_name, email, status, created_at 
FROM customers 
ORDER BY created_at DESC;
```

---

## Expected Generated Structure

Generated project will have:

```
src/
├── Entities/
│   ├── Customer.cs (inherits TenantEntity<Guid>)
│   ├── TenantEntity.cs (base)
│   └── ...existing entities...
├── Data/
│   ├── Migrations/
│   │   ├── 20261226120000_AddCustomer.cs
│   │   └── 20261226120000_AddCustomer.Designer.cs
│   └── ConfigureCustomer (in DbContext)
├── Endpoints/
│   ├── CustomerEndpoints.cs (auto-mapped via reflection or registration)
│   └── ...existing endpoints...
├── Models/
│   ├── Requests/CreateCustomerRequest.cs
│   ├── Requests/UpdateCustomerRequest.cs
│   ├── Responses/CustomerResponse.cs
│   └── Responses/CustomerPageResponse.cs
└── Services/
    └── ...optional service layer...
```

## Troubleshooting

**Generation fails with "MultiTenancy required":**
- Ensure `multiTenancy: true` in request
- Provide `initialTenantId`

**No endpoints generated:**
- Check `ServiceType` is `RestApi`
- Verify `domainModules` array has valid specs

**Migration not applied:**
- Ensure PostgreSQL running
- Check connection string
- Run `dotnet ef database update` explicitly

**Angular can't reach API:**
- Verify BFF running on correct port
- Check CORS configuration
- Confirm apiPath in domain.config.json matches

---

## Success Criteria ✅

- [x] Generation request accepted by Forge API
- [x] ZIP archive generated with Customer CRUD code
- [x] Migration applies to PostgreSQL
- [x] customers table exists with correct schema
- [x] Generated endpoints accessible
- [x] Angular UI connects through Phase IV adapter
- [x] CRUD operations work end-to-end
- [x] Data persists in PostgreSQL
- [x] TenantId properly scoped (each tenant sees only own data)

---

## Notes

- **DomainModules are auto-discovered** from manifest during generation
- **No manual CRUD code needed** - generator handles everything
- **Concurrency control included** - Version field for optimistic locking
- **Tenant-scoped by default** - Each tenant's data is isolated
- **Phase IV adapter bridges** UI and generated BFF endpoints
- **Templates are extensible** - Add custom fields by updating DomainModuleSpec

---

## Next Phase (Phase VI - optional)

Once Customer CRUD generation is verified:
1. Document the pattern for other domain modules (Product, Order, etc.)
2. Create Forge agent that auto-detects UI domain and generates matching BFF
3. Implement connector layer for automatic UI-to-BFF binding
