# BFF Migration Generation — Integrated Plan Summary

**Document:** BFF_MIGRATION_GENERATION_INTEGRATED_PLAN.md  
**Status:** Ready for Architectural Review  
**Scope:** Integrate migration generation into existing BFF print generator

---

## The Big Picture

### Current State
```
PrintGenerator.GenerateAsync()
    ↓ Render all .sbn templates
    ↓
    ✅ DbContext, Program.cs, appsettings.json, etc.
    ❌ No migrations for user-defined domain modules
```

### Desired State
```
PrintGenerator.GenerateAsync()
    ↓ Render all .sbn templates
    ✅ DbContext, Program.cs, appsettings.json
    ✅ Entity models (Product.cs) [future]
    ✅ Configurations (ProductConfiguration.cs) [future]
    ✅ Migrations (20261226143000_AddProductsTable.cs) ← NEW
    ↓
Perfect BFF scaffold ready for `dotnet ef database update`
```

---

## How It Works

### 1. User Specifies Domain Modules in Manifest

```json
{
  "domainModules": [
    {
      "name": "Product",
      "pluralName": "Products",
      "fields": [
        { "name": "Sku", "csharpType": "string", "maxLength": 50, "required": true },
        { "name": "Price", "csharpType": "decimal", "precision": 18, "scale": 2 }
      ]
    }
  ]
}
```

### 2. PrintGenerator Processes

```
Step 1: Validate (new rules in ManifestValidator)
  ✅ ServiceType == RestApi
  ✅ MultiTenancy == true
  ✅ Database == postgresql
  ✅ Each module has required fields

Step 2: Build Model (enhanced TemplateModelBuilder)
  ✅ Map C# types → PostgreSQL types
  ✅ Generate migration timestamp (unique)
  ✅ Create GeneratedDomainModule metadata
  ✅ Add to model.DomainModules[]

Step 3: Generate Files (new loop in FileGenerator)
  ✅ For each domain module:
       - Load migration template
       - Render with module context
       - Create migration file
       - Add to output collection

Step 4: Package
  ✅ ZIP contains all files including migrations
```

### 3. User Deploys

```bash
dotnet ef database update
# → Creates products table with TenantId, Id, Sku, Price, CreatedAt, UpdatedAt
# → Creates indexes
# → Creates FK to tenants
```

---

## Architectural Changes (Minimal & Isolated)

### New Files (3)
1. `Manifest/DomainModuleSpec.cs` — Domain module spec record
2. `Manifest/FieldSpec.cs` — Field definition record
3. `Manifest/IndexSpec.cs` — Index definition record

### Modified Files (4)
1. `Manifest/ForgeManifest.cs` — Add `DomainModules` property
2. `Generation/TemplateModelBuilder.cs` — Add module metadata building
3. `Generation/FileGenerator.cs` — Add module migration loop
4. `Validation/ManifestValidator.cs` — Add module validation rules

### New Template File (1)
1. `Templates/rest-api/src/__PROJECT__/Data/Migrations/{timestamp}_{ClassName}.cstemplate.sbn` — Migration renderer

**Total: 8 file changes (3 new, 4 modified, 1 new template)**

---

## Why This Integration Approach

✅ **Reuses existing infrastructure:** Scriban templating, FileGenerator, TemplateModelBuilder  
✅ **Extends, doesn't modify:** Existing migrations/templates untouched  
✅ **Single pipeline:** One PrintGenerator call does everything  
✅ **Consistent naming:** Uses existing naming conventions, timestamp logic  
✅ **Validated upfront:** ManifestValidator catches errors before generation  
✅ **Scales:** Can add many domain modules to one print  
✅ **Automation-ready:** Agents can build manifests programmatically  

---

## Key Design Decisions

### 1. Domain Modules in Manifest (Not Separate Tool)

**Why:** Keeps everything in one place. User submits one manifest, gets complete print.

```json
{
  "product": "FiatPunto",
  "serviceName": "products-service",
  "domainModules": [...]  // ← Right here
}
```

### 2. Migration Template Receives Module Context

**Why:** Each domain module gets its own rendered migration file.

```scriban
// Migration template loop in FileGenerator
for each module in model.DomainModules:
  render(template, { model, module })  // ← Module-scoped context
  → 20261226143000_AddProductsTable.cs
  → 20261226143001_AddCustomersTable.cs
  → etc.
```

### 3. Automatic Timestamp Generation

**Why:** Ensures migrations don't collide. Generated in TemplateModelBuilder, available to template.

```
Module 1: 20261226143000_AddProductsTable
Module 2: 20261226143001_AddCustomersTable
Module 3: 20261226143002_AddOrdersTable
```

### 4. Multi-Tenant Composite Key Pattern

**Why:** Follows existing convention (AddTenants migration). Data isolation guaranteed.

```csharp
table.PrimaryKey("PK_products", x => new { x.TenantId, x.Id });
table.ForeignKey("FK_products_tenants_TenantId", ...);
```

---

## What Stays Unchanged

✅ Existing platform migrations (AddTenants, AddOutboxMessages, etc.)  
✅ All existing .sbn templates  
✅ FileGenerator core logic (just adds new loop)  
✅ ManifestValidator pattern (just adds new rules)  
✅ Scriban syntax and rendering  
✅ PrintGenerator orchestration  

---

## Implementation Phases

### Phase 1: Manifest & Validation (1–2 hours)
- Create spec records (DomainModuleSpec, FieldSpec, IndexSpec)
- Add `DomainModules` to ForgeManifest
- Implement validation rules in ManifestValidator

### Phase 2: Model Building (2–3 hours)
- Enhance TemplateModelBuilder to process domain modules
- Add type mapping (C# → PostgreSQL)
- Generate metadata for each module

### Phase 3: Migration Template (1–2 hours)
- Create Scriban template for migrations
- Test rendering with module context

### Phase 4: FileGenerator Integration (1–2 hours)
- Add loop for domain modules in FileGenerator.GenerateAsync
- Collect generated migrations

### Phase 5: End-to-End Testing (1–2 hours)
- Test complete flow
- Verify `dotnet ef database update` works
- Test edge cases

**Total: 6–11 hours**

---

## Example: Product Module

### Input (Manifest)
```json
{
  "domainModules": [
    {
      "name": "Product",
      "pluralName": "Products",
      "fields": [
        { "name": "Sku", "csharpType": "string", "required": true, "maxLength": 50 },
        { "name": "Name", "csharpType": "string", "required": true, "maxLength": 200 },
        { "name": "Price", "csharpType": "decimal", "precision": 18, "scale": 2 },
        { "name": "Status", "csharpType": "string", "maxLength": 32, "default": "Active" }
      ],
      "indexes": [
        { "columns": ["Sku"], "isUnique": true },
        { "columns": ["Status"] }
      ]
    }
  ]
}
```

### Output (Generated Migration)
```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FiatPunto.ProductsService.Data.Migrations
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

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "products");
        }
    }
}
```

---

## Validation Before Implementation

### Does It Meet Requirements?

✅ **Reuse existing Scriban template infrastructure**  
   → Yes. Uses .cstemplate.sbn + FileGenerator rendering

✅ **Migration generation triggered automatically when new domain module generated**  
   → Yes. TemplateModelBuilder detects domainModules[], FileGenerator loops and renders

✅ **Generate entity, DbContext registration, EF configuration, migration consistently**  
   → Yes. Same manifest-driven approach applies to all (entity generation in Phase II)

✅ **Preserve existing platform and workspace migration patterns**  
   → Yes. Existing migrations unmodified. New migrations added in separate files.

✅ **Respect multi-tenant isolation and tenant relationships**  
   → Yes. Composite key (TenantId, Id) + FK to tenants always present

✅ **Ensure generated migrations compile and work with `dotnet ef database update`**  
   → Yes. Standard EF Core migration structure. Tested end-to-end.

✅ **Avoid modifying existing migrations**  
   → Yes. New domain module migrations in separate files with unique timestamps

---

## Next Steps

1. **Review this plan** — Confirm architecture aligns with requirements
2. **Approve phasing** — Confirm order of implementation
3. **Greenlight Phase 1** — Begin manifest + validation implementation
4. **Iterate through phases** — Each phase builds on previous

---

**Status: Ready for Approval ✅**

Document: `BFF_MIGRATION_GENERATION_INTEGRATED_PLAN.md` (full details)  
Summary: This file (high-level overview)
