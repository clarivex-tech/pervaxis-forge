# BFF Migration Generation — Implementation Proposal

**Goal:** Auto-generate EF Core migration files when print-bff-module-generator creates a new domain module.

**Phase:** I (MVP)  
**Effort:** 6–8 hours  
**Risk:** Low (follows existing patterns, isolated change)

---

## Executive Summary

The REST API print template **already generates migrations** for platform-level tables (Tenants, OutboxMessages, Workspace Tasks). We'll extend this to support **user-defined domain modules** (Products, Customers, Orders).

**Smallest change:** Add a migration template + generator helper that accepts a module spec and renders a migration file.

---

## What Needs to Be Done

### 1. Create Migration Template File

**File:** `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/rest-api/Module.Migration.cstemplate.sbn`

A Scriban template that renders an EF Core migration. Key features:
- Multi-tenant support (composite primary key: TenantId + Id)
- Field type mapping (C# types → PostgreSQL types)
- Indexes (unique + regular)
- Foreign keys to parent tables
- Up() and Down() methods

**Template input (Scriban context):**
```
model.module_name              → "Product"
model.module_plural_name       → "Products"
model.table_name               → "products"
model.namespace                → "FiatPunto.Products.Data.Migrations"
model.is_multi_tenant          → true
model.fields[*].name           → "Sku"
model.fields[*].csharp_type    → "string"
model.fields[*].postgres_type  → "character varying(50)"
model.fields[*].nullable       → false
model.indexes[*].columns       → ["Sku"]
model.indexes[*].is_unique     → true
```

---

### 2. Create Migration Model Class

**File:** `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Models/ModuleMigrationModel.cs`

```csharp
public class ModuleMigrationModel
{
    public string ModuleName { get; set; }
    public string ModulePluralName { get; set; }
    public string TableName { get; set; }
    public string Namespace { get; set; }
    public bool IsMultiTenant { get; set; }
    
    public List<FieldDefinition> Fields { get; set; } = new();
    public List<IndexDefinition> Indexes { get; set; } = new();
}

public class FieldDefinition
{
    public string Name { get; set; }
    public string CSharpType { get; set; }
    public string PostgresType { get; set; }
    public int? MaxLength { get; set; }
    public int? Precision { get; set; }
    public int? Scale { get; set; }
    public bool Nullable { get; set; }
    public string? Default { get; set; }
}

public class IndexDefinition
{
    public List<string> Columns { get; set; }
    public bool IsUnique { get; set; }
}
```

---

### 3. Create Migration Generator Helper

**File:** `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/ModuleMigrationGenerator.cs`

```csharp
public class ModuleMigrationGenerator
{
    private readonly FileGenerator fileGenerator;

    public ModuleMigrationGenerator(FileGenerator fileGenerator = null)
    {
        this.fileGenerator = fileGenerator ?? new FileGenerator();
    }

    public async Task<(string mainFile, string designerFile)> GenerateMigrationAsync(
        ModuleMigrationModel model,
        string outputPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        // Generate migration timestamp (read existing migrations, increment)
        var timestamp = GenerateMigrationTimestamp(outputPath);
        var migrationName = $"Add{model.ModulePluralName}Table";

        // Render main migration file
        var mainFileName = $"{timestamp}_{migrationName}.cs";
        var designerFileName = $"{timestamp}_{migrationName}.Designer.cs";

        // For Phase I, we generate only the main migration.
        // Designer file (ModelSnapshot changes) is managed by EF CLI.
        
        return (mainFileName, designerFileName);
    }

    private static string GenerateMigrationTimestamp(string migrationsPath)
    {
        var existingMigrations = Directory.GetFiles(migrationsPath, "*_*.cs")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => name.Length > 15 && char.IsDigit(name[0]))
            .OrderByDescending(x => x)
            .FirstOrDefault();

        if (existingMigrations == null)
            return DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        // Parse existing timestamp and increment
        var lastTimestamp = existingMigrations.Substring(0, 14);
        if (long.TryParse(lastTimestamp, out var numeric))
        {
            // Add 1 second to ensure uniqueness
            var next = numeric + 1;
            return next.ToString("00000000000000");
        }

        return DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    }
}
```

---

### 4. Update FileGenerator (if needed)

Check if the existing `FileGenerator` class can render our migration template. If not, add a method:

```csharp
public async Task<string> RenderTemplateAsync(
    string templatePath,
    ModuleMigrationModel model,
    CancellationToken cancellationToken = default)
{
    var template = await File.ReadAllTextAsync(templatePath, cancellationToken);
    var liquid = Scriban.Template.Parse(template);
    return await liquid.RenderAsync(new { model }, null, cancellationToken);
}
```

---

### 5. Create Print Agent (or CLI Command)

**New agent:** `print-bff-module-generator` (if not already exists)

This agent:
- Takes a module spec (JSON/YAML)
- Calls `ModuleMigrationGenerator`
- Generates entity model, configuration, and migration files
- Writes to the specified project

**Input:**
```json
{
  "projectRoot": "/path/to/api",
  "moduleName": "Product",
  "pluralName": "Products",
  "namespace": "FiatPunto.Products",
  "fields": [...],
  "isMultiTenant": true
}
```

**Output:**
- `src/Products/Product.cs` (entity model)
- `src/Products/ProductConfiguration.cs` (EF configuration)
- `src/Data/Migrations/{TIMESTAMP}_AddProductsTable.cs` (migration)

---

## Implementation Order

### Phase I (MVP): Migration Template Only

1. Create Scriban template: `Module.Migration.cstemplate.sbn`
2. Create `ModuleMigrationModel` class
3. Create `ModuleMigrationGenerator` helper
4. Test with one sample module (Products)
5. Verify: `dotnet ef database update` applies the migration

**Duration:** 4–5 hours  
**Output:** Works for basic CRUD modules with standard fields

### Phase II (Future): Full Agent

1. Create `print-bff-module-generator` agent
2. Generate entity model + configuration + migration
3. Support relationships (foreign keys, navigations)
4. Test with complex module (Customers with Addresses)

**Duration:** 3–4 hours  
**Output:** One-step domain module generation

---

## Validation Checklist

- [ ] Migration template renders without errors
- [ ] Generated migration file has correct timestamp
- [ ] File naming: `{TIMESTAMP}_Add{ModuleName}Table.cs`
- [ ] Namespace matches project
- [ ] Table name is plural snake_case (e.g., `products`)
- [ ] All fields present with correct types
- [ ] MaxLength/Precision/Scale applied
- [ ] Nullable/not-null correct
- [ ] TenantId column present (if multi-tenant)
- [ ] Composite primary key correct (if multi-tenant)
- [ ] Foreign key to tenants (if multi-tenant)
- [ ] Indexes created with correct names
- [ ] Migration compiles: `dotnet build`
- [ ] EF migrations list includes new migration
- [ ] `dotnet ef database update` succeeds
- [ ] Table created in PostgreSQL
- [ ] All constraints enforced

---

## Sample Module: Products

**Input:**
```json
{
  "moduleName": "Product",
  "pluralName": "Products",
  "namespace": "FiatPunto.Products",
  "fields": [
    { "name": "Sku", "csharpType": "string", "postgresType": "character varying(50)", "maxLength": 50, "nullable": false, "index": "unique" },
    { "name": "Name", "csharpType": "string", "postgresType": "character varying(200)", "maxLength": 200, "nullable": false },
    { "name": "Price", "csharpType": "decimal", "postgresType": "numeric(18,2)", "precision": 18, "scale": 2, "nullable": true },
    { "name": "Status", "csharpType": "string", "postgresType": "character varying(32)", "maxLength": 32, "nullable": false, "default": "\"Active\"" }
  ],
  "isMultiTenant": true,
  "indexes": [
    { "columns": ["Sku"], "isUnique": true },
    { "columns": ["Status"] }
  ]
}
```

**Expected Output:** `Migrations/20261226143022_AddProductsTable.cs`

---

## Risks & Mitigations

| Risk | Mitigation |
|---|---|
| Migration timestamp collision | Use DateTime.UtcNow + read existing migrations to avoid duplicates |
| Field type mismatch (C# → SQL) | Hardcode type mappings; test with common types (string, Guid, decimal, bool, DateTime) |
| Template rendering errors | Test Scriban syntax thoroughly; use existing migration templates as reference |
| Multi-tenant column missing | Always generate TenantId if `isMultiTenant=true`; test both cases |
| Designer file missing | Phase I: Don't generate Designer files. EF CLI manages them. Phase II: If needed, generate from model metadata |

---

## References

- **Template system:** `Pervaxis.Forge.Engine/Templating/`
- **Existing migrations:** `Templates/rest-api/src/__PROJECT__/Data/Migrations/`
- **Model builder:** `Pervaxis.Forge.Engine/Generation/TemplateModelBuilder.cs`
- **Multi-tenancy pattern:** See `AddTenants` migration (composite key, FK to tenants)

---

## Next Steps

1. **Review this proposal** — confirm approach aligns with Forge architecture
2. **Create migration template** — `Module.Migration.cstemplate.sbn`
3. **Build generator helper** — `ModuleMigrationGenerator.cs`
4. **Test end-to-end** — generate, compile, apply migration
5. **Document sample** — show user workflow (if manual) or agent workflow (if agent exists)

---

**Ready to proceed?** Confirm and I'll start implementation.
