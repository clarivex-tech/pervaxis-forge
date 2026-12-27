/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */

using System;
using System.Collections.Generic;

namespace Pervaxis.Forge.Engine.Generation;

/// <summary>
/// Generated metadata for a domain module that will be created as an EF Core entity.
/// Built from DomainModuleSpec and ready for migration generation.
/// </summary>
public sealed record GeneratedDomainModule
{
    /// <summary>
    /// Module name in PascalCase (e.g. "Product"). Unique across the manifest.
    /// Used for class name, table name and navigation properties.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Module plural name in PascalCase (e.g. "Products"). Used for DbSet property name.
    /// </summary>
    public required string PluralName { get; init; }

    /// <summary>
    /// Database table name in snake_case. Derived from PluralName.
    /// Example: "Products" → "products"
    /// </summary>
    public required string TableName { get; init; }

    /// <summary>
    /// Order for deterministic migration generation. Non-negative integer.
    /// Used to sequence multiple domain modules in a predictable order.
    /// </summary>
    public required int Order { get; init; }

    /// <summary>
    /// Deterministic migration ID: timestamp (yyyyMMddHHmmss) + order-based suffix.
    /// Ensures regeneration produces the same ID.
    /// Example: "20261224120000_0_AddProduct"
    /// </summary>
    public required string MigrationId { get; init; }

    /// <summary>
    /// Migration method name: "Add{Name}".
    /// Example: "AddProduct"
    /// </summary>
    public required string MigrationMethodName { get; init; }

    /// <summary>
    /// Descriptive comment for the migration.
    /// From the DomainModuleSpec.Description or auto-generated.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// All fields (properties) for this module. Includes Id and tenant-scoped fields.
    /// </summary>
    public required IReadOnlyList<GeneratedField> Fields { get; init; }

    /// <summary>
    /// Indexes (including unique constraints) on this module's table.
    /// </summary>
    public required IReadOnlyList<GeneratedIndex> Indexes { get; init; }

    /// <summary>
    /// Whether this entity inherits from TenantEntity&lt;Guid&gt;.
    /// Always true for domain modules (tenant-owned).
    /// </summary>
    public bool IsTenantOwned => true;

    /// <summary>
    /// Whether soft-delete is enabled (DeletedAt field included).
    /// Domain modules always include soft-delete support.
    /// </summary>
    public bool HasSoftDelete => true;

    /// <summary>
    /// Gets the full class name including namespace.
    /// Format: "Pervaxis.{Product}.{Service}.Models.{Name}"
    /// </summary>
    public string FullClassName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the DbContext DbSet property declaration.
    /// Format: "public DbSet&lt;{Name}&gt; {PluralName} { get; set; } = null!;"
    /// </summary>
    public string DbSetProperty => $"public DbSet<{Name}> {PluralName} {{ get; set; }} = null!;";

    /// <summary>
    /// Gets the entity configuration method name.
    /// Format: "Configure{Name}"
    /// </summary>
    public string ConfigureMethodName => $"Configure{Name}";

    /// <summary>
    /// Generated C# code for the Migration.Up() method body.
    /// Contains CreateTable, columns, indexes, and constraints.
    /// Set by TemplateModelBuilder after MigrationGenerator processes this module.
    /// </summary>
    public string? UpMethodCode { get; init; }

    /// <summary>
    /// Generated C# code for the Migration.Down() method body.
    /// Contains DropTable.
    /// Set by TemplateModelBuilder after MigrationGenerator processes this module.
    /// </summary>
    public string? DownMethodCode { get; init; }

    /// <summary>
    /// Generated C# code for the ModelSnapshot.BuildTargetModel() configuration.
    /// Defines entity structure, properties, indexes after migration applies.
    /// Set by TemplateModelBuilder after MigrationGenerator processes this module.
    /// </summary>
    public string? BuildTargetModelCode { get; init; }

    /// <summary>
    /// Gets the migration ID suitable for [Migration] attribute (without order suffix).
    /// Example: "20261224120000_0_AddProduct" → "20261224120000"
    /// </summary>
    public string MigrationIdForAttribute => MigrationGenerator.ExtractMigrationIdForAttribute(MigrationId);

    /// <summary>
    /// Gets the migration class name without "Add" prefix.
    /// Example: "AddProduct" → "Product"
    /// </summary>
    public string MigrationClassName => MigrationGenerator.GetMigrationClassName(MigrationMethodName);
}

/// <summary>
/// Generated metadata for a single field (property) of a domain module.
/// </summary>
public sealed record GeneratedField
{
    /// <summary>
    /// Field name in PascalCase (e.g. "ProductName"). Must be unique within the module.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// C# type name (e.g. "string", "int", "DateTime", "decimal").
    /// </summary>
    public required string CSharpType { get; init; }

    /// <summary>
    /// PostgreSQL column type (e.g. "character varying(255)", "integer", "timestamp with time zone", "numeric(18,2)").
    /// Determined by TypeMapper from CSharpType, MaxLength, Precision, and Scale.
    /// </summary>
    public required string PostgreSqlType { get; init; }

    /// <summary>
    /// Database column name in snake_case. Derived from Name.
    /// Example: "ProductName" → "product_name"
    /// </summary>
    public required string ColumnName { get; init; }

    /// <summary>
    /// Whether this field is required (non-nullable). Affects C# and database constraints.
    /// </summary>
    public required bool Required { get; init; }

    /// <summary>
    /// Maximum length for string fields. Applied as column constraint.
    /// Null for non-string types or unlimited strings.
    /// </summary>
    public int? MaxLength { get; init; }

    /// <summary>
    /// Precision for decimal fields (total significant digits).
    /// Null for non-decimal types.
    /// </summary>
    public int? Precision { get; init; }

    /// <summary>
    /// Scale for decimal fields (digits after decimal point).
    /// Null for non-decimal types. Must be ≤ Precision.
    /// </summary>
    public int? Scale { get; init; }

    /// <summary>
    /// Default value as a string (e.g. "false", "'active'", "0").
    /// Applied in the migration and EF Core configuration.
    /// </summary>
    public string? Default { get; init; }

    /// <summary>
    /// Whether the column uses database-generated default (e.g. gen_random_uuid(), NOW()).
    /// </summary>
    public bool HasDatabaseDefault { get; init; }

    /// <summary>
    /// Database default SQL expression (e.g. "gen_random_uuid()", "NOW()", "0").
    /// Only meaningful if HasDatabaseDefault is true.
    /// </summary>
    public string? DatabaseDefaultValueSql { get; init; }

    /// <summary>
    /// Indicates if this is an auto-generated system field (like CreatedAt, UpdatedAt, DeletedAt).
    /// System fields are not part of user input or API contracts.
    /// </summary>
    public bool IsSystemField { get; init; }

    /// <summary>
    /// Gets the C# property declaration with correct nullability.
    /// Example: "public string ProductName { get; set; } = null!;" or "public int? Quantity { get; set; }"
    /// </summary>
    public string CSharpPropertyDeclaration
    {
        get
        {
            var nullability = Required || CSharpType.Contains("?") ? string.Empty : "?";
            var defaultInit = Required ? " = null!;" : ";";
            return $"public {CSharpType}{nullability} {Name} {{ get; set; }}{defaultInit}";
        }
    }

    /// <summary>
    /// Gets the EF Core HasMaxLength() configuration if applicable.
    /// Example: "entity.Property(x => x.ProductName).HasMaxLength(255);"
    /// </summary>
    public string? EfCoreMaxLengthConfig => MaxLength.HasValue
        ? $"entity.Property(x => x.{Name}).HasMaxLength({MaxLength});"
        : null;

    /// <summary>
    /// Gets the EF Core HasPrecision() configuration if applicable.
    /// Example: "entity.Property(x => x.Price).HasPrecision(18, 2);"
    /// </summary>
    public string? EfCorePrecisionConfig => (Precision.HasValue && Scale.HasValue)
        ? $"entity.Property(x => x.{Name}).HasPrecision({Precision}, {Scale});"
        : null;
}

/// <summary>
/// Generated metadata for an index on a domain module table.
/// </summary>
public sealed record GeneratedIndex
{
    /// <summary>
    /// Column names for this index (in snake_case, as they appear in the database).
    /// </summary>
    public required IReadOnlyList<string> Columns { get; init; }

    /// <summary>
    /// Whether this index enforces uniqueness (UNIQUE constraint).
    /// </summary>
    public required bool IsUnique { get; init; }

    /// <summary>
    /// Auto-generated index name. Format: "idx_{table}_{columns}" or "idx_{table}_{columns}_unique".
    /// Example: "idx_products_sku_unique"
    /// </summary>
    public required string IndexName { get; init; }

    /// <summary>
    /// Gets the EF Core HasIndex() configuration string.
    /// Example: 'entity.HasIndex(x => new { x.Sku }).IsUnique();'
    /// </summary>
    public string EfCoreConfiguration
    {
        get
        {
            var columnProps = string.Join(", ", Columns.Select(col =>
                // Convert snake_case to PascalCase for property name
                string.Concat(col.Split('_').Select(word =>
                    char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant()))
            ));

            var unique = IsUnique ? ".IsUnique()" : "";
            return Columns.Count == 1
                ? $"entity.HasIndex(e => e.{columnProps}){unique};"
                : $"entity.HasIndex(e => new {{ {columnProps} }}){unique};";
        }
    }
}
