# BFF Migration Generation — Revised Integrated Plan (Complete)

**Status:** ✅ Architectural Plan Complete — Ready for Approval  
**Requirement:** Integrate migration auto-generation into existing BFF print generator  
**Date:** December 26, 2026

---

## Documents in This Package

### 1. **INTEGRATED_PLAN_SUMMARY.md** ← START HERE (5 min read)
- The big picture
- How it works (4 simple steps)
- Minimal changes needed
- Example: Product module input/output
- Why this approach

**Start with this if you want the gist in 5 minutes.**

### 2. **BFF_MIGRATION_GENERATION_INTEGRATED_PLAN.md** ← FULL SPEC (20 min read)
- Current architecture overview
- Requirements stated clearly
- 5 integration points (each with code)
- Data flow diagram
- Validation rules
- File changes summary
- Phased implementation (5 phases, 6–11 hours total)
- Risks & mitigations

**Read this for complete technical detail and implementation order.**

### 3. **INTEGRATION_ARCHITECTURE_DIAGRAM.md** ← VISUAL GUIDE (10 min read)
- Current PrintGenerator pipeline (ASCII diagram)
- NEW pipeline WITH migration generation (ASCII diagram)
- FileGenerator: Before & After (code side-by-side)
- TemplateModelBuilder: Before & After (code side-by-side)
- ManifestValidator: What gets added (code)
- Data flow: Manifest → Migration file (step-by-step diagram)
- Files modified/created (tree view)
- Integration points table

**Read this if you prefer visual/ASCII diagrams and before/after comparisons.**

---

## Quick Reference

### The Problem
```
Current: User gets domain modules generated WITHOUT migrations
         → Manual: dotnet ef migrations add AddProductsTable
         
Desired: User gets domain modules generated WITH migrations
         → Automatic: migrations already in ZIP
         → User just runs: dotnet ef database update
```

### The Solution
```
1. Add DomainModules property to manifest
2. Enhance ManifestValidator to validate modules
3. Enhance TemplateModelBuilder to build module metadata
4. Add loop in FileGenerator to generate migrations
5. Create Scriban migration template

Result: Integrated into existing pipeline, no breaking changes
```

### Key Design
```
✅ Reuses Scriban templating infrastructure
✅ Reuses FileGenerator rendering logic
✅ Reuses TemplateModelBuilder pattern
✅ All existing migrations preserved
✅ Feature is opt-in (requires domainModules in manifest)
✅ Scales: Multiple modules per print
✅ Automation-ready: Agents can build manifests
```

---

## Implementation Phases (High-Level)

### Phase 1: Manifest & Validation (1–2 hours)
- Create spec records (DomainModuleSpec, FieldSpec, IndexSpec)
- Add `DomainModules` to ForgeManifest
- Implement validation in ManifestValidator

**Deliverable:** Manifest accepts and validates domain modules

### Phase 2: Model Building (2–3 hours)
- Enhance TemplateModelBuilder to process modules
- Add type mapping (C# → PostgreSQL)
- Generate metadata for rendering

**Deliverable:** Module metadata available to templates

### Phase 3: Migration Template (1–2 hours)
- Create Scriban migration template
- Test rendering logic

**Deliverable:** Template can render migrations

### Phase 4: FileGenerator Integration (1–2 hours)
- Add loop for domain modules
- Integrate with existing file collection

**Deliverable:** Migrations auto-generated in prints

### Phase 5: End-to-End Testing (1–2 hours)
- Test complete flow
- Verify `dotnet ef database update` works
- Test edge cases

**Deliverable:** Feature complete and tested

**Total: 6–11 hours (spread over 2–3 days)**

---

## Approval Checklist

Before starting implementation, please confirm:

- [ ] **Architecture:** Integration into existing BFF generator (not standalone tool) is approved
- [ ] **Scope:** Phase I is migration generation only (entity/config generation deferred to Phase II)
- [ ] **Manifest:** Domain modules specified in manifest (not separate file)
- [ ] **Phasing:** 5-phase implementation approach is acceptable
- [ ] **Multi-tenancy:** Composite key (TenantId, Id) + FK to tenants is the pattern to follow
- [ ] **Timestamps:** Auto-generated timestamps (starting from base, incrementing per module) is acceptable
- [ ] **Testing:** End-to-end testing includes real `dotnet ef database update` execution

---

## File Structure (After Implementation)

```
pervaxis-forge-api/src/Pervaxis.Forge.Engine/
├── Manifest/
│   ├── ForgeManifest.cs ................. [MODIFIED]
│   ├── DomainModuleSpec.cs ............. [NEW]
│   ├── FieldSpec.cs .................... [NEW]
│   └── IndexSpec.cs .................... [NEW]
│
├── Generation/
│   ├── PrintGenerator.cs ............... [UNCHANGED]
│   ├── TemplateModelBuilder.cs ......... [MODIFIED]
│   ├── FileGenerator.cs ................ [MODIFIED]
│   ├── GeneratedDomainModule.cs ........ [NEW]
│   ├── GeneratedField.cs .............. [NEW]
│   └── GeneratedIndex.cs .............. [NEW]
│
├── Validation/
│   └── ManifestValidator.cs ............ [MODIFIED]
│
└── Templates/rest-api/src/__PROJECT__/Data/Migrations/
    └── {{ model.names.dot_net_class_name }}_Domain_{{ module.migration_timestamp }}_{{ module.migration_class_name }}.cstemplate.sbn
        [NEW] Migration template
```

---

## Example: What User Provides → What They Get

### Input (Manifest)

```json
{
  "product": "FiatPunto",
  "serviceName": "products-service",
  "multiTenancy": true,
  "domainModules": [
    {
      "name": "Product",
      "pluralName": "Products",
      "fields": [
        { "name": "Sku", "csharpType": "string", "maxLength": 50, "required": true },
        { "name": "Price", "csharpType": "decimal", "precision": 18, "scale": 2 }
      ],
      "indexes": [
        { "columns": ["Sku"], "isUnique": true }
      ]
    }
  ]
}
```

### Output (In ZIP)

```
src/YourProject/
├── Program.cs
├── appsettings.json
├── Data/
│   ├── YourProjectDbContext.cs
│   └── Migrations/
│       ├── 20260101000000_AddTenants.cs (platform)
│       ├── 20260101000000_AddTenants.Designer.cs
│       ├── 20261226143000_AddProductsTable.cs (← NEW)
│       └── [other platform migrations...]
└── [other files...]
```

### User Then Runs

```bash
dotnet ef database update
# → Creates products table with:
#   - TenantId (FK to tenants)
#   - Id (part of PK)
#   - Sku (unique index)
#   - Price
#   - CreatedAt, UpdatedAt
```

---

## Why This Approach?

### ✅ Integrated (not separate)
- One `PrintGenerator.GenerateAsync()` call does everything
- User provides one manifest, gets complete print
- No multi-step workflows

### ✅ Minimal Changes
- Only 5 file changes (3 new, 4 modified)
- No existing code removed
- Uses existing infrastructure

### ✅ Maintainable
- Clear responsibility boundaries
- ManifestValidator validates → TemplateModelBuilder builds → FileGenerator renders
- Each step is independent

### ✅ Extensible
- Phase II can add entity model generation
- Phase III can add EF configuration
- Phase IV can add API controllers
- All without changing migration generation

### ✅ Safe
- All existing migrations preserved
- Feature is opt-in (only if domainModules in manifest)
- Validation happens upfront

---

## Next Steps

1. **Review** all three documents:
   - INTEGRATED_PLAN_SUMMARY.md (5 min)
   - BFF_MIGRATION_GENERATION_INTEGRATED_PLAN.md (20 min)
   - INTEGRATION_ARCHITECTURE_DIAGRAM.md (10 min)

2. **Approve** the architectural approach and phasing

3. **Greenlight Phase 1** to begin implementation

4. **Track progress** through Phases 2–5

---

## Questions?

Refer to the appropriate document:

| Question | Document |
|----------|----------|
| "What's the high-level approach?" | INTEGRATED_PLAN_SUMMARY.md |
| "Show me the full technical spec" | BFF_MIGRATION_GENERATION_INTEGRATED_PLAN.md |
| "Show me visually how it plugs in" | INTEGRATION_ARCHITECTURE_DIAGRAM.md |
| "Where does X get modified?" | INTEGRATION_ARCHITECTURE_DIAGRAM.md (Integration Points table) |
| "What's the data flow?" | INTEGRATION_ARCHITECTURE_DIAGRAM.md (Step 6) |
| "How long will this take?" | BFF_MIGRATION_GENERATION_INTEGRATED_PLAN.md (Phase breakdown) |

---

**Status: ✅ Ready for Approval**

All documents are self-contained and cross-referenced.  
Proceed when you've reviewed and approved the approach.

