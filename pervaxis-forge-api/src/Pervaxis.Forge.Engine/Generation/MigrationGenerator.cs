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
using System.Linq;
using System.Text;

namespace Pervaxis.Forge.Engine.Generation;

/// <summary>
/// Generates EF Core migration code for domain modules.
/// Creates Up(), Down(), and Designer metadata.
/// </summary>
public static class MigrationGenerator
{
    /// <summary>
    /// Generates the Up() method body for a domain module migration.
    /// Creates the table with all columns, constraints, and indexes.
    /// </summary>
    /// <param name="module">The domain module metadata.</param>
    /// <returns>C# code for the Up() method (without method signature).</returns>
    public static string GenerateUpMethod(GeneratedDomainModule module)
    {
        ArgumentNullException.ThrowIfNull(module);

        var sb = new StringBuilder();
        sb.AppendLine("            migrationBuilder.CreateTable(");
        sb.AppendLine($"                name: \"{module.TableName}\",");
        sb.AppendLine("                columns: table => new");
        sb.AppendLine("                {");

        // Add all columns
        foreach (var field in module.Fields.OrderBy(f => f.ColumnName))
        {
            sb.Append($"                    {ToPascalCase(field.ColumnName)} = table.Column<{field.CSharpType}>(");
            sb.Append($"type: \"{field.PostgreSqlType}\", ");

            // Add nullable constraint
            var nullable = !field.Required && !field.IsSystemField ? "nullable: true" : "nullable: false";
            sb.Append(nullable);

            // Add database default if present
            if (field.HasDatabaseDefault && !string.IsNullOrEmpty(field.DatabaseDefaultValueSql))
            {
                sb.Append($", defaultValueSql: \"{field.DatabaseDefaultValueSql}\"");
            }
            else if (!string.IsNullOrEmpty(field.Default))
            {
                sb.Append($", defaultValue: {field.Default}");
            }

            sb.AppendLine("),");
        }

        sb.AppendLine("                },");
        sb.AppendLine("                constraints: table =>");
        sb.AppendLine("                {");

        // Primary key: (tenant_id, id)
        var pkIndex = module.Indexes.First(i => i.IsUnique && i.Columns.SequenceEqual(new[] { "tenant_id", "id" }));
        sb.AppendLine($"                    table.PrimaryKey(\"{pkIndex.IndexName}\", ");
        sb.AppendLine("                        x => new { x.TenantId, x.Id });");

        // User-defined constraints and foreign keys would go here
        // (not generated for domain modules in Phase 3 - no cross-module FKs)

        sb.AppendLine("                }");
        sb.AppendLine("            );");

        // Create indexes
        var tenantIdArr = new[] { "tenant_id", "id" };
        foreach (var index in module.Indexes.Where(i => !i.IsUnique || !i.Columns.SequenceEqual(tenantIdArr)))
        {
            var columnList = string.Join(", ", index.Columns.Select(c => $"\"{c}\""));
            var unique = index.IsUnique ? ", unique: true" : "";
            sb.AppendLine($"            migrationBuilder.CreateIndex(");
            sb.AppendLine($"                name: \"{index.IndexName}\",");
            sb.AppendLine($"                table: \"{module.TableName}\",");
            sb.AppendLine($"                columns: new[] {{ {columnList} }}{unique});");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Generates the Down() method body for a domain module migration.
    /// Simply drops the table.
    /// </summary>
    /// <param name="module">The domain module metadata.</param>
    /// <returns>C# code for the Down() method (without method signature).</returns>
    public static string GenerateDownMethod(GeneratedDomainModule module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return $"            migrationBuilder.DropTable(name: \"{module.TableName}\");";
    }

    /// <summary>
    /// Generates the BuildTargetModel() method body for Designer.cs.
    /// Defines the entity structure after the migration is applied.
    /// </summary>
    /// <param name="module">The domain module metadata.</param>
    /// <param name="efCoreVersion">EF Core version (e.g. "9.0.0").</param>
    /// <returns>C# code for BuildTargetModel().</returns>
    public static string GenerateBuildTargetModel(GeneratedDomainModule module, string efCoreVersion = "9.0.0")
    {
        ArgumentNullException.ThrowIfNull(module);

        var sb = new StringBuilder();
        sb.AppendLine($"            #pragma warning disable 219");
        sb.AppendLine($"            var {ToCamelCase(module.Name)}Builder = modelBuilder.Entity(\"{module.FullClassName}\", b =>");
        sb.AppendLine("            {");

        // Basic table configuration
        sb.AppendLine($"                b.ToTable(\"{module.TableName}\");");
        
        var pkIndexForModel = module.Indexes.First(i => i.IsUnique && i.Columns.SequenceEqual(new[] { "tenant_id", "id" }));
        sb.AppendLine($"                b.HasKey(\"TenantId\", \"Id\").HasName(\"{pkIndexForModel.IndexName}\");");

        // Properties
        foreach (var field in module.Fields.OrderBy(f => f.ColumnName))
        {
            if (field.IsSystemField && (field.Name == "TenantId" || field.Name == "Id"))
                continue; // Skip base class properties

            var camelName = ToCamelCase(field.Name);
            sb.AppendLine($"                b.Property<{field.CSharpType}>(\"{field.Name}\")");
            sb.AppendLine($"                    .HasColumnName(\"{field.ColumnName}\")");
            sb.AppendLine($"                    .HasColumnType(\"{field.PostgreSqlType}\")");

            if (field.Required && !field.IsSystemField)
                sb.AppendLine($"                    .IsRequired()");

            if (field.MaxLength.HasValue)
                sb.AppendLine($"                    .HasMaxLength({field.MaxLength})");

            if (field.Precision.HasValue && field.Scale.HasValue)
                sb.AppendLine($"                    .HasPrecision({field.Precision}, {field.Scale})");

            sb.AppendLine($"                    .HasConversion<string>();");
        }

        // Indexes
        var tenantIdForIndexCheck = new[] { "tenant_id", "id" };
        foreach (var index in module.Indexes.Where(i => !(i.IsUnique && i.Columns.SequenceEqual(tenantIdForIndexCheck))))
        {
            var columnList = string.Join(", ", index.Columns.Select(c => $"\"{c}\""));
            sb.AppendLine($"                b.HasIndex(new[] {{ {columnList} }})");
            sb.AppendLine($"                    .HasDatabaseName(\"{index.IndexName}\")");
            if (index.IsUnique)
                sb.AppendLine($"                    .IsUnique()");
            sb.AppendLine($"                    .HasFilter(null);");
        }

        sb.AppendLine("            });");
        sb.AppendLine($"            #pragma warning restore 219");

        return sb.ToString();
    }

    /// <summary>
    /// Extracts the migration ID without order suffix for use in [Migration] attribute.
    /// Format: "20261224120000_0_AddProduct" → "20261224120000"
    /// </summary>
    /// <param name="migrationId">The full migration ID with order suffix.</param>
    /// <returns>The migration ID suitable for [Migration] attribute.</returns>
    public static string ExtractMigrationIdForAttribute(string migrationId)
    {
        if (string.IsNullOrEmpty(migrationId))
            return migrationId;

        // Format is: timestamp_order
        // Example: "20261224120000_0" → "20261224120000"
        var parts = migrationId.Split('_');
        return parts.Length > 0 ? parts[0] : migrationId;
    }

    /// <summary>
    /// Gets the migration method name without "Add" prefix for use in class names.
    /// Format: "AddProduct" → "Product"
    /// </summary>
    /// <param name="methodName">The migration method name.</param>
    /// <returns>The class name part.</returns>
    public static string GetMigrationClassName(string methodName)
    {
        if (string.IsNullOrEmpty(methodName))
            return methodName;

        return methodName.StartsWith("Add") ? methodName[3..] : methodName;
    }

    /// <summary>
    /// Converts snake_case to PascalCase for C# identifiers.
    /// </summary>
    private static string ToPascalCase(string snakeCase)
    {
        if (string.IsNullOrEmpty(snakeCase))
            return snakeCase;

        return string.Concat(snakeCase.Split('_').Select(word =>
            char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant()));
    }

    /// <summary>
    /// Converts PascalCase to camelCase.
    /// </summary>
    private static string ToCamelCase(string pascalCase)
    {
        if (string.IsNullOrEmpty(pascalCase))
            return pascalCase;

        return char.ToLowerInvariant(pascalCase[0]) + pascalCase[1..];
    }
}
