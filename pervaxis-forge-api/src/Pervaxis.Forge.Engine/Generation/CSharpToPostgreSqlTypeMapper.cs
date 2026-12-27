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
/// Maps C# types to PostgreSQL column type definitions.
/// Handles nullable types, string lengths, and decimal precision.
/// </summary>
public static class CSharpToPostgreSqlTypeMapper
{
    /// <summary>
    /// Maps a C# type name to a PostgreSQL column type definition.
    /// </summary>
    /// <param name="csharpType">C# type name (e.g. "string", "int", "DateTime", "decimal")</param>
    /// <param name="maxLength">For strings: maximum length. Null or ≤0 means unbounded.</param>
    /// <param name="precision">For decimals: total significant digits.</param>
    /// <param name="scale">For decimals: digits after decimal point.</param>
    /// <returns>PostgreSQL type definition (e.g. "character varying(255)", "integer", "numeric(18,2)").</returns>
    /// <exception cref="ArgumentException">Thrown if the C# type is not supported.</exception>
    public static string MapToDatabaseType(string csharpType, int? maxLength = null, int? precision = null, int? scale = null)
    {
        if (string.IsNullOrWhiteSpace(csharpType))
            throw new ArgumentException("C# type name cannot be null or empty.", nameof(csharpType));

        return csharpType switch
        {
            // String: use character varying (varchar) with optional maxLength
            "string" => maxLength.HasValue && maxLength > 0
                ? $"character varying({maxLength})"
                : "text",

            // Integer types
            "int" => "integer",
            "long" => "bigint",

            // Boolean
            "bool" => "boolean",

            // Decimal: use numeric with Precision, Scale
            "decimal" => (precision.HasValue && scale.HasValue)
                ? $"numeric({precision},{scale})"
                : "numeric(18,2)", // default to 18,2 if not specified

            // Guid: use uuid
            "Guid" => "uuid",

            // DateTime: use timestamp with time zone
            "DateTime" => "timestamp with time zone",

            // DateTimeOffset: use timestamp with time zone (offset is preserved by EF)
            "DateTimeOffset" => "timestamp with time zone",

            // byte[]: use bytea
            "byte[]" => "bytea",

            _ => throw new ArgumentException($"C# type '{csharpType}' is not supported for domain module fields.", nameof(csharpType))
        };
    }

    /// <summary>
    /// Gets the EF Core type declaration for use in migration's column definition.
    /// Example: table.Column&lt;string&gt;(type: "character varying(255)", ...)
    /// </summary>
    /// <param name="csharpType">C# type name</param>
    /// <returns>The generic type parameter for table.Column&lt;T&gt;(...)</returns>
    public static string GetEfCoreColumnType(string csharpType) => csharpType switch
    {
        "string" => "string",
        "int" => "int",
        "long" => "long",
        "decimal" => "decimal",
        "bool" => "bool",
        "Guid" => "Guid",
        "DateTime" => "DateTime",
        "DateTimeOffset" => "DateTimeOffset",
        "byte[]" => "byte[]",
        _ => throw new ArgumentException($"C# type '{csharpType}' is not supported.", nameof(csharpType))
    };

    /// <summary>
    /// Gets the database default value SQL for common patterns.
    /// Returns null if no standard default applies.
    /// </summary>
    /// <param name="csharpType">The C# type</param>
    /// <param name="isIdField">Whether this is an Id field (primary key)</param>
    /// <returns>Default value SQL (e.g. "gen_random_uuid()", "NOW()") or null.</returns>
    public static string? GetStandardDatabaseDefault(string csharpType, bool isIdField = false)
    {
        // Primary keys of type Guid get UUID generation
        if (isIdField && csharpType == "Guid")
            return "gen_random_uuid()";

        // DateTime/DateTimeOffset fields (except those with custom defaults) get NOW()
        // Note: Caller should decide if this applies (e.g., skip if explicit default provided)
        if (csharpType is "DateTime" or "DateTimeOffset")
            return null; // Callers decide per-field

        return null;
    }

    /// <summary>
    /// Gets the system audit fields that should always be added to domain module entities.
    /// These are: CreatedAt, UpdatedAt, DeletedAt (for soft delete), TenantId (tenant-scoped).
    /// </summary>
    /// <returns>List of system field definitions.</returns>
    public static IReadOnlyList<(string Name, string CSharpType, string PostgreSqlType, bool Required, string? DbDefault)> GetSystemAuditFields()
    {
        return new[]
        {
            ("CreatedAt", "DateTime", "timestamp with time zone", true, "NOW()"),
            ("UpdatedAt", "DateTime", "timestamp with time zone", true, "NOW()"),
            ("DeletedAt", "DateTime", "timestamp with time zone", false, null),
            ("TenantId", "Guid", "uuid", true, null), // Assigned by DbContext, not generated
        };
    }

    /// <summary>
    /// Checks if a C# type name represents a nullable reference type.
    /// For value types, check with the caller's logic.
    /// </summary>
    /// <param name="csharpType">The type name</param>
    /// <returns>True if the type is typically a reference type (string, byte[]).</returns>
    public static bool IsReferenceType(string csharpType) => csharpType is "string" or "byte[]";

    /// <summary>
    /// Converts a PascalCase property name to snake_case column name.
    /// Example: "ProductName" → "product_name", "Id" → "id"
    /// </summary>
    /// <param name="propertyName">PascalCase property name</param>
    /// <returns>snake_case column name</returns>
    public static string PropertyNameToColumnName(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return propertyName;

        var chars = new List<char>();
        for (int i = 0; i < propertyName.Length; i++)
        {
            if (i > 0 && char.IsUpper(propertyName[i]))
                chars.Add('_');
            chars.Add(char.ToLowerInvariant(propertyName[i]));
        }
        return string.Concat(chars);
    }

    /// <summary>
    /// Converts a PascalCase name to snake_case.
    /// Example: "Products" → "products", "ProductCatalog" → "product_catalog"
    /// </summary>
    /// <param name="name">PascalCase or CamelCase name</param>
    /// <returns>snake_case version</returns>
    public static string ToSnakeCase(string name)
    {
        return PropertyNameToColumnName(name);
    }
}
