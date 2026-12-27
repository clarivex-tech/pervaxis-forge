# BFF Migration Generation — Integrated Implementation Plan

**Date:** December 26, 2026  
**Requirement:** Integrate migration generation into existing BFF CRUD/module generator  
**Status:** Architectural plan (awaiting approval before implementation)

---

## 1. Current BFF Generator Architecture

### 1.1 Existing Generation Pipeline

```
PrintGenerator.GenerateAsync(manifest, cloudProvider)
    ↓
1. Validate manifest (ManifestValidator)
    ↓
2. Resolve Genesis version
    ↓
3. Resolve template root (REST API → "Templates/rest-api")
    ↓
4. Build template model (TemplateModelBuilder.Build)
    ↓
5. Generate files (FileGenerator.GenerateAsync)
    ├─ Load all .sbn templates from templateRoot
    ├─ Render each with model context
    ├─ Skip empty/conditional renders
    ├─ Substitute __PROJECT__, __APP__, __TEST_PROJECT__ tokens
    └─ Return GeneratedFile[] collection
    ↓
6. Package to ZIP (ZipPackager.Package)
```

### 1.2 Key Components

| Component | Purpose | Location |
|---|---|---|
| **PrintGenerator** | Orchestrates entire generation | `Generation/PrintGenerator.cs` |
| **TemplateModelBuilder** | Builds model context | `Generation/TemplateModelBuilder.cs` |
| **FileGenerator** | Renders templates | `Generation/FileGenerator.cs` |
| **ManifestValidator** | Validates manifest | `Validation/ManifestValidator.cs` |
| **TemplateLoader** | Loads .sbn files | `Templating/TemplateLoader.cs` |
| **ITemplateEngine** | Renders Scriban templates | `Templating/ITemplateEngine.cs` |

### 1.3 Template Model Structure

```csharp
public class TemplateModel
{
    public ForgeManifest Manifest { get; set; }
    public string DefaultTenantId { get; set; }
    public DerivedNames DerivedNames { get; set; }
    public string CloudProvider { get; set; }
    public List<SelectedModule> SelectedModules { get; set; }
    public List<SelectedCanvasModule> SelectedCanvasModules { get; set; }
    public string CurrentYear { get; set; }
    public string GenesisVersion { get; set; }
}
```

---

## 2. Requirement: Domain Module Migration Support

### 2.1 Desired Behavior

When a REST API print is generated **with domain modules**:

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
        { "name": "Price", "type": "decimal", "precision": 18, "scale": 2 }
      ]
    }
  ]
}
```

The generator should automatically create:
1. ✅ Entity model: `src/Products/Product.cs`
2. ✅ EF configuration: `src/Products/ProductConfiguration.cs`
3. ✅ DbContext registration (in existing DbContext)
4. 🆕 **Migration file:** `src/Data/Migrations/20261226143000_AddProductsTable.cs`

**Currently:** Steps 1–3 would be done. **Missing:** Step 4 (migration auto-generation)

---

## 3. Proposed Integration Points

### 3.1 Add Domain Modules to Manifest

**File:** `Manifest/ForgeManifest.cs`

**Add property:**
```csharp
public sealed record ForgeManifest
{
    // ... existing properties ...
    
    /// <summary>
    /// Domain modules to generate in this REST API print.
    /// Only applicable when ServiceType == RestApi and MultiTenancy == true.
    /// Each module generates an entity, EF configuration, and migration.
    /// </summary>
    public IReadOnlyList<DomainModuleSpec> DomainModules { get; init; } = [];
}
```

**New class:** `Manifest/DomainModuleSpec.cs`

```csharp
public sealed record DomainModuleSpec
{
    /// <summary>Singular entity name: "Product", "Customer", "Order"</summary>
    public required string Name { get; init; }

    /// <summary>Plural form: "Products", "Customers", "Orders"</summary>
    public required string PluralName { get; init; }

    /// <summary>All columns/properties for the entity</summary>
    public required IReadOnlyList<FieldSpec> Fields { get; init; }

    /// <summary>Optional indexes (unique + regular)</summary>
    public IReadOnlyList<IndexSpec> Indexes { get; init; } = [];

    /// <summary>Optional description for generated comments</summary>
    public string? Description { get; init; }
}

public sealed record FieldSpec
{
    /// <summary>Property/column name: "Sku", "Status", "Price"</summary>
    public required string Name { get; init; }

    /// <summary>C# type: "string", "decimal", "bool", "DateTime", "Guid"</summary>
    public required string CSharpType { get; init; }

    /// <summary>Whether null is allowed</summary>
    public bool Required { get; init; } = true;

    /// <summary>For string fields: max length constraint</summary>
    public int? MaxLength { get; init; }

    /// <summary>For decimal: precision (total digits)</summary>
    public int? Precision { get; init; }

    /// <summary>For decimal: scale (decimal places)</summary>
    public int? Scale { get; init; }

    /// <summary>Default value: null, "Active", 0, etc.</summary>
    public string? Default { get; init; }

    /// <summary>Include in unique/regular index?</summary>
    public string? IndexType { get; init; } // "unique" | "regular" | null
}

public sealed record IndexSpec
{
    /// <summary>Column names to include</summary>
    public required IReadOnlyList<string> Columns { get; init; }

    /// <summary>Is this a unique index?</summary>
    public bool IsUnique { get; init; }
}
```

### 3.2 Extend TemplateModelBuilder

**File:** `Generation/TemplateModelBuilder.cs`

**Add to TemplateModel:**
```csharp
public class TemplateModel
{
    // ... existing properties ...
    
    public List<GeneratedDomainModule> DomainModules { get; set; } = [];
}

public class GeneratedDomainModule
{
    public string Name { get; set; }
    public string PluralName { get; set; }
    public string TableName { get; set; }  // snake_case
    public string Namespace { get; set; }  // e.g., FiatPunto.Products
    public List<GeneratedField> Fields { get; set; } = [];
    public List<GeneratedIndex> Indexes { get; set; } = [];
    public string MigrationTimestamp { get; set; }  // e.g., 20261226143000
    public string MigrationClassName { get; set; }  // e.g., AddProductsTable
    public bool IsMultiTenant { get; set; }
}

public class GeneratedField
{
    public string Name { get; set; }
    public string CSharpType { get; set; }
    public string PostgresType { get; set; }  // e.g., character varying(50)
    public bool Nullable { get; set; }
    public int? MaxLength { get; set; }
    public int? Precision { get; set; }
    public int? Scale { get; set; }
    public string? Default { get; set; }
}

public class GeneratedIndex
{
    public List<string> Columns { get; set; }
    public bool IsUnique { get; set; }
}
```

**Update TemplateModelBuilder.Build():**
```csharp
public static TemplateModel Build(ForgeManifest manifest, string cloudProvider, string genesisVersion = "3.2.0")
{
    // ... existing code ...
    
    var domainModules = new List<GeneratedDomainModule>();
    if (manifest.ServiceType == ServiceType.RestApi && manifest.DomainModules.Count > 0)
    {
        domainModules = GenerateDomainModuleMetadata(
            manifest.DomainModules,
            manifest.Product,
            manifest.ServiceName,
            manifest.MultiTenancy
        );
    }

    return new TemplateModel
    {
        // ... existing properties ...
        DomainModules = domainModules,
    };
}

private static List<GeneratedDomainModule> GenerateDomainModuleMetadata(
    IReadOnlyList<DomainModuleSpec> specs,
    string product,
    string serviceName,
    bool isMultiTenant)
{
    var modules = new List<GeneratedDomainModule>();
    var migrationTimestamp = GenerateMigrationBaseTimestamp();
    
    foreach (var spec in specs)
    {
        var generatedFields = spec.Fields
            .Select(f => new GeneratedField
            {
                Name = f.Name,
                CSharpType = f.CSharpType,
                PostgresType = MapCSharpTypeToPostgresType(f.CSharpType, f.MaxLength, f.Precision, f.Scale),
                Nullable = !f.Required,
                MaxLength = f.MaxLength,
                Precision = f.Precision,
                Scale = f.Scale,
                Default = f.Default,
            })
            .ToList();

        var generatedIndexes = spec.Indexes
            .Select(idx => new GeneratedIndex
            {
                Columns = idx.Columns.ToList(),
                IsUnique = idx.IsUnique,
            })
            .ToList();

        var module = new GeneratedDomainModule
        {
            Name = spec.Name,
            PluralName = spec.PluralName,
            TableName = ConvertToSnakeCase(spec.PluralName),
            Namespace = $"{NamingConvention.DeriveDotNetNames(product, serviceName).DotNetNamespace}.{spec.PluralName}",
            Fields = generatedFields,
            Indexes = generatedIndexes,
            MigrationTimestamp = migrationTimestamp,
            MigrationClassName = $"Add{spec.PluralName}Table",
            IsMultiTenant = isMultiTenant,
        };

        modules.Add(module);
        // Increment timestamp for each subsequent module (avoid collisions)
        migrationTimestamp = IncrementMigrationTimestamp(migrationTimestamp);
    }

    return modules;
}

private static string MapCSharpTypeToPostgresType(string csharpType, int? maxLength, int? precision, int? scale)
{
    return csharpType switch
    {
        "string" => maxLength.HasValue ? $"character varying({maxLength})" : "text",
        "int" => "integer",
        "long" => "bigint",
        "decimal" => precision.HasValue && scale.HasValue 
            ? $"numeric({precision},{scale})" 
            : "numeric",
        "bool" => "boolean",
        "DateTime" => "timestamp without time zone",
        "DateTimeOffset" => "timestamp with time zone",
        "Guid" => "uuid",
        "byte[]" => "bytea",
        _ => "text",
    };
}
```

### 3.3 Add Migration Templates

**New template files:**

1. **`Templates/rest-api/src/__PROJECT__/Data/Migrations/{{ model.names.dot_net_class_name }}_Domain_{{ module.migration_timestamp }}_{{ module.migration_class_name }}.cstemplate.sbn`**

   This is a **parameterized template** that renders once per domain module:

   ```scriban
   {{ if model.manifest.service_type == "RestApi" && model.manifest.multi_tenancy }}
   using System;
   using Microsoft.EntityFrameworkCore.Migrations;

   #nullable disable

   namespace {{ model.names.namespace }}.Data.Migrations
   {
       /// <inheritdoc />
       public partial class {{ module.migration_class_name }} : Migration
       {
           /// <inheritdoc />
           protected override void Up(MigrationBuilder migrationBuilder)
           {
               migrationBuilder.CreateTable(
                   name: "{{ module.table_name }}",
                   columns: table => new
                   {
                       {{ if module.is_multi_tenant }}
                       TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                       {{ end }}
                       Id = table.Column<Guid>(type: "uuid", nullable: false),
                       {{ for field in module.fields }}
                       {{ if field.name != "Id" && field.name != "TenantId" }}
                       {{ field.name }} = table.Column<{{ field.csharp_type }}>(
                           type: "{{ field.postgres_type }}"{{ if field.max_length }}, maxLength: {{ field.max_length }}{{ end }}{{ if field.precision }}, precision: {{ field.precision }}{{ end }}{{ if field.scale }}, scale: {{ field.scale }}{{ end }},
                           nullable: {{ field.nullable | downcase }}{{ if field.default }}, defaultValue: {{ field.default }}{{ end }}
                       ),
                       {{ end }}
                       {{ end }}
                       CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                       UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                   },
                   constraints: table =>
                   {
                       {{ if module.is_multi_tenant }}
                       table.PrimaryKey("PK_{{ module.table_name }}", x => new { x.TenantId, x.Id });
                       table.ForeignKey(
                           name: "FK_{{ module.table_name }}_tenants_TenantId",
                           column: x => x.TenantId,
                           principalTable: "tenants",
                           principalColumn: "Id",
                           onDelete: ReferentialAction.Cascade);
                       {{ else }}
                       table.PrimaryKey("PK_{{ module.table_name }}", x => x.Id);
                       {{ end }}
                   });

               {{ for index in module.indexes }}
               migrationBuilder.CreateIndex(
                   name: "IX_{{ module.table_name }}_{{ index.columns | join "_" }}",
                   table: "{{ module.table_name }}",
                   columns: new[] { {{ index.columns | map: 'x => nameof(x)' | join ", " }} }{{ if index.is_unique }},
                   unique: true{{ end }});
               {{ end }}
           }

           /// <inheritdoc />
           protected override void Down(MigrationBuilder migrationBuilder)
           {
               migrationBuilder.DropTable(name: "{{ module.table_name }}");
           }
       }
   }
   {{ end }}
   ```

**Key design decision:** This template is called **once per domain module** via a loop in FileGenerator.

### 3.4 Extend FileGenerator

**File:** `Generation/FileGenerator.cs`

**Current behavior:** Loads all `.sbn` files, renders each once.

**New behavior:** Add loop for domain module migrations:

```csharp
public async Task<IReadOnlyCollection<GeneratedFile>> GenerateAsync(
    string templateRoot,
    TemplateModel model,
    CancellationToken cancellationToken = default)
{
    var resourceNames = templateLoader.GetTemplateSuffixes(templateRoot);
    var files = new List<GeneratedFile>(resourceNames.Count);

    // ... existing template rendering ...

    // NEW: Generate domain module migrations
    if (model.ServiceType == ServiceType.RestApi && model.DomainModules.Count > 0)
    {
        files.AddRange(await GenerateDomainModuleMigrationsAsync(
            templateRoot,
            model,
            cancellationToken));
    }

    return files;
}

private async Task<IReadOnlyCollection<GeneratedFile>> GenerateDomainModuleMigrationsAsync(
    string templateRoot,
    TemplateModel model,
    CancellationToken cancellationToken)
{
    var files = new List<GeneratedFile>();
    var templatePath = Path.Combine(
        templateRoot,
        "src/__PROJECT__/Data/Migrations",
        "{{ model.names.dot_net_class_name }}_Domain_{{ module.migration_timestamp }}_{{ module.migration_class_name }}.cstemplate.sbn");

    if (!File.Exists(templatePath))
    {
        // Template doesn't exist in this template root (not applicable)
        return files;
    }

    var template = await templateLoader.LoadAsync(templatePath, cancellationToken);

    foreach (var module in model.DomainModules)
    {
        // Create a module-scoped model for rendering
        var moduleContext = new { model, module };
        var rendered = templateEngine.Render(template, moduleContext);

        if (string.IsNullOrWhiteSpace(rendered))
            continue;

        // Build output path with tokens substituted
        var projectName = model.DerivedNames.ProjectFile[..^7]; // strip .csproj
        var outputPath = $"src/{projectName}/Data/Migrations/{module.MigrationTimestamp}_{module.MigrationClassName}.cs";

        files.Add(new GeneratedFile(outputPath, rendered));
    }

    return files;
}
```

### 3.5 Extend ManifestValidator

**File:** `Validation/ManifestValidator.cs`

**Add validation rules:**

```csharp
// In ManifestValidator.Validate():

// Domain modules only valid for REST API with multi-tenancy
if (manifest.DomainModules.Count > 0)
{
    if (manifest.ServiceType != ServiceType.RestApi)
        errors.Add("DomainModules are only supported for REST API prints.");
    
    if (!manifest.MultiTenancy)
        errors.Add("DomainModules require MultiTenancy=true.");
    
    if (manifest.Database?.Engine is not ("postgresql" or null))
        errors.Add("DomainModules require PostgreSQL database.");

    // Validate each module
    foreach (var module in manifest.DomainModules)
    {
        if (string.IsNullOrWhiteSpace(module.Name))
            errors.Add("DomainModule name is required.");

        if (string.IsNullOrWhiteSpace(module.PluralName))
            errors.Add($"DomainModule '{module.Name}' pluralName is required.");

        if (module.Fields.Count == 0)
            errors.Add($"DomainModule '{module.Name}' must have at least one field.");

        // Validate fields
        foreach (var field in module.Fields)
        {
            if (string.IsNullOrWhiteSpace(field.Name))
                errors.Add($"DomainModule '{module.Name}' has a field with no name.");

            if (string.IsNullOrWhiteSpace(field.CSharpType))
                errors.Add($"DomainModule '{module.Name}' field '{field.Name}' has no CSharpType.");

            // Validate type mappings
            if (!ValidateCSharpType(field.CSharpType))
                errors.Add($"DomainModule '{module.Name}' field '{field.Name}' has unsupported type '{field.CSharpType}'.");
        }
    }
}
```

---

## 4. Data Flow Diagram

```
Manifest (with domainModules[])
    ↓
PrintGenerator.GenerateAsync()
    ↓
ManifestValidator.Validate() ← NEW: Validate domain modules
    ↓
TemplateModelBuilder.Build()
    ├─ Parse manifest.DomainModules
    ├─ For each domain module:
    │  ├─ Map C# types → PostgreSQL types
    │  ├─ Generate table name (snake_case)
    │  ├─ Generate migration timestamp (unique)
    │  ├─ Generate migration class name
    │  └─ Build GeneratedDomainModule metadata
    └─ Add to model.DomainModules[]
    ↓
FileGenerator.GenerateAsync()
    ├─ Render all standard .sbn templates
    └─ NEW: For each domain module in model:
       ├─ Load migration template
       ├─ Render with module context
       ├─ Generate output path
       └─ Add GeneratedFile
    ↓
GeneratedFile[] with:
    - Standard files (DbContext, Program.cs, etc.)
    - Entity models (Product.cs, etc.)
    - Configurations (ProductConfiguration.cs, etc.)
    - Migrations (20261226143000_AddProductsTable.cs, etc.)
    ↓
ZipPackager.Package()
    ↓
Compressed print (byte[])
```

---

## 5. File Changes Summary

### New Files to Create

1. **`Manifest/DomainModuleSpec.cs`** — Domain module specification records
2. **`Manifest/FieldSpec.cs`** — Field specification record
3. **`Manifest/IndexSpec.cs`** — Index specification record

### Modified Files

1. **`Manifest/ForgeManifest.cs`** — Add `DomainModules` property
2. **`Generation/TemplateModelBuilder.cs`** — Add domain module metadata generation
3. **`Generation/FileGenerator.cs`** — Add domain module migration rendering loop
4. **`Validation/ManifestValidator.cs`** — Add domain module validation rules

### New Template File

1. **`Templates/rest-api/src/__PROJECT__/Data/Migrations/{{ model.names.dot_net_class_name }}_Domain_{{ module.migration_timestamp }}_{{ module.migration_class_name }}.cstemplate.sbn`** — Migration template

---

## 6. How It Works (Step-by-Step)

### Step 1: User Creates Manifest with Domain Modules

```json
{
  "product": "FiatPunto",
  "serviceName": "products-service",
  "serviceType": "RestApi",
  "multiTenancy": true,
  "database": { "engine": "postgresql" },
  "domainModules": [
    {
      "name": "Product",
      "pluralName": "Products",
      "fields": [
        { "name": "Sku", "csharpType": "string", "required": true, "maxLength": 50 },
        { "name": "Name", "csharpType": "string", "required": true, "maxLength": 200 },
        { "name": "Price", "csharpType": "decimal", "precision": 18, "scale": 2 }
      ]
    }
  ]
}
```

### Step 2: PrintGenerator Validates

ManifestValidator checks:
- ✅ ServiceType is RestApi
- ✅ MultiTenancy is true
- ✅ Database engine is postgresql
- ✅ Each module has name, pluralName, fields
- ✅ Each field has name, csharpType
- ✅ CSharp types are supported

### Step 3: TemplateModelBuilder Enriches

For each domain module:
- Converts `Product` → table name `products`
- Maps `decimal` → PostgreSQL `numeric(18,2)`
- Generates migration timestamp: `20261226143000`
- Generates migration class name: `AddProductsTable`
- Builds GeneratedDomainModule with all metadata

### Step 4: FileGenerator Renders All Files

**Standard files:**
- Program.cs (with DbContext registration)
- appsettings.json
- etc.

**Domain module files:**
- For each module, loop over migration template:
  - Load migration template
  - Render with `model` + `module` context
  - Create output file: `Migrations/20261226143000_AddProductsTable.cs`

### Step 5: User Receives Print

ZIP contains:
- All standard BFF files
- Product.cs entity model (if entity generation template added)
- ProductConfiguration.cs (if config generation template added)
- 20261226143000_AddProductsTable.cs migration

### Step 6: User Applies

```bash
cd extracted-print/src/YourProject
dotnet ef database update
```

✅ Table `products` created with all constraints, keys, indexes.

---

## 7. What Stays Unchanged

✅ **Existing platform migrations:** AddTenants, AddOutboxMessages, AddWorkspaceTasks all remain  
✅ **Existing template structure:** All .sbn files in Templates/rest-api stay the same  
✅ **FileGenerator core logic:** Just adds new loop for domain modules  
✅ **ManifestValidator pattern:** Adds new validation, doesn't remove existing  
✅ **Scriban syntax:** No template language changes  

---

## 8. Validation Checklist

- [ ] Domain modules property added to ForgeManifest
- [ ] DomainModuleSpec records created
- [ ] ManifestValidator validates domain modules
- [ ] TemplateModelBuilder generates module metadata
- [ ] FileGenerator loops over modules and renders migrations
- [ ] Migration template renders correct table definition
- [ ] Multi-tenant composite key (TenantId, Id) present
- [ ] Foreign key to tenants table present
- [ ] All fields present with correct types
- [ ] Indexes created
- [ ] Generated migration compiles
- [ ] `dotnet ef database update` applies migration
- [ ] Table appears in PostgreSQL

---

## 9. Example Output

**Input manifest:** See Step 1 above

**Generated migration file:** `Migrations/20261226143000_AddProductsTable.cs`

```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FiatPunto.ProductsService.Data.Migrations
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "products");
        }
    }
}
```

---

## 10. Benefits of This Approach

✅ **Integrated:** Migration generation is part of core BFF print, not separate workflow  
✅ **Reuses infrastructure:** Uses existing Scriban, FileGenerator, model builder  
✅ **Consistent:** All domain modules generated same way, no special cases  
✅ **Extends, not modifies:** Existing migrations/templates untouched  
✅ **Validated:** ManifestValidator ensures domain modules are well-formed  
✅ **Scalable:** Can add more domain modules to same manifest  
✅ **Automation-ready:** Agent can build manifest with domain modules programmatically

---

## 11. Implementation Order (Phased)

### Phase 1: Manifest & Validation (1–2 hours)
1. Create DomainModuleSpec, FieldSpec, IndexSpec records
2. Add DomainModules property to ForgeManifest
3. Add validation rules to ManifestValidator
4. ✅ At this point, manifest accepts domain modules but doesn't generate anything

### Phase 2: Model Building (2–3 hours)
1. Update TemplateModelBuilder to parse domain modules
2. Build GeneratedDomainModule metadata
3. Add type mapping logic (C# → PostgreSQL)
4. ✅ At this point, domain module metadata is available to templates

### Phase 3: Migration Template (1–2 hours)
1. Create migration template (.cstemplate.sbn)
2. Test Scriban rendering logic
3. ✅ At this point, migration template can be rendered manually

### Phase 4: FileGenerator Integration (1–2 hours)
1. Add domain module migration loop to FileGenerator
2. Integrate with existing file collection
3. ✅ At this point, migrations are auto-generated in full prints

### Phase 5: End-to-End Testing (1–2 hours)
1. Test complete flow: manifest → generation → compilation → `dotnet ef database update`
2. Test multi-module scenarios
3. Test edge cases (name conflicts, reserved words, etc.)
4. ✅ Done

**Total:** 6–11 hours (spread across 2–3 days)

---

## 12. Risks & Mitigations

| Risk | Mitigation |
|---|---|
| Migration timestamp collision | Generate base timestamp once, increment for each module |
| Breaking existing prints | Add feature only for RestApi + MultiTenancy + explicit domainModules |
| Template not found | Gracefully handle missing template (feature is optional) |
| Type mapping errors | Hardcode supported types; validate at manifest validation time |
| Empty domain modules list | Don't generate any migration files if list is empty |
| Multi-tenant field conflicts | Always add TenantId first; validate field names don't conflict |

---

## 13. Future Extensions

### Phase II (Post-MVP)

- **Entity model generation:** Auto-generate Product.cs from field spec
- **EF configuration generation:** Auto-generate ProductConfiguration.cs
- **DbContext registration:** Auto-add DbSet<Product> to DbContext
- **API controller generation:** Auto-generate ProductsController with CRUD endpoints
- **Domain module agents:** `print-bff-module-generator` agent that accepts module spec and generates full module

### Phase III

- **Relationships:** Foreign keys, navigations, one-to-many
- **Validations:** Fluent validation rules from field specs
- **Business logic:** Auto-generate service layer, repositories
- **UI module sync:** UI generator reads domain module spec and generates matching Angular services + forms

---

**Status: Architectural Plan Complete ✅**  
**Ready for Review & Approval**
