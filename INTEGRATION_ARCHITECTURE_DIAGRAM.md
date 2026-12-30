# BFF Migration Generation — Integration Architecture Diagram

**Visual guide showing exactly where migration generation plugs into existing BFF generator**

---

## 1. Current PrintGenerator Pipeline

```
┌─────────────────────────────────────────────────────────────┐
│  User provides manifest (JSON)                              │
└───────────────────┬─────────────────────────────────────────┘
                    │
                    ▼
┌─────────────────────────────────────────────────────────────┐
│  PrintGenerator.GenerateAsync(manifest, cloudProvider)      │
├─────────────────────────────────────────────────────────────┤
│  1. Validate manifest                                       │
│     ManifestValidator.Validate(manifest)                    │
│                                                             │
│  2. Resolve Genesis version                                 │
│     ResolveGenesisVersionAsync()                            │
│                                                             │
│  3. Resolve template root                                   │
│     ResolveTemplateRoot(serviceType)                        │
│     → "Templates/rest-api"                                  │
│                                                             │
│  4. Build template model                                    │
│     TemplateModelBuilder.Build(manifest, ...)              │
│     → TemplateModel { Manifest, DerivedNames, ... }        │
│                                                             │
│  5. Generate files                                          │
│     FileGenerator.GenerateAsync(templateRoot, model)        │
│     → GeneratedFile[] { Program.cs, appsettings.json, ... } │
│                                                             │
│  6. Package ZIP                                             │
│     ZipPackager.Package(files)                              │
└───────────────────┬─────────────────────────────────────────┘
                    │
                    ▼
         ┌──────────────────────┐
         │  byte[] (ZIP file)   │
         └──────────────────────┘
```

---

## 2. NEW: PrintGenerator Pipeline WITH Migration Generation

```
┌─────────────────────────────────────────────────────────────┐
│  User provides manifest (JSON)                              │
│  {                                                          │
│    "product": "FiatPunto",                                  │
│    "serviceName": "products-service",                       │
│    "multiTenancy": true,                                    │
│    "domainModules": [          ← NEW                        │
│      {                                                      │
│        "name": "Product",                                   │
│        "fields": [...]                                      │
│      }                                                      │
│    ]                                                        │
│  }                                                          │
└───────────────────┬─────────────────────────────────────────┘
                    │
                    ▼
┌─────────────────────────────────────────────────────────────┐
│  PrintGenerator.GenerateAsync(manifest, cloudProvider)      │
├─────────────────────────────────────────────────────────────┤
│  1. Validate manifest                                       │
│     ManifestValidator.Validate(manifest)                    │
│       NEW: Validate domain modules                          │
│       ✓ ServiceType == RestApi                              │
│       ✓ MultiTenancy == true                                │
│       ✓ Each module has name, pluralName, fields            │
│       ✓ Each field has name, csharpType                     │
│                                                             │
│  2. Resolve Genesis version                                 │
│     ResolveGenesisVersionAsync()                            │
│                                                             │
│  3. Resolve template root                                   │
│     ResolveTemplateRoot(serviceType)                        │
│     → "Templates/rest-api"                                  │
│                                                             │
│  4. Build template model                                    │
│     TemplateModelBuilder.Build(manifest, ...)              │
│       NEW: Process domain modules                           │
│       ├─ For each module in manifest.DomainModules:         │
│       │  ├─ Map C# types → PostgreSQL types                 │
│       │  ├─ Convert name → snake_case table name            │
│       │  ├─ Generate migration timestamp (unique)           │
│       │  ├─ Generate migration class name                   │
│       │  └─ Create GeneratedDomainModule metadata           │
│       └─ Add to model.DomainModules[]                       │
│                                                             │
│       Returns:                                              │
│       TemplateModel {                                       │
│         Manifest: ...,                                      │
│         DomainModules: [                      ← NEW         │
│           {                                                 │
│             Name: "Product",                                │
│             TableName: "products",                          │
│             MigrationTimestamp: "20261226143000",           │
│             MigrationClassName: "AddProductsTable",         │
│             Fields: [...],                                  │
│             Indexes: [...]                                  │
│           }                                                 │
│         ]                                                   │
│       }                                                     │
│                                                             │
│  5. Generate files                                          │
│     FileGenerator.GenerateAsync(templateRoot, model)        │
│       Existing: Render all .sbn templates                   │
│         → Program.cs, DbContext.cs, appsettings.json, etc. │
│                                                             │
│       NEW: Generate domain module migrations                │
│       ├─ If model.DomainModules.Count > 0:                 │
│       │  └─ Call GenerateDomainModuleMigrationsAsync()      │
│       │     ├─ For each module in model.DomainModules:      │
│       │     │  ├─ Load migration template                   │
│       │     │  ├─ Render with { model, module }            │
│       │     │  ├─ Build output path:                        │
│       │     │  │  "src/YourProject/Data/Migrations/        │
│       │     │  │   20261226143000_AddProductsTable.cs"      │
│       │     │  └─ Create GeneratedFile                      │
│       │     └─ Return migration GeneratedFile[]             │
│       │                                                     │
│       └─ Merge all files:                                   │
│          GeneratedFile[] {                                  │
│            Program.cs,                                      │
│            DbContext.cs,                                    │
│            appsettings.json,                                │
│            [NEW] 20261226143000_AddProductsTable.cs,        │
│            [NEW] 20261226143001_AddCustomersTable.cs,       │
│            ...                                              │
│          }                                                  │
│                                                             │
│  6. Package ZIP                                             │
│     ZipPackager.Package(files)                              │
└───────────────────┬─────────────────────────────────────────┘
                    │
                    ▼
         ┌──────────────────────────────┐
         │  byte[] (ZIP file)           │
         │  WITH MIGRATIONS ← NEW        │
         └──────────────────────────────┘
```

---

## 3. FileGenerator: Existing vs. NEW Logic

### Current FileGenerator.GenerateAsync()

```csharp
public async Task<IReadOnlyCollection<GeneratedFile>> GenerateAsync(
    string templateRoot,
    TemplateModel model,
    CancellationToken cancellationToken = default)
{
    var resourceNames = templateLoader.GetTemplateSuffixes(templateRoot);
    var files = new List<GeneratedFile>(resourceNames.Count);

    foreach (var resourceName in resourceNames)
    {
        // Load, render, collect
        var template = await templateLoader.LoadAsync(resourceName, cancellationToken);
        var rendered = templateEngine.Render(template, model);
        
        // Skip empty templates
        if (string.IsNullOrWhiteSpace(rendered))
            continue;

        // Build output path
        var outputPath = ...; // complex path substitution
        
        files.Add(new GeneratedFile(outputPath, rendered));
    }

    return files;
}
```

### NEW: FileGenerator.GenerateAsync() WITH Domain Module Migrations

```csharp
public async Task<IReadOnlyCollection<GeneratedFile>> GenerateAsync(
    string templateRoot,
    TemplateModel model,
    CancellationToken cancellationToken = default)
{
    var resourceNames = templateLoader.GetTemplateSuffixes(templateRoot);
    var files = new List<GeneratedFile>(resourceNames.Count);

    // ✅ EXISTING: Loop over all .sbn templates
    foreach (var resourceName in resourceNames)
    {
        var template = await templateLoader.LoadAsync(resourceName, cancellationToken);
        var rendered = templateEngine.Render(template, model);
        
        if (string.IsNullOrWhiteSpace(rendered))
            continue;

        var outputPath = ...;
        files.Add(new GeneratedFile(outputPath, rendered));
    }

    // 🆕 NEW: Generate domain module migrations
    if (model.ServiceType == ServiceType.RestApi && model.DomainModules.Count > 0)
    {
        var migrationFiles = await GenerateDomainModuleMigrationsAsync(
            templateRoot,
            model,
            cancellationToken);
        
        files.AddRange(migrationFiles);
    }

    return files;
}

// 🆕 NEW METHOD
private async Task<IReadOnlyCollection<GeneratedFile>> GenerateDomainModuleMigrationsAsync(
    string templateRoot,
    TemplateModel model,
    CancellationToken cancellationToken)
{
    var files = new List<GeneratedFile>();
    
    // Migration template path
    var templatePath = Path.Combine(
        templateRoot,
        "src/__PROJECT__/Data/Migrations",
        "{{ model.names.dot_net_class_name }}_Domain_{{ module.migration_timestamp }}_{{ module.migration_class_name }}.cstemplate.sbn");

    if (!File.Exists(templatePath))
        return files; // Template not in this root, feature not applicable

    var template = await templateLoader.LoadAsync(templatePath, cancellationToken);

    // Loop: each domain module gets its own migration file
    foreach (var module in model.DomainModules)
    {
        // Create module-scoped context
        var moduleContext = new { model, module };
        
        // Render migration with module-specific data
        var rendered = templateEngine.Render(template, moduleContext);

        if (string.IsNullOrWhiteSpace(rendered))
            continue;

        // Build output path
        var projectName = model.DerivedNames.ProjectFile[..^7]; // strip .csproj
        var outputPath = $"src/{projectName}/Data/Migrations/{module.MigrationTimestamp}_{module.MigrationClassName}.cs";

        files.Add(new GeneratedFile(outputPath, rendered));
    }

    return files;
}
```

---

## 4. TemplateModelBuilder: Existing vs. NEW Logic

### Current TemplateModelBuilder.Build()

```csharp
public static TemplateModel Build(
    ForgeManifest manifest,
    string cloudProvider,
    string genesisVersion = "3.2.0")
{
    // Build Genesis modules
    var selectedModules = manifest.GenesisModules
        .Select(moduleName => new SelectedModule { ... })
        .ToList();

    // Build Canvas modules
    var selectedCanvasModules = manifest.CanvasModules
        .Select(moduleName => new SelectedCanvasModule { ... })
        .ToList();

    return new TemplateModel
    {
        Manifest = manifest,
        DefaultTenantId = manifest.InitialTenantId?.ToString("D"),
        DerivedNames = BuildDerivedNames(manifest),
        CloudProvider = cloudProvider,
        SelectedModules = selectedModules,
        SelectedCanvasModules = selectedCanvasModules,
        CurrentYear = DateTime.UtcNow.Year.ToString(),
        GenesisVersion = genesisVersion,
    };
}
```

### NEW: TemplateModelBuilder.Build() WITH Domain Modules

```csharp
public static TemplateModel Build(
    ForgeManifest manifest,
    string cloudProvider,
    string genesisVersion = "3.2.0")
{
    // Build Genesis modules (unchanged)
    var selectedModules = manifest.GenesisModules
        .Select(moduleName => new SelectedModule { ... })
        .ToList();

    // Build Canvas modules (unchanged)
    var selectedCanvasModules = manifest.CanvasModules
        .Select(moduleName => new SelectedCanvasModule { ... })
        .ToList();

    // 🆕 NEW: Build domain module metadata
    var domainModules = new List<GeneratedDomainModule>();
    if (manifest.ServiceType == ServiceType.RestApi && manifest.DomainModules.Count > 0)
    {
        domainModules = GenerateDomainModuleMetadata(
            manifest.DomainModules,
            manifest.Product,
            manifest.ServiceName,
            manifest.MultiTenancy);
    }

    return new TemplateModel
    {
        Manifest = manifest,
        DefaultTenantId = manifest.InitialTenantId?.ToString("D"),
        DerivedNames = BuildDerivedNames(manifest),
        CloudProvider = cloudProvider,
        SelectedModules = selectedModules,
        SelectedCanvasModules = selectedCanvasModules,
        CurrentYear = DateTime.UtcNow.Year.ToString(),
        GenesisVersion = genesisVersion,
        DomainModules = domainModules,  // 🆕 NEW
    };
}

// 🆕 NEW METHOD
private static List<GeneratedDomainModule> GenerateDomainModuleMetadata(
    IReadOnlyList<DomainModuleSpec> specs,
    string product,
    string serviceName,
    bool isMultiTenant)
{
    var modules = new List<GeneratedDomainModule>();
    var migrationTimestamp = GenerateMigrationBaseTimestamp(); // e.g., 20261226143000

    foreach (var spec in specs)
    {
        // Map C# types to PostgreSQL types
        var generatedFields = spec.Fields
            .Select(f => new GeneratedField
            {
                Name = f.Name,
                CSharpType = f.CSharpType,
                PostgresType = MapCSharpTypeToPostgresType(
                    f.CSharpType,
                    f.MaxLength,
                    f.Precision,
                    f.Scale),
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
            Name = spec.Name,                    // "Product"
            PluralName = spec.PluralName,        // "Products"
            TableName = ConvertToSnakeCase(spec.PluralName),  // "products"
            Namespace = $"{BaseNamespace}.{spec.PluralName}", // "FiatPunto.Products"
            Fields = generatedFields,
            Indexes = generatedIndexes,
            MigrationTimestamp = migrationTimestamp,          // "20261226143000"
            MigrationClassName = $"Add{spec.PluralName}Table", // "AddProductsTable"
            IsMultiTenant = isMultiTenant,
        };

        modules.Add(module);
        
        // Increment for next module (avoid collisions)
        migrationTimestamp = IncrementMigrationTimestamp(migrationTimestamp);
    }

    return modules;
}

private static string MapCSharpTypeToPostgresType(
    string csharpType,
    int? maxLength,
    int? precision,
    int? scale)
{
    return csharpType switch
    {
        "string" => maxLength.HasValue 
            ? $"character varying({maxLength})" 
            : "text",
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

---

## 5. ManifestValidator: What Gets Added

### Current Validator (Partial)

```csharp
public ValidationResult Validate(ForgeManifest manifest)
{
    var errors = new List<string>();

    // ... existing validations ...
    
    if (manifest.ServiceType == ServiceType.RestApi && !manifest.MultiTenancy)
        errors.Add("REST API prints require MultiTenancy.");

    // ... more validations ...

    return new ValidationResult { Errors = errors };
}
```

### NEW: Validator Rules for Domain Modules

```csharp
// 🆕 NEW: Add these validation rules

// Domain modules only for RestApi + MultiTenant
if (manifest.DomainModules.Count > 0)
{
    if (manifest.ServiceType != ServiceType.RestApi)
        errors.Add("DomainModules are only supported for REST API prints.");
    
    if (!manifest.MultiTenancy)
        errors.Add("DomainModules require MultiTenancy=true.");
    
    if (manifest.Database?.Engine is not ("postgresql" or null))
        errors.Add("DomainModules require PostgreSQL database.");

    // Validate each domain module
    foreach (var module in manifest.DomainModules)
    {
        if (string.IsNullOrWhiteSpace(module.Name))
            errors.Add("DomainModule name is required.");

        if (string.IsNullOrWhiteSpace(module.PluralName))
            errors.Add($"DomainModule '{module.Name}' pluralName is required.");

        if (module.Fields.Count == 0)
            errors.Add($"DomainModule '{module.Name}' must have at least one field.");

        // Validate each field
        foreach (var field in module.Fields)
        {
            if (string.IsNullOrWhiteSpace(field.Name))
                errors.Add($"Field in '{module.Name}' has no name.");

            if (string.IsNullOrWhiteSpace(field.CSharpType))
                errors.Add($"Field '{field.Name}' in '{module.Name}' has no type.");

            // Validate supported types
            var supportedTypes = new[] { 
                "string", "int", "long", "decimal", "bool", 
                "DateTime", "DateTimeOffset", "Guid", "byte[]" 
            };
            if (!supportedTypes.Contains(field.CSharpType))
                errors.Add($"Type '{field.CSharpType}' is not supported.");
        }
    }
}
```

---

## 6. Data Flow: From Manifest to Migration File

```
Step 1: Input Manifest
┌────────────────────────────────────┐
│ domainModules: [                   │
│   {                                │
│     name: "Product",               │
│     pluralName: "Products",        │
│     fields: [                      │
│       { name: "Sku", ... },        │
│       { name: "Price", ... }       │
│     ]                              │
│   }                                │
│ ]                                  │
└────────────────┬───────────────────┘
                 │
                 ▼
Step 2: ManifestValidator
┌────────────────────────────────────┐
│ ✓ ServiceType == RestApi           │
│ ✓ MultiTenancy == true             │
│ ✓ Database engine == postgresql    │
│ ✓ Module has name, pluralName      │
│ ✓ Fields have names, types         │
└────────────────┬───────────────────┘
                 │
                 ▼
Step 3: TemplateModelBuilder
┌────────────────────────────────────────────────────────┐
│ domainModules: [                                       │
│   {                                                    │
│     Name: "Product",                                  │
│     PluralName: "Products",                           │
│     TableName: "products",                            │
│     Namespace: "FiatPunto.Products",                  │
│     MigrationTimestamp: "20261226143000",             │
│     MigrationClassName: "AddProductsTable",           │
│     Fields: [                                         │
│       {                                               │
│         Name: "Sku",                                  │
│         CSharpType: "string",                         │
│         PostgresType: "character varying(50)",        │
│         Nullable: false,                              │
│         MaxLength: 50                                 │
│       },                                              │
│       {                                               │
│         Name: "Price",                                │
│         CSharpType: "decimal",                        │
│         PostgresType: "numeric(18,2)",                │
│         Nullable: true,                               │
│         Precision: 18,                                │
│         Scale: 2                                      │
│       }                                               │
│     ],                                                │
│     Indexes: [...]                                    │
│   }                                                   │
│ ]                                                     │
└────────────────┬───────────────────────────────────────┘
                 │
                 ▼
Step 4: FileGenerator.GenerateDomainModuleMigrationsAsync()
┌────────────────────────────────────────────────────────┐
│ For each module:                                       │
│   1. Load migration template (.cstemplate.sbn)        │
│   2. Render with { model, module } context           │
│   3. Create output file:                             │
│      "src/YourProject/Data/Migrations/               │
│       20261226143000_AddProductsTable.cs"             │
│   4. Add to GeneratedFile[] collection               │
└────────────────┬───────────────────────────────────────┘
                 │
                 ▼
Step 5: Generated Migration File
┌────────────────────────────────────────────────────────┐
│ using System;                                         │
│ using Microsoft.EntityFrameworkCore.Migrations;      │
│                                                       │
│ namespace FiatPunto.Products.Data.Migrations         │
│ {                                                     │
│     public partial class AddProductsTable : Migration│
│     {                                                 │
│         protected override void Up(...)              │
│         {                                            │
│             migrationBuilder.CreateTable(            │
│                 name: "products",                    │
│                 columns: table => new               │
│                 {                                    │
│                     TenantId = ...,                  │
│                     Id = ...,                        │
│                     Sku = table.Column<string>(      │
│                         type: "character varying(50)"│
│                         ...,                         │
│                     ),                               │
│                     Price = table.Column<decimal>(...│
│                     ...                              │
│                 }                                    │
│             );                                       │
│         }                                            │
│                                                       │
│         protected override void Down(...)            │
│         {                                            │
│             migrationBuilder.DropTable(...);         │
│         }                                            │
│     }                                                 │
│ }                                                     │
└────────────────┬───────────────────────────────────────┘
                 │
                 ▼
Step 6: User Applies
         dotnet ef database update
              ↓
         ✅ products table created
            with TenantId, Id, Sku, Price, CreatedAt, UpdatedAt
```

---

## 7. Files Modified/Created

```
Manifest/
  ├── ForgeManifest.cs .................. [MODIFIED] Add DomainModules property
  ├── DomainModuleSpec.cs .............. [NEW] Domain module specification
  ├── FieldSpec.cs ..................... [NEW] Field definition
  └── IndexSpec.cs ..................... [NEW] Index definition

Generation/
  ├── PrintGenerator.cs ................ [UNCHANGED] Orchestrator
  ├── TemplateModelBuilder.cs .......... [MODIFIED] Add domain module metadata
  ├── FileGenerator.cs ................. [MODIFIED] Add migration loop
  └── GeneratedDomainModule.cs ......... [NEW] Metadata for rendering
     GeneratedField.cs ................ [NEW] Field metadata
     GeneratedIndex.cs ................ [NEW] Index metadata

Validation/
  └── ManifestValidator.cs ............ [MODIFIED] Add domain module validation

Templating/
  └── (unchanged)

Templates/rest-api/src/__PROJECT__/Data/Migrations/
  └── {{ model.names.dot_net_class_name }}_Domain_{{ module.migration_timestamp }}_{{ module.migration_class_name }}.cstemplate.sbn
      [NEW] Migration template for domain modules
```

---

## 8. Summary: Integration Points

| Component | Change | Reason |
|-----------|--------|--------|
| **ForgeManifest** | Add DomainModules property | Carry module specs through pipeline |
| **ManifestValidator** | Add validation rules | Catch errors early |
| **TemplateModelBuilder** | Add metadata generation | Build GeneratedDomainModule objects |
| **FileGenerator** | Add migration loop | Generate migration files for each module |
| **Migration template** | Create new .sbn | Scriban template for rendering |

**Total: 5 integration points, all additive (no existing code removed)**

---

**Status: Ready for Implementation ✅**

Full details: `BFF_MIGRATION_GENERATION_INTEGRATED_PLAN.md`
