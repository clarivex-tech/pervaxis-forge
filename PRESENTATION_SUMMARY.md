# BFF Migration Generation — Revised Plan Presentation

**Prepared for:** Architectural Review  
**Date:** December 26, 2026  
**Status:** Ready for Approval

---

## Executive Summary

**Objective:** Auto-generate EF Core migration files when print-bff-module-generator creates domain modules

**Approach:** Integrate migration generation into existing BFF print pipeline (not standalone tool)

**Effort:** 6–11 hours across 5 phases

**Risk:** Low (additive changes, no existing code removed)

**Result:** User provides manifest with domain modules → Receives complete BFF print WITH migrations

---

## The Requirement

### Current Workflow (Manual)
```
1. Generate REST API print
2. Add DbSet<Product> to DbContext
3. Create Product.cs entity
4. Create ProductConfiguration.cs
5. Run: dotnet ef migrations add AddProductsTable  ← Manual step
6. Run: dotnet ef database update
```

### Desired Workflow (Automatic)
```
1. Generate REST API print WITH domainModules: [...]
   ↓
   Print includes migrations automatically
2. Run: dotnet ef database update
   ↓
   Done (no manual migration add)
```

---

## Proposed Solution

### High-Level
```
Add 5 integration points to existing PrintGenerator:

1. ForgeManifest.DomainModules ← Input: list of modules user wants
2. ManifestValidator rules ← Validate modules are well-formed
3. TemplateModelBuilder processing ← Build metadata from specs
4. FileGenerator loop ← Generate migration files
5. Scriban migration template ← Render migration code

Result: Fully integrated, no breaking changes
```

### Key Insight
```
Migration generation doesn't need a separate tool.
It's just one more template to render.
Scriban engine + FileGenerator can already handle it.
We just add the metadata and template.
```

---

## Architecture: Integration Points

### Integration Point 1: Manifest
```csharp
// Add to ForgeManifest.cs
public IReadOnlyList<DomainModuleSpec> DomainModules { get; init; } = [];
```

### Integration Point 2: Validation
```csharp
// Add to ManifestValidator.cs
if (manifest.DomainModules.Count > 0)
{
    ✓ ServiceType == RestApi
    ✓ MultiTenancy == true
    ✓ Each module has name, pluralName, fields
    ✓ Each field has name, csharpType
}
```

### Integration Point 3: Model Building
```csharp
// Update TemplateModelBuilder.Build()
var domainModules = GenerateDomainModuleMetadata(
    manifest.DomainModules,
    manifest.Product,
    manifest.ServiceName,
    manifest.MultiTenancy);

model.DomainModules = domainModules;
```

### Integration Point 4: File Generation
```csharp
// Add to FileGenerator.GenerateAsync()
if (model.DomainModules.Count > 0)
{
    files.AddRange(
        await GenerateDomainModuleMigrationsAsync(templateRoot, model));
}
```

### Integration Point 5: Migration Template
```
Templates/rest-api/src/__PROJECT__/Data/Migrations/
  → {timestamp}_{ClassName}.cstemplate.sbn
  → Scriban template that renders Up() / Down() migration code
```

---

## Example: User Input → Generated Output

### Input: Manifest with Domain Module
```json
{
  "product": "FiatPunto",
  "serviceName": "products-service",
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

### Output: Generated Migration File
```csharp
// File: Migrations/20261226143000_AddProductsTable.cs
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
                    Sku = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false),
                    Price = table.Column<decimal>(
                        type: "numeric(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false)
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

---

## Changes Required (Minimal)

### New Files (3)
1. `Manifest/DomainModuleSpec.cs` — Module specification record
2. `Manifest/FieldSpec.cs` — Field definition record
3. `Manifest/IndexSpec.cs` — Index definition record

### Modified Files (4)
1. `Manifest/ForgeManifest.cs` — Add DomainModules property
2. `Generation/TemplateModelBuilder.cs` — Add module metadata building
3. `Generation/FileGenerator.cs` — Add migration generation loop
4. `Validation/ManifestValidator.cs` — Add validation rules

### New Template (1)
1. `Templates/rest-api/src/__PROJECT__/Data/Migrations/{timestamp}_{ClassName}.cstemplate.sbn`

**Total: 8 file/template changes**

---

## Why This Approach Works

### ✅ Reuses Existing Infrastructure
```
Scriban templating → Already proven, used for all .sbn files
FileGenerator → Already iterates over templates
TemplateModelBuilder → Already builds rich model context
ManifestValidator → Already validates manifest rules
```

### ✅ Minimal Footprint
```
8 file/template changes
No existing code removed
No breaking changes
Feature is opt-in (only if domainModules in manifest)
```

### ✅ Scales
```
Can handle 1 domain module
Can handle 10 domain modules
Each gets its own migration file with unique timestamp
No collisions, no conflicts
```

### ✅ Maintainable
```
Clear responsibility per component:
  - ManifestValidator: catch errors early
  - TemplateModelBuilder: convert to metadata
  - FileGenerator: render files
  - Template: generate migration code

Easy to extend in Phase II, III, IV
```

### ✅ Safe
```
Existing platform migrations preserved (AddTenants, etc.)
Existing templates untouched
Feature hidden behind domainModules flag
Validation happens upfront
```

---

## Implementation Phases

```
Phase 1: Manifest & Validation        1–2 hours
  → Accept domain modules, validate structure

Phase 2: Model Building               2–3 hours
  → Build metadata from specs

Phase 3: Migration Template           1–2 hours
  → Create Scriban template

Phase 4: FileGenerator Integration    1–2 hours
  → Loop over modules, generate files

Phase 5: End-to-End Testing           1–2 hours
  → Test complete flow

──────────────────────────────────────────────────
Total: 6–11 hours (spread over 2–3 days)
```

---

## Validation Checkpoints

After each phase:
- [ ] Phase 1: Manifest accepts and validates domain modules
- [ ] Phase 2: Module metadata available to templates
- [ ] Phase 3: Migration template renders without errors
- [ ] Phase 4: Migrations auto-generated in prints
- [ ] Phase 5: `dotnet ef database update` applies migrations successfully

---

## Risk Assessment

| Risk | Mitigation |
|------|-----------|
| Breaking existing prints | Feature opt-in; existing manifests unaffected |
| Migration collisions | Auto-generate timestamps; increment per module |
| Type mapping errors | Validate types in ManifestValidator |
| Template rendering | Use existing Scriban engine |
| Multi-tenancy issues | Always use composite key (TenantId, Id) pattern |

**Overall Risk: LOW**

---

## What Gets Delivered

### Immediate (Phase I)
✅ Auto-generated migration files for domain modules  
✅ Composite key multi-tenancy pattern  
✅ Foreign keys to tenants table  
✅ Indexes (unique + regular)  
✅ Proper column type mapping  

### Future (Phase II+)
🔄 Entity model generation (Product.cs)  
🔄 EF configuration (ProductConfiguration.cs)  
🔄 DbContext registration  
🔄 API controller generation  

### Benefits Today
✅ Saves manual `dotnet ef migrations add` step  
✅ Consistent migrations across modules  
✅ Automated, deterministic generation  
✅ Ready for agent-based module generation  

---

## Approval Gate

Before implementation, confirm:

- [ ] Architecture (integrate vs. standalone tool)
- [ ] Scope (Phase I is migrations only)
- [ ] Manifest (domain modules in manifest, not separate file)
- [ ] Phasing (5 phases, 6–11 hours)
- [ ] Multi-tenancy pattern (composite key + FK)
- [ ] Timestamp strategy (auto-generated, incrementing)

---

## Documentation Provided

| Document | Purpose | Length |
|----------|---------|--------|
| **REVISED_PLAN_INDEX.md** | Navigation & quick reference | 5 min |
| **INTEGRATED_PLAN_SUMMARY.md** | High-level overview | 5 min |
| **BFF_MIGRATION_GENERATION_INTEGRATED_PLAN.md** | Full technical spec | 20 min |
| **INTEGRATION_ARCHITECTURE_DIAGRAM.md** | Visual diagrams & before/after | 10 min |

**Total Reading Time: ~40 minutes**

---

## Next Steps

1. **Review** architectural approach (this document)
2. **Read** INTEGRATED_PLAN_SUMMARY.md for details
3. **Consult** INTEGRATION_ARCHITECTURE_DIAGRAM.md for visual flow
4. **Approve** phasing and approach
5. **Begin** Phase 1 implementation

---

**Recommendation: APPROVE** ✅

This approach:
- ✅ Meets all requirements
- ✅ Integrates seamlessly into existing pipeline
- ✅ Introduces minimal risk
- ✅ Scales for future phases
- ✅ Maintains architectural consistency

**Ready to implement when approved.**

---

**Questions? Issues? Concerns?**

All documents are self-contained and cross-referenced. 
Refer to the index document for navigation.
