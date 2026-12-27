# BFF Migration Generation — Investigation Summary

**Completed:** Investigation of print-bff-module-generator auto-migration feature  
**Documents Created:** 2 (Analysis + Proposal)  
**Status:** Ready for implementation

---

## Key Findings

### ✅ Infrastructure Already Exists

1. **Scriban templating engine** — renders `.sbn` files with model context
2. **FileGenerator** — writes rendered templates to files  
3. **Migration pattern** — existing migrations show field types, indexes, FK, multi-tenancy
4. **Multi-tenancy support** — AddTenants migration demonstrates composite keys and FK pattern

### ✅ Migration Templates Already Present

REST API template ships with pre-built migrations:
- `AddOutboxMessages` — transaction logging
- `AddTenants` — multi-tenancy baseline
- `AddWorkspaceTasks` — workspace reference domain
- Multiple platform-level migrations

**Example:** `20260101000000_AddTenants.cstemplate.sbn` shows the exact pattern we need.

### ❌ What's Missing

No migration generation for **user-defined domain modules** (Products, Customers, Orders).

Current workflow requires:
1. User manually adds DbSet to DbContext
2. User manually creates entity class
3. User manually creates EF configuration
4. **User manually runs:** `dotnet ef migrations add AddProductsTable`
5. User runs: `dotnet ef database update`

---

## Smallest Implementation Path

### Phase I: Migration Template Only

**What we'll build:**

1. **Scriban template** — `Module.Migration.cstemplate.sbn`
   - Accepts: module name, fields, indexes, tenant info
   - Renders: complete EF Core migration with Up() / Down()
   - Supports: multi-tenancy (composite keys, FK to tenants)

2. **Generator helper** — `ModuleMigrationGenerator.cs`
   - Input: ModuleMigrationModel (name, fields, indexes)
   - Output: timestamp-based migration filename
   - Generates unique timestamp (reads existing migrations, increments)

3. **Migration model** — `ModuleMigrationModel.cs`
   - Holds module spec (name, fields, indexes, namespace)
   - Field type mapping (C# → PostgreSQL)
   - Index definitions

### Phase II: Full Agent (Future)

Add `print-bff-module-generator` to generate entity model + configuration + migration in one step.

---

## Implementation Details

### Template (Scriban)

```
Input:  model.module_name, model.fields[], model.indexes[]
Output: Complete migration file with field definitions, indexes, constraints
```

Key features:
- Multi-tenant support (checks `model.is_multi_tenant`)
- Field type conversion
- Index creation (unique + regular)
- Foreign key to tenants table
- Proper column constraints

### Model Class

```csharp
ModuleMigrationModel {
  string ModuleName
  string TableName
  string Namespace
  bool IsMultiTenant
  List<FieldDefinition> Fields
  List<IndexDefinition> Indexes
}
```

### Generator Helper

```csharp
GenerateMigrationAsync(model, outputPath)
  → Reads existing migrations
  → Generates unique timestamp
  → Renders template
  → Returns (mainFile, designerFile)
```

---

## Effort Estimate

| Task | Hours |
|---|---|
| Create Scriban template | 1–2 |
| Create model class | 0.5 |
| Create generator helper | 1–1.5 |
| Integration testing | 1–2 |
| Edge cases & validation | 1 |
| **Total** | **5–7** |

---

## Conventions to Follow

### Table Naming
- Plural, snake_case: `Products`, `Customers`, `Invoices`

### Column Naming
- PascalCase: `Id`, `TenantId`, `Sku`, `Status`, `CreatedAt`, `UpdatedAt`

### Keys (Always Include)
```
TenantId (Guid, if multi-tenant)
Id (Guid, PK or part of composite PK)
CreatedAt (DateTimeOffset)
UpdatedAt (DateTimeOffset)
```

### Indexes
- Unique indexes for natural keys (Sku)
- Regular indexes for queries (Status, Status)
- Foreign key indexes (automatic)

### Multi-Tenancy Pattern
```csharp
// Composite primary key
table.PrimaryKey("PK_products", x => new { x.TenantId, x.Id });

// Foreign key to tenants
table.ForeignKey(
    name: "FK_products_tenants_TenantId",
    column: x => x.TenantId,
    principalTable: "tenants",
    principalColumn: "Id",
    onDelete: ReferentialAction.Cascade);
```

---

## Validation Plan

**After implementation, test:**

1. ✅ Template renders without errors
2. ✅ Migration file created with correct timestamp
3. ✅ Namespace matches project structure
4. ✅ All fields present with correct PostgreSQL types
5. ✅ Multi-tenant columns/keys correct (if multi-tenant)
6. ✅ Indexes created with correct names
7. ✅ Migration compiles: `dotnet build`
8. ✅ EF migrations command recognizes new migration
9. ✅ `dotnet ef database update` applies migration
10. ✅ Table appears in PostgreSQL with all constraints

---

## Sample Output

**Input (Module Spec):**
```json
{
  "moduleName": "Product",
  "pluralName": "Products",
  "fields": [
    { "name": "Sku", "type": "string", "maxLength": 50, "required": true, "index": "unique" },
    { "name": "Name", "type": "string", "maxLength": 200, "required": true },
    { "name": "Status", "type": "string", "maxLength": 32, "default": "Active" }
  ],
  "isMultiTenant": true
}
```

**Output (Generated Migration File):**

```
Migrations/20261226143022_AddProductsTable.cs

using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FiatPunto.Products.Data.Migrations
{
    public partial class AddProductsTable : Migration
    {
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
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "products");
        }
    }
}
```

**User then runs:**
```bash
dotnet ef database update
```

✅ Done. Table created with all constraints.

---

## Next Steps

### Ready to Implement?

1. Create migration template: `Module.Migration.cstemplate.sbn`
2. Create migration model: `ModuleMigrationModel.cs`
3. Create generator helper: `ModuleMigrationGenerator.cs`
4. Test with sample module (Products)
5. Verify: `dotnet ef database update` works

### Questions Before Proceeding

- Confirm Phase I scope: Migration template only? Or full agent in Phase I?
- Confirm testing approach: Unit tests, integration tests, or manual validation?
- Any constraints on where migration files are written (always `src/__PROJECT__/Data/Migrations/`)?

---

**Status: Investigation Complete ✅**  
**Ready: Yes, proceed with implementation**  
**Risk Level: Low (follows existing patterns)**  
**Effort: 5–7 hours**

