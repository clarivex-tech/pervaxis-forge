# BFF Migration Generation — Investigation Report

**Date:** December 26, 2026  
**Goal:** Auto-generate EF Core migration files in print-bff-module-generator  
**Scope:** Phase I — basic entity tables, keys, indexes, and conventions

---

## 1. Current State Analysis

### 1.1 Migration System Already Exists

The REST API print template **already generates migrations**:
- Located: `Templates/rest-api/src/__PROJECT__/Data/Migrations/`
- Pre-seeded migrations include:
  - `AddOutboxMessages` (transaction logging)
  - `AddTenants` (multi-tenancy)
  - `AddWorkspaceTasks` (workspace reference domain)
  - `AddEntitlements` (feature flags)
  - Various platform role/link migrations

### 1.2 Migration Template Structure

**File naming convention:**
```
{TIMESTAMP}_{MigrationName}.cstemplate.sbn     (migration code)
{TIMESTAMP}_{MigrationName}.Designer.cstemplate.sbn  (EF snapshot)
```

**Example: AddTenants migration** (`20260101000000_AddTenants.cstemplate.sbn`):
```csharp
{{ if model.manifest.tenant_ready }}
using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace {{ model.names.namespace }}.Data.Migrations
{
    public partial class AddTenants : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new { ... },
                constraints: table => { ... }
            );
            migrationBuilder.InsertData(...);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tenants");
        }
    }
}
{{ end }}
```

**Key observations:**
- Uses Scriban templating syntax (`.sbn`)
- Conditional rendering: `{{ if model.manifest.tenant_ready }}`
- Full access to `model` context (manifest, names, tenant info)
- Covers both Up() and Down() migrations
- EF Core MigrationBuilder API used directly

### 1.3 Template Model Structure

From `TemplateModelBuilder.cs`:
```csharp
public class TemplateModel
{
    public ForgeManifest Manifest { get; init; }
    public string DefaultTenantId { get; init; }
    public DerivedNames DerivedNames { get; init; }  // namespace, class, DB schema, etc.
    public string CloudProvider { get; init; }
    public List<SelectedModule> SelectedModules { get; init; }
    public DateTime CurrentYear { get; init; }
    public string GenesisVersion { get; init; }
}
```

**Derived names available to templates:**
- `DotNetNamespace` → migration namespace
- `DotNetClassName` → DbContext class name
- `DatabaseSchema` → schema name
- `ApiBaseRoute` → API route prefix

### 1.4 Generation Pipeline

```
1. PrintGenerator.GenerateAsync(manifest)
   ↓
2. TemplateModelBuilder.Build(manifest) → TemplateModel
   ↓
3. FileGenerator.GenerateAsync(templateRoot, model)
   ↓
4. Scriban engine renders all .sbn files
   ↓
5. ZipPackager.Package(files) → byte[]
```

---

## 2. Current Gap: Domain Modules

The REST API template generates **platform-level migrations** (Tenants, OutboxMessages, Workspace Tasks).

**Missing:** Migrations for **domain modules** (Products, Customers, Orders, etc.) that users add via manifest or manual module generation.

### 2.1 How Domain Modules Are Currently Added

User flow today:
1. Generate initial REST API print (gets DbContext + base migrations)
2. Manually add DbSet<Product> to DbContext
3. Manually create entity class (Product.cs)
4. Manually create EF Core configuration (ProductConfiguration.cs)
5. **Manually run:** `dotnet ef migrations add AddProductsTable`
6. **Manually run:** `dotnet ef database update`

### 2.2 Desired: Auto-Generate Migration for Domain Modules

When a print is generated WITH domain modules specified:
1. Generator creates DbContext, entity, configuration
2. **Generator creates migration file** (new)
3. User runs: `dotnet ef database update` (no manual `migrations add` needed)

---

## 3. Implementation Path

### 3.1 Option A: Extend Manifest to Include Domain Modules (Minimal)

Add a new manifest section:
```json
{
  "product": "FiatPunto",
  "serviceName": "products-service",
  "serviceType": "RestApi",
  "multiTenancy": true,
  "domainModules": [
    {
      "name": "Product",
      "pluralName": "Products",
      "fields": [
        { "name": "Sku", "type": "string", "maxLength": 50, "required": true },
        { "name": "Name", "type": "string", "maxLength": 200, "required": true },
        { "name": "Price", "type": "decimal", "precision": 18, "scale": 2 },
        { "name": "Status", "type": "string", "default": "\"Active\"" }
      ],
      "indexes": [
        { "columns": ["Sku"], "isUnique": true },
        { "columns": ["Status"] }
      ]
    }
  ]
}
```

**Pros:**
- Single manifest defines everything
- Generator knows all details upfront
- One step to get migrations + entities + config

**Cons:**
- Requires new manifest schema + validation
- More complex manifest parsing
- Not flexible if user wants custom entity logic

### 3.2 Option B: Separate Module Definition (Cleaner for Future)

Keep manifest simple. Users define modules in a separate `.modules.json` file:
```json
{
  "modules": [
    {
      "name": "Product",
      "namespace": "FiatPunto.Products",
      "fields": [...]
    }
  ]
}
```

Then a separate **`print-bff-module-generator` agent** (or CLI command) reads this and generates:
- Entity model
- EF configuration
- Migration
- Unit tests

**Pros:**
- Cleaner separation of concerns
- Existing BFF scaffold doesn't change
- Works with existing prints (can add modules to existing projects)

**Cons:**
- Requires users to learn two tools/files
- Initial setup more complex

### 3.3 Recommendation: Option B (Staged Implementation)

**Phase I:** Keep it simple. Manual module addition + migration, but add a **module generation template** that creates migration alongside entity + config.

**Phase II (future):** If this becomes common, build `print-bff-module-generator` as a full agent.

---

## 4. Phase I: Smallest Implementation

### 4.1 Goal

When a developer manually adds a domain module (entity, DbContext DbSet, configuration), they can run a command or agent that generates the migration file automatically.

### 4.2 What We'll Build

**New template file:**
```
Templates/rest-api/src/__PROJECT__/Data/Migrations/
  → {TIMESTAMP}_{ModuleName}.cstemplate.sbn          (migration code)
  → {TIMESTAMP}_{ModuleName}.Designer.cstemplate.sbn (snapshot)
```

**Template input from user (simple YAML or JSON):**
```yaml
moduleName: Product
pluralName: Products
fields:
  - name: Sku
    type: string
    maxLength: 50
    required: true
    index: unique
  - name: Name
    type: string
    maxLength: 200
    required: true
  - name: Price
    type: decimal(18,2)
    nullable: true
  - name: Status
    type: string
    default: "Active"
    index: true
multiTenant: true
```

**Template output:**
- Migration file with correct naming: `20261226143000_AddProductsTable.cs`
- Columns matching the input spec
- Indexes (unique + regular)
- TenantId column (if multi-tenant)
- Composite primary key: (TenantId, Id) if multi-tenant, else just (Id)

### 4.3 Scriban Template (the Migration Renderer)

Create: `Templates/rest-api/Module.Migration.cstemplate.sbn`

```scriban
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace {{ model.module_namespace }}.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add{{ model.module_plural_name }} : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "{{ model.table_name | downcase }}",
                columns: table => new
                {
                    {{ if model.is_multi_tenant }}
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    {{ end }}
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    {{ for field in model.fields }}
                    {{ field.name }} = table.Column<{{ field.csharp_type }}>(
                        type: "{{ field.postgres_type }}"{{ if field.max_length }}, 
                        maxLength: {{ field.max_length }}{{ end }}{{ if field.precision }}, 
                        precision: {{ field.precision }}{{ end }}{{ if field.scale }}, 
                        scale: {{ field.scale }}{{ end }},
                        nullable: {{ field.nullable | downcase }},
                        {{ if field.default }}defaultValue: {{ field.default }}{{ end }}
                    ),
                    {{ end }}
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    {{ if model.is_multi_tenant }}
                    table.PrimaryKey("PK_{{ model.table_name | downcase }}", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_{{ model.table_name | downcase }}_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    {{ else }}
                    table.PrimaryKey("PK_{{ model.table_name | downcase }}", x => x.Id);
                    {{ end }}
                });
            
            {{ for index in model.indexes }}
            {{ if index.is_unique }}
            migrationBuilder.CreateIndex(
                name: "IX_{{ model.table_name | downcase }}_{{ index.columns | join "_" | downcase }}",
                table: "{{ model.table_name | downcase }}",
                columns: new[] { {{ index.columns | map: 'x => x' | join ", " }} },
                unique: true);
            {{ else }}
            migrationBuilder.CreateIndex(
                name: "IX_{{ model.table_name | downcase }}_{{ index.columns | join "_" | downcase }}",
                table: "{{ model.table_name | downcase }}",
                columns: new[] { {{ index.columns | map: 'x => x' | join ", " }} });
            {{ end }}
            {{ end }}
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "{{ model.table_name | downcase }}");
        }
    }
}
```

### 4.4 Agent Input

A simple agent (or CLI tool) would receive:

```json
{
  "projectRoot": "/path/to/api/project",
  "moduleName": "Product",
  "pluralName": "Products",
  "namespace": "FiatPunto.Products",
  "fields": [
    {
      "name": "Sku",
      "csharpType": "string",
      "postgresType": "character varying(50)",
      "maxLength": 50,
      "nullable": false,
      "index": "unique"
    },
    {
      "name": "Name",
      "csharpType": "string",
      "postgresType": "character varying(200)",
      "maxLength": 200,
      "nullable": false
    },
    {
      "name": "Price",
      "csharpType": "decimal",
      "postgresType": "numeric(18,2)",
      "precision": 18,
      "scale": 2,
      "nullable": true
    },
    {
      "name": "Status",
      "csharpType": "string",
      "postgresType": "character varying(32)",
      "maxLength": 32,
      "nullable": false,
      "default": "\"Active\""
    }
  ],
  "isMultiTenant": true,
  "indexes": [
    { "columns": ["Sku"], "isUnique": true },
    { "columns": ["Status"] }
  ]
}
```

### 4.5 Output

Generated migration file:
```
Migrations/20261226143022_AddProductsTable.cs
```

Timestamp chosen by:
- Reading existing migration files in `Migrations/`
- Getting the latest timestamp
- Incrementing by a small offset (e.g., +1 second, or use DateTime.UtcNow.Ticks)

---

## 5. Implementation Steps (Smallest-First)

### Step 1: Create Migration Template File
- File: `Templates/rest-api/Module.Migration.cstemplate.sbn`
- Render table creation with fields, indexes, foreign keys
- Support multi-tenancy pattern

### Step 2: Create Migration Template Model
- Class: `ModuleMigrationModel`
- Properties: module name, fields, indexes, namespace, table name
- Type mapping: C# type → PostgreSQL type

### Step 3: Create a Generator Helper (C#)
- Class: `ModuleMigrationGenerator`
- Method: `GenerateMigrationAsync(ModuleMigrationModel, outputPath)`
- Generates timestamp-based migration filename
- Renders Scriban template
- Writes both `.cs` and `.Designer.cs` files

### Step 4: Expose via CLI or Agent
- CLI command: `forge module generate-migration` (optional, may not build full CLI)
- OR agent: `print-bff-module-generator` (simple agent that calls helper)

### Step 5: Test End-to-End
- Create a test manifest for `Products` module
- Generate migration
- Verify migration compiles
- Run `dotnet ef database update`
- Verify table in PostgreSQL

---

## 6. Multi-Tenancy Considerations

### 6.1 Composite Primary Key Pattern

Multi-tenant entities use:
```csharp
table.PrimaryKey("PK_products", x => new { x.TenantId, x.Id });
```

This ensures:
- Each tenant's products are isolated at database level
- No accidental cross-tenant queries
- Foreign key to `tenants` table enforced

### 6.2 Row-Level Filtering (EF Core)

The DbContext applies a global query filter:
```csharp
// In ProductDbContext
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Product>()
        .HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
}
```

The migration doesn't generate this—it's part of the entity configuration. But the migration must create the `TenantId` column and FK.

### 6.3 Template Conditional

```scriban
{{ if model.is_multi_tenant }}
TenantId = table.Column<Guid>(type: "uuid", nullable: false),
{{ end }}
```

---

## 7. Known Conventions to Follow

### 7.1 Table Naming

- Plural form in snake_case: `Products` → `products`
- Used by EF Core default
- Match existing tables: `tenants`, `outbox_messages`, `workspace_tasks`

### 7.2 Column Naming

- PascalCase in C#: `Id`, `TenantId`, `CreatedAt`
- Snake_case in SQL: Not needed (EF Core table attribute handles)
- Actually: EF default uses column name as-is, so stay with PascalCase

### 7.3 Key Columns (Always Include)

- `Id` (Guid, PK or part of composite PK)
- `TenantId` (Guid, if multi-tenant, part of composite PK + FK)
- `CreatedAt` (DateTimeOffset, managed by entity)
- `UpdatedAt` (DateTimeOffset, managed by entity)

### 7.4 Indexes

- Always create for foreign keys
- Create for frequently queried columns (Status, Sku)
- Unique indexes for natural keys (Sku)
- Name pattern: `IX_{table}_{columns}`

---

## 8. Validation Checklist (What We'll Test)

- [ ] Migration file generated with correct timestamp
- [ ] Migration file name: `{TIMESTAMP}_Add{ModuleName}.cs`
- [ ] Designer file generated: `{TIMESTAMP}_Add{ModuleName}.Designer.cs`
- [ ] Namespace matches project structure
- [ ] Table created with all fields
- [ ] Column types correct (string → character varying, Guid → uuid)
- [ ] MaxLength constraints applied
- [ ] Nullable/not-null correct
- [ ] TenantId column present (if multi-tenant)
- [ ] Composite primary key correct (if multi-tenant)
- [ ] Foreign key to tenants table (if multi-tenant)
- [ ] Indexes created correctly
- [ ] Migration compiles: `dotnet build`
- [ ] EF migrations list includes new migration
- [ ] Migration applies: `dotnet ef database update`
- [ ] Table appears in PostgreSQL
- [ ] Column types match specification

---

## 9. Sample Output (What Success Looks Like)

### Input (YAML/JSON)

```yaml
moduleName: Product
pluralName: Products
fields:
  - name: Sku
    type: string
    maxLength: 50
    required: true
    index: unique
  - name: Name
    type: string
    maxLength: 200
    required: true
  - name: Price
    type: decimal
    precision: 18
    scale: 2
  - name: Status
    type: string
    maxLength: 32
    default: Active
    index: true
multiTenant: true
```

### Output (Generated Migration)

**File:** `Migrations/20261226143022_AddProductsTable.cs`

```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FiatPunto.Products.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "Active"),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_products", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_products_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_products_Sku",
                table: "products",
                column: "Sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_Status",
                table: "products",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "products");
        }
    }
}
```

**Then user runs:**
```bash
dotnet ef database update
```

**Result:** `products` table created in PostgreSQL with all columns, keys, indexes, constraints.

---

## 10. Recommendation

**Proceed with implementation:** Yes. The infrastructure exists (Scriban templating, FileGenerator, migration pattern). We just need to:

1. Create the migration template
2. Build a simple generator helper class
3. Create an agent (or CLI command) that takes module spec and generates migration
4. Test with one sample module (Products or Customers)

**Effort estimate:** 6-8 hours (Phase I, MVP)

---

**End of Investigation**
