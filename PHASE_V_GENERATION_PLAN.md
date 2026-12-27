# Phase V: Customer CRUD Generation - Implementation Plan

## Goal
Use the existing Pervaxis DomainModuleSpec and Forge generation system to generate Customer CRUD end-to-end.

## Strategy: KISS

1. Define Customer as a DomainModuleSpec
2. Create a minimal manifest with Customer module
3. Run existing generation pipeline
4. Connect generated endpoints to Angular UI
5. Verify PostgreSQL persistence

## Step 1: Customer DomainModuleSpec

```csharp
var customerModule = new DomainModuleSpec
{
    Name = "Customer",
    PluralName = "Customers",
    Description = "Customer domain entity with Phase IV UI adapter support",
    Order = 0,
    Fields = new List<FieldSpec>
    {
        new FieldSpec { Name = "FirstName", CSharpType = "string", Required = true, MaxLength = 255 },
        new FieldSpec { Name = "LastName", CSharpType = "string", Required = true, MaxLength = 255 },
        new FieldSpec { Name = "Email", CSharpType = "string", Required = true, MaxLength = 255 },
        new FieldSpec { Name = "PhoneNumber", CSharpType = "string", Required = false, MaxLength = 20 },
        new FieldSpec { Name = "CompanyName", CSharpType = "string", Required = false, MaxLength = 255 },
        new FieldSpec { Name = "Country", CSharpType = "string", Required = false, MaxLength = 100 },
        new FieldSpec { Name = "City", CSharpType = "string", Required = false, MaxLength = 100 },
        new FieldSpec { Name = "Status", CSharpType = "string", Required = true, MaxLength = 50 },
    },
    Indexes = new List<IndexSpec>
    {
        new IndexSpec { Columns = new[] { "Email" }.ToList(), IsUnique = true },
    },
};
```

## Step 2: Minimal Generation Request

```json
{
  "verticalSlug": "customer-service-vertical",
  "name": "customer-service",
  "displayName": "Customer Service API",
  "description": "Generated CRUD API for customers",
  "version": "1.0.0",
  "type": "RestApi",
  "multiTenancy": true,
  "initialTenantId": "00000000-0000-0000-0000-000000000000",
  "database": {
    "engine": "postgresql"
  },
  "auth": {
    "type": "Cognito",
    "userPoolId": "us-east-1_12345678",
    "clientIds": ["test-client"],
    "adminGroup": "admins",
    "allowApiKey": false
  },
  "domainModules": [
    {
      "name": "Customer",
      "pluralName": "Customers",
      "description": "Customer domain entity",
      "order": 0,
      "fields": [
        { "name": "FirstName", "csharpType": "string", "required": true, "maxLength": 255 },
        { "name": "LastName", "csharpType": "string", "required": true, "maxLength": 255 },
        { "name": "Email", "csharpType": "string", "required": true, "maxLength": 255 },
        { "name": "PhoneNumber", "csharpType": "string", "required": false, "maxLength": 20 },
        { "name": "CompanyName", "csharpType": "string", "required": false, "maxLength": 255 },
        { "name": "Country", "csharpType": "string", "required": false, "maxLength": 100 },
        { "name": "City", "csharpType": "string", "required": false, "maxLength": 100 },
        { "name": "Status", "csharpType": "string", "required": true, "maxLength": 50 }
      ],
      "indexes": [
        { "columns": ["Email"], "isUnique": true }
      ]
    }
  ]
}
```

## Step 3: Generation Pipeline Flow

```
GenerationRequest (JSON)
    ↓
ForgeManifest (C#)
    ↓
DomainModuleSpec[] parsed
    ↓
DomainModuleMetadataBuilder
    ↓
GeneratedDomainModule[]
    ↓
MigrationGenerator → generates Migration.Up/Down
    ↓
TemplateModelBuilder
    ↓
PrintGenerator → templates render
    ↓
Generated files:
  - src/.../Data/Entities/Customer.cs
  - src/.../Data/Migrations/20261226120000_AddCustomer.cs
  - src/.../Data/Models/CustomerRequest.cs
  - src/.../Data/Models/CustomerResponse.cs
  - src/.../Endpoints/CustomerEndpoints.cs
  - src/.../Services/CustomerService.cs
```

## Step 4: Generated Artifacts Expected

**Entity:**
```csharp
public class Customer : TenantEntity<Guid>
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? CompanyName { get; set; }
    public string? Country { get; set; }
    public string? City { get; set; }
    public string Status { get; set; }
    // TenantEntity provides: TenantId, CreatedAt, UpdatedAt, DeletedAt
}
```

**Endpoints (auto-generated from template):**
- POST /api/v1/customers → Create
- GET /api/v1/customers → List (paginated, tenant-scoped)
- GET /api/v1/customers/{id} → Read
- PUT /api/v1/customers/{id} → Update (with optimistic concurrency)
- DELETE /api/v1/customers/{id} → Delete

**Migration:**
```csharp
public partial class AddCustomer : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "customers",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                first_name = table.Column<string>(type: "character varying(255)", nullable: false),
                last_name = table.Column<string>(type: "character varying(255)", nullable: false),
                email = table.Column<string>(type: "character varying(255)", nullable: false),
                phone_number = table.Column<string>(type: "character varying(20)", nullable: true),
                company_name = table.Column<string>(type: "character varying(255)", nullable: true),
                country = table.Column<string>(type: "character varying(100)", nullable: true),
                city = table.Column<string>(type: "character varying(100)", nullable: true),
                status = table.Column<string>(type: "character varying(50)", nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_customers", x => x.id);
                table.ForeignKey("fk_customers_tenant_id", x => x.tenant_id, "tenants", "id");
            });
        
        migrationBuilder.CreateIndex("idx_customers_email", "customers", "email", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("customers");
    }
}
```

## Step 5: Connect to Angular UI

**UI→BFF Integration:**
1. BFF generates endpoints at `/api/v1/customers`
2. Generated endpoints return Customer response with Version (ETag support)
3. Phase IV adapter in Angular maps:
   - firstName + lastName ↔ name field
   - Active/Inactive/Suspended ↔ active/inactive/pending
4. Angular CustomerApi calls generated endpoints
5. Data flows: Angular UI → Phase IV Adapter → Generated BFF → PostgreSQL

**TenantId Handling:**
- Generated endpoints filter by current tenant (from JWT claim)
- UI doesn't need to send tenantId (extracted from auth)
- Each tenant sees only their own customers

## Step 6: Verification

**Build & Test:**
```bash
cd pervaxis-forge-api
dotnet build
dotnet ef database update  # Apply migrations
dotnet test
```

**Manual Test (Swagger):**
1. POST /api/v1/customers with Customer data
2. GET /api/v1/customers to list (verify tenant-scoped)
3. GET /api/v1/customers/{id} to read
4. PUT /api/v1/customers/{id} with concurrency header
5. DELETE /api/v1/customers/{id}

**PostgreSQL Verify:**
```sql
SELECT * FROM customers WHERE tenant_id = '...';
```

**Angular UI Test:**
- Run fiat-punto-ui
- Navigate to Customers domain
- Create, read, edit, delete customer
- Verify data persists in PostgreSQL

## Expected Outcome

✅ Customer CRUD generated from DomainModuleSpec
✅ PostgreSQL table created with migration
✅ RESTful endpoints available at `/api/v1/customers`
✅ Tenant-scoped data isolation
✅ Concurrency control (optimistic locking)
✅ Angular UI connects through Phase IV adapter
✅ Full CRUD flow working end-to-end

## Why This Approach

- **Reuses existing**: DomainModuleSpec, generator, templates
- **No duplication**: Existing infrastructure handles all CRUD
- **KISS**: Only define Customer fields, let generator handle rest
- **Scalable**: Same pattern generates any domain module
- **Proof**: Demonstrates Pervaxis agent can generate customer code
- **Integrated**: Connects to existing UI through Phase IV adapter
