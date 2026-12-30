# Phase 4: Scriban Template Integration and End-to-End Validation
## EF Core Migration Auto-Generation System

**Status:** Planning  
**Estimated Effort:** 2-3 hours (template integration + validation)  
**Risk Level:** Medium (new template files, integrates with existing pipeline)

---

## Overview

Phase 4 integrates MigrationGenerator outputs into the Scriban template pipeline, enabling end-to-end generation of EF Core migrations for domain modules. The system will:

1. **Create migration templates** that use `MigrationGenerator` outputs
2. **Integrate into FileGenerator pipeline** (existing pattern)
3. **Generate three files per migration:**
   - `{MigrationId}_{MethodName}.cstemplate.sbn` → Up/Down methods
   - `{MigrationId}_{MethodName}.Designer.cstemplate.sbn` → Designer metadata
4. **Update DbContext and DbContextModelSnapshot** with generated domain module DbSets
5. **Validate end-to-end** with real `dotnet ef` commands

---

## Deliverables

### 1. Migration Template Files (Embedded Resources)

Three new Scriban template files will be created in `src/Pervaxis.Forge.Engine/Templates/rest-api/src/__PROJECT__/Data/Migrations/`:

#### A. `{{ model.domain_modules[0].migration_id }}_Add{{ model.domain_modules[0].name }}.cstemplate.sbn`

Template for the main migration file. Uses MigrationGenerator to produce Up/Down methods.

**Key Features:**
- Iterates over `model.domain_modules`
- Calls `MigrationGenerator.GenerateUpMethod()` for CreateTable
- Calls `MigrationGenerator.GenerateDownMethod()` for DropTable
- Includes proper namespaces, attributes, DbContext reference
- Handles tenant isolation (composite key TenantId, Id)

**Example Output:**
```csharp
using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using {{ model.names.namespace }}.Platform.Data;

#nullable disable

namespace {{ model.names.namespace }}.Data.Migrations
{
    [DbContext(typeof({{ model.names.dot_net_class_name }}DbContext))]
    [Migration("20261224120000_0")]
    public partial class AddProduct : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new { ... },
                constraints: table => { ... }
            );
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "products");
        }
    }
}
```

#### B. `{{ model.domain_modules[0].migration_id }}_Add{{ model.domain_modules[0].name }}.Designer.cstemplate.sbn`

Template for the Designer metadata file. Used by EF Core for migrations tracking.

**Key Features:**
- Calls `MigrationGenerator.GenerateBuildTargetModel()` to generate BuildTargetModel()
- Defines entity structure after migration applies
- Includes DbSet registration and configuration

**Example Output:**
```csharp
protected override void BuildTargetModel(ModelBuilder modelBuilder)
{
    #pragma warning disable 219
    var productBuilder = modelBuilder.Entity("Product", b =>
    {
        b.ToTable("products");
        b.HasKey("TenantId", "Id").HasName("pk_products");

        b.Property<string>("Name")
            .HasColumnName("name")
            .HasColumnType("character varying(255)")
            .IsRequired()
            .HasMaxLength(255);
        
        // ... more properties ...
    });
    #pragma warning restore 219
}
```

#### C. DbContext Partial Update

Extend existing DbContext template to register generated domain module DbSets:

```csharp
// In OnModelCreating or configuration method:
foreach(var module in domainModules)
{
    modelBuilder.Entity(module.FullClassName)
        .ToTable(module.TableName)
        .HasKey(new[] { "TenantId", "Id" })
        .HasName(module.PrimaryKeyName);
    
    // Soft-delete query filter (if applicable)
    if (module.SoftDeleteEnabled)
    {
        modelBuilder.Entity(module.FullClassName)
            .HasQueryFilter(e => EF.Property<DateTime?>(e, "DeletedAt") == null);
    }
}
```

---

## 2. Code Changes

### A. MigrationGenerator Enhancements

**New Method: `GenerateNamespace()`**
- Returns the migration namespace string
- Used by templates to ensure correct namespace

**New Method: `GenerateMigrationIdAttribute()`**
- Formats [Migration("20261224120000_0")] attribute
- Uses `ExtractMigrationIdForAttribute()` internally

### B. TemplateModelBuilder Enhancement

**Add Migration Context to TemplateModel:**

```csharp
// In TemplateModelBuilder.BuildAll()
// After building DomainModuleMetadata, build migration context

var migrationContext = new MigrationContext
{
    Modules = domainMetadata,
    DbContextName = model.names.dot_net_class_name,
    Namespace = model.names.namespace,
    SoftDeleteEnabled = manifest.Database?.EnableSoftDelete ?? true
};

// Inject into TemplateModel
// (This is primarily for validation; templates use model.domain_modules directly)
```

### C. FileGenerator Integration

**FileGenerator already supports:**
- Loading templates from embedded resources ✓
- Path tokenization ({{ model.names.* }}) ✓
- Rendering with Scriban ✓
- Skipping empty-rendered files ✓

**No changes needed** - FileGenerator will automatically:
1. Discover `{{ model.domain_modules[*].migration_id }}_Add*.cstemplate.sbn` templates
2. Iterate for each domain module in model.domain_modules
3. Render paths and content
4. Output migration files

---

## 3. Integration Strategy

### Phase 4 Workflow

```
User provides manifest with DomainModuleSpec[]
        ↓
ManifestValidator validates (Phase 1) ✓
        ↓
DomainModuleMetadataBuilder creates GeneratedDomainModule[] (Phase 2) ✓
        ↓
TemplateModelBuilder injects into TemplateModel.DomainModules (Phase 3) ✓
        ↓
[NEW] FileGenerator discovers migration templates
        ↓
[NEW] Scriban template loops over model.domain_modules
        ↓
[NEW] Template calls MigrationGenerator.GenerateUpMethod() / GenerateDownMethod()
        ↓
[NEW] Migration files rendered to output
        ↓
DbContextModelSnapshot updated with domain module configuration
        ↓
End user: `dotnet build` → `dotnet ef migrations list` → `dotnet ef database update`
```

---

## 4. Implementation Steps

### Step 1: Create Migration Template Files

**Location:** `src/Pervaxis.Forge.Engine/Templates/rest-api/src/__PROJECT__/Data/Migrations/`

**Files to Create:**

1. `{{ model.domain_modules[0].migration_id }}_Add{{ model.domain_modules[0].name }}.cstemplate.sbn`
   - Main migration file template
   - Loops over domain_modules
   - Calls MigrationGenerator

2. `{{ model.domain_modules[0].migration_id }}_Add{{ model.domain_modules[0].name }}.Designer.cstemplate.sbn`
   - Designer metadata file template
   - Provides ModelSnapshot context

**Pseudo-code for Migration Template:**

```scriban
{{- for module in model.domain_modules }}
using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using {{ model.names.namespace }}.Platform.Data;

#nullable disable

namespace {{ model.names.namespace }}.Data.Migrations
{
    [DbContext(typeof({{ model.names.dot_net_class_name }}DbContext))]
    [Migration("{{ migration_id_attribute }}")]
    public partial class Add{{ module.name }} : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            {{ up_method_body }}
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            {{ down_method_body }}
        }
    }
}
{{- end }}
```

### Step 2: Enhance Scriban Template Engine (if needed)

**Check:** Can Scriban templates call C# static methods?

**Investigation Required:**
- ScribanTemplateEngine.Render() signature
- Whether ScribanTemplate can access C# functions
- If not, generate code as strings in MigrationGenerator and inject into template context

**Plan B** (if Scriban cannot call methods):
- Pre-generate Up/Down/Designer strings in TemplateModelBuilder
- Inject into TemplateModel as strings
- Template directly inserts: `{{ module.up_method_code }}`

### Step 3: Update TemplateModelBuilder

**Task:** Inject MigrationGenerator outputs into TemplateModel

```csharp
// In BuildAll() after building domain module metadata:

// Generate migration code for each module
foreach (var module in generatedModules)
{
    module = module with
    {
        UpMethodCode = MigrationGenerator.GenerateUpMethod(module),
        DownMethodCode = MigrationGenerator.GenerateDownMethod(module),
        BuildTargetModelCode = MigrationGenerator.GenerateBuildTargetModel(module)
    };
}

// Inject into TemplateModel.DomainModules
templateModel = templateModel with { DomainModules = generatedModules };
```

**Note:** This requires extending GeneratedDomainModule record with new properties:
- `string UpMethodCode`
- `string DownMethodCode`
- `string BuildTargetModelCode`

### Step 4: Create Test Manifest

**File:** `docs/PHASE4_TEST_MANIFEST.json`

Domain module specification for testing:

```json
{
  "serviceName": "OrderService",
  "database": { "engine": "postgresql", "enableSoftDelete": true },
  "domainModules": [
    {
      "name": "Order",
      "pluralName": "Orders",
      "fields": [
        { "name": "OrderNumber", "type": "string", "required": true, "maxLength": 50 },
        { "name": "CustomerName", "type": "string", "required": true, "maxLength": 100 },
        { "name": "TotalAmount", "type": "decimal", "required": true },
        { "name": "Status", "type": "string", "required": true, "maxLength": 20 }
      ],
      "indexes": [
        { "columns": ["OrderNumber"], "unique": true }
      ]
    },
    {
      "name": "Payment",
      "pluralName": "Payments",
      "fields": [
        { "name": "ReferenceNumber", "type": "string", "required": true, "maxLength": 50 },
        { "name": "Amount", "type": "decimal", "required": true },
        { "name": "Method", "type": "string", "required": true, "maxLength": 20 }
      ]
    }
  ]
}
```

### Step 5: End-to-End Validation

**Test Scenario:**

1. Generate BFF project with test manifest
2. Run `dotnet build` → verify success
3. Run `dotnet ef migrations list` → verify migrations discovered
4. Run `dotnet ef database update --connection "Host=localhost;Database=test_db;..."` → apply migrations
5. Query database → verify tables exist with correct schema
6. Regenerate project → verify deterministic output (same migrations)

**Validation Checks:**

- [ ] Generated migration files exist in `Data/Migrations/`
- [ ] File names match pattern: `{MigrationId}_{MethodName}.cs`
- [ ] Designer files exist: `{MigrationId}_{MethodName}.Designer.cs`
- [ ] DbContext compiles
- [ ] Migrations are ordered correctly by timestamp
- [ ] `dotnet ef` recognizes all migrations
- [ ] Tables created with correct columns, types, constraints
- [ ] Composite key (TenantId, Id) enforced
- [ ] Indexes created
- [ ] No duplicate migrations on regeneration

---

## 5. Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|-----------|
| Scriban cannot call C# methods | High | Plan B: Pre-generate strings in TemplateModelBuilder |
| Path token not resolved correctly | Medium | Test with existing migration templates |
| File count explosion (one per module) | Low | Current arch supports arbitrary file count |
| Migration ID collisions | High | Deterministic IDs already verified in Phase 2 |
| Template compilation errors | Medium | Unit tests for each method before integration |

---

## 6. Testing Strategy

### Unit Tests (Before Integration)

**File:** `tests/Pervaxis.Forge.Engine.Tests/Generation/Phase4TemplateIntegrationTests.cs`

```csharp
[TestClass]
public class Phase4TemplateIntegrationTests
{
    [TestMethod]
    public void MigrationTemplate_RendersSingleModule_GeneratesValidCSharp()
    {
        // Arrange: Create template model with one domain module
        // Act: Render template
        // Assert: Output contains CreateTable, columns, indexes, PK
    }

    [TestMethod]
    public void MigrationTemplate_MultipleModules_GeneratesSeperateFiles()
    {
        // Arrange: Create template model with two modules
        // Act: Render all templates
        // Assert: Two migration files generated
    }

    [TestMethod]
    public void DesignerTemplate_GeneratesBuildTargetModel()
    {
        // Arrange: Create template model
        // Act: Render Designer template
        // Assert: BuildTargetModel contains entity config
    }

    [TestMethod]
    public void DbContextTemplate_Includes DomainModuleDbSets()
    {
        // Arrange: Create template model with domain modules
        // Act: Render DbContext template
        // Assert: DbSets registered for each module
    }
}
```

### Integration Tests (After Integration)

**File:** `tests/Pervaxis.Forge.Engine.Tests/Generation/Phase4EndToEndTests.cs`

```csharp
[TestClass]
public class Phase4EndToEndTests
{
    [TestMethod]
    public async Task PrintGenerator_WithDomainModules_GeneratesMigrations()
    {
        // Arrange: Load test manifest
        // Act: Run PrintGenerator
        // Assert: Migration files in output directory
    }

    [TestMethod]
    public async Task DotNetEf_DiscoversMigrations()
    {
        // Arrange: Generate project, build it
        // Act: Run `dotnet ef migrations list`
        // Assert: Output contains generated migration names
    }

    [TestMethod]
    public async Task DatabaseUpdate_AppliesMigrations()
    {
        // Arrange: Generated project, test DB connection
        // Act: Run `dotnet ef database update`
        // Assert: Tables exist with correct schema
    }
}
```

---

## 7. Success Criteria

✅ Phase 4 is complete when:

1. **Scriban templates created** in correct location
2. **MigrationGenerator integrated** into template pipeline
3. **Test manifest generates migrations** without errors
4. **Generated migrations** pass `dotnet ef` validation
5. **End-to-end test** successfully applies migrations to test database
6. **Deterministic generation** verified (same manifest → same migrations)
7. **All tests passing** (unit + integration)
8. **No breaking changes** to existing phases (Phases 1-3 still pass)

---

## 8. Timeline

| Task | Effort | Owner | Timeline |
|------|--------|-------|----------|
| Create migration template files | 45 min | Kiro | Today |
| Enhance TemplateModelBuilder | 30 min | Kiro | Today |
| Write template unit tests | 30 min | Kiro | Today |
| Run tests and fix errors | 30 min | Kiro | Today |
| Create end-to-end test scenario | 20 min | Kiro | Today |
| Validate with dotnet ef | 20 min | User | Manual |
| Documentation + handover | 15 min | Kiro | Today |
| **Total** | **~3 hours** | — | — |

---

## 9. Deliverables Checklist

### Code
- [ ] `{{ model.domain_modules[0].migration_id }}_Add{{ model.domain_modules[0].name }}.cstemplate.sbn`
- [ ] `{{ model.domain_modules[0].migration_id }}_Add{{ model.domain_modules[0].name }}.Designer.cstemplate.sbn`
- [ ] Updated `GeneratedDomainModule` record (new properties for code strings)
- [ ] Updated `TemplateModelBuilder.BuildAll()` method
- [ ] `Phase4TemplateIntegrationTests.cs` with unit tests
- [ ] `Phase4EndToEndTests.cs` with integration tests
- [ ] `PHASE4_TEST_MANIFEST.json` for validation

### Documentation
- [ ] This file (Phase 4 Implementation Plan)
- [ ] `PHASE4_COMPLETION_SUMMARY.md` (after completion)
- [ ] `PHASE4_VALIDATION_REPORT.md` (after end-to-end testing)

### Verification
- [ ] `dotnet build` → ✅ 0 errors
- [ ] `dotnet test` Phase 4 → ✅ All passing
- [ ] Generated migrations parse without syntax errors
- [ ] `dotnet ef migrations list` recognizes all migrations
- [ ] `dotnet ef database update` succeeds on test database

---

## Next Steps

**Immediate (this session):**
1. Implement migration template files
2. Update GeneratedDomainModule record
3. Enhance TemplateModelBuilder
4. Write and run tests
5. Document completion

**After User Review:**
1. Manual end-to-end testing with real PostgreSQL instance
2. Create final validation report
3. Mark Phase 4 complete
4. Begin Phase 5 (if planned): Advanced scenarios (soft-delete filters, cross-module FKs, etc.)

---

**Last Updated:** 2026-12-26  
**Author:** Kiro  
**Status:** READY FOR IMPLEMENTATION  
