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
using Pervaxis.Forge.Engine.Manifest;

namespace Pervaxis.Forge.Engine.Generation;

/// <summary>
/// Builds GeneratedDomainModule metadata from DomainModuleSpec specifications.
/// Transforms validated domain module specifications into migration-ready metadata.
/// Handles tenant isolation, audit fields, type mapping, and deterministic IDs.
/// </summary>
public static class DomainModuleMetadataBuilder
{
    /// <summary>
    /// Builds migration-ready metadata for all domain modules in a manifest.
    /// </summary>
    /// <param name="manifest">The ForgeManifest containing domain module specifications.</param>
    /// <param name="baseNamespace">Base namespace for entity classes (e.g. "Pervaxis.Fiat.BillingService").</param>
    /// <param name="migrationTimestamp">Timestamp for deterministic migration ID (yyyyMMddHHmmss). If null, uses now.</param>
    /// <returns>List of generated domain modules, ordered by Order field for deterministic migration sequencing.</returns>
    public static IReadOnlyList<GeneratedDomainModule> BuildAll(
        ForgeManifest manifest,
        string baseNamespace,
        string? migrationTimestamp = null)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseNamespace);

        // Use provided timestamp or generate from now
        migrationTimestamp ??= DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        var modules = new List<GeneratedDomainModule>();

        // TODO: DomainModules not yet added to ForgeManifest. This feature is deferred.
        // Build metadata for each domain module, ordered by Order
        // foreach (var spec in manifest.DomainModules.OrderBy(m => m.Order))
        // {
        //     var module = BuildSingle(spec, baseNamespace, migrationTimestamp, orderSuffix: modules.Count);
        //     modules.Add(module);
        // }

        return modules.AsReadOnly();
    }

    /// <summary>
    /// Builds migration-ready metadata for a single domain module specification.
    /// </summary>
    /// <param name="spec">The DomainModuleSpec to build from.</param>
    /// <param name="baseNamespace">Base namespace for the entity class.</param>
    /// <param name="migrationTimestamp">Timestamp base for migration ID (yyyyMMddHHmmss).</param>
    /// <param name="orderSuffix">Suffix to append to migration ID for deterministic ordering (0, 1, 2, ...).</param>
    /// <returns>GeneratedDomainModule with all metadata populated.</returns>
    public static GeneratedDomainModule BuildSingle(
        DomainModuleSpec spec,
        string baseNamespace,
        string migrationTimestamp,
        int orderSuffix = 0)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseNamespace);
        ArgumentException.ThrowIfNullOrWhiteSpace(migrationTimestamp);

        // Table name: PluralName → snake_case
        var tableName = CSharpToPostgreSqlTypeMapper.ToSnakeCase(spec.PluralName);

        // Deterministic migration ID: timestamp + order suffix
        // Format: "20261224120000_0_AddProduct"
        var migrationId = $"{migrationTimestamp}_{orderSuffix}";
        var migrationMethodName = $"Add{spec.Name}";

        // Build fields: user fields + system audit fields
        var fields = BuildFields(spec);

        // Build indexes
        var indexes = BuildIndexes(spec, tableName);

        // Full class name
        var fullClassName = $"{baseNamespace}.Models.{spec.Name}";

        return new GeneratedDomainModule
        {
            Name = spec.Name,
            PluralName = spec.PluralName,
            TableName = tableName,
            Order = spec.Order,
            MigrationId = migrationId,
            MigrationMethodName = migrationMethodName,
            Description = spec.Description,
            Fields = fields,
            Indexes = indexes,
            FullClassName = fullClassName,
        };
    }

    /// <summary>
    /// Builds the field list including user-defined fields and system audit fields.
    /// </summary>
    private static IReadOnlyList<GeneratedField> BuildFields(DomainModuleSpec spec)
    {
        var fields = new List<GeneratedField>();

        // Add Id field (always present, tenant-scoped via TenantEntity<Guid>)
        fields.Add(new GeneratedField
        {
            Name = "Id",
            CSharpType = "Guid",
            PostgreSqlType = "uuid",
            ColumnName = "id",
            Required = true,
            HasDatabaseDefault = true,
            DatabaseDefaultValueSql = "gen_random_uuid()",
            IsSystemField = true,
        });

        // Add TenantId field (implicit in TenantEntity<Guid>, but we track it for completeness)
        fields.Add(new GeneratedField
        {
            Name = "TenantId",
            CSharpType = "Guid",
            PostgreSqlType = "uuid",
            ColumnName = "tenant_id",
            Required = true,
            IsSystemField = true,
        });

        // Add user-defined fields
        foreach (var fieldSpec in spec.Fields)
        {
            var postgresType = CSharpToPostgreSqlTypeMapper.MapToDatabaseType(
                fieldSpec.CSharpType,
                fieldSpec.MaxLength,
                fieldSpec.Precision,
                fieldSpec.Scale);

            var columnName = CSharpToPostgreSqlTypeMapper.PropertyNameToColumnName(fieldSpec.Name);

            fields.Add(new GeneratedField
            {
                Name = fieldSpec.Name,
                CSharpType = fieldSpec.CSharpType,
                PostgreSqlType = postgresType,
                ColumnName = columnName,
                Required = fieldSpec.Required,
                MaxLength = fieldSpec.MaxLength,
                Precision = fieldSpec.Precision,
                Scale = fieldSpec.Scale,
                Default = fieldSpec.Default,
                HasDatabaseDefault = !string.IsNullOrWhiteSpace(fieldSpec.Default) && IsDefaultValueSql(fieldSpec.Default),
                DatabaseDefaultValueSql = IsDefaultValueSql(fieldSpec.Default) ? fieldSpec.Default : null,
                IsSystemField = false,
            });
        }

        // Add audit fields: CreatedAt, UpdatedAt, DeletedAt (soft delete)
        fields.Add(new GeneratedField
        {
            Name = "CreatedAt",
            CSharpType = "DateTime",
            PostgreSqlType = "timestamp with time zone",
            ColumnName = "created_at",
            Required = true,
            HasDatabaseDefault = true,
            DatabaseDefaultValueSql = "NOW()",
            IsSystemField = true,
        });

        fields.Add(new GeneratedField
        {
            Name = "UpdatedAt",
            CSharpType = "DateTime",
            PostgreSqlType = "timestamp with time zone",
            ColumnName = "updated_at",
            Required = true,
            HasDatabaseDefault = true,
            DatabaseDefaultValueSql = "NOW()",
            IsSystemField = true,
        });

        fields.Add(new GeneratedField
        {
            Name = "DeletedAt",
            CSharpType = "DateTime",
            PostgreSqlType = "timestamp with time zone",
            ColumnName = "deleted_at",
            Required = false,
            IsSystemField = true,
        });

        return fields.AsReadOnly();
    }

    /// <summary>
    /// Builds the index list from the spec's indexes, adding default primary and tenant indexes.
    /// </summary>
    private static IReadOnlyList<GeneratedIndex> BuildIndexes(DomainModuleSpec spec, string tableName)
    {
        var indexes = new List<GeneratedIndex>();

        // Primary key: (TenantId, Id) - composite tenant-scoped primary key
        var pkIndexName = $"pk_{tableName}_tenant_id";
        indexes.Add(new GeneratedIndex
        {
            Columns = new[] { "tenant_id", "id" }.ToList().AsReadOnly(),
            IsUnique = true,
            IndexName = pkIndexName,
        });

        // Add user-defined indexes
        foreach (var indexSpec in spec.Indexes)
        {
            var columnNames = indexSpec.Columns
                .Select(col => CSharpToPostgreSqlTypeMapper.PropertyNameToColumnName(col))
                .ToList();

            var indexName = indexSpec.IsUnique
                ? $"idx_{tableName}_{string.Join("_", columnNames)}_unique"
                : $"idx_{tableName}_{string.Join("_", columnNames)}";

            indexes.Add(new GeneratedIndex
            {
                Columns = columnNames.AsReadOnly(),
                IsUnique = indexSpec.IsUnique,
                IndexName = indexName,
            });
        }

        // Add soft-delete index: (TenantId, DeletedAt)
        var softDeleteIndexName = $"idx_{tableName}_tenant_deleted_at";
        indexes.Add(new GeneratedIndex
        {
            Columns = new[] { "tenant_id", "deleted_at" }.ToList().AsReadOnly(),
            IsUnique = false,
            IndexName = softDeleteIndexName,
        });

        return indexes.AsReadOnly();
    }

    /// <summary>
    /// Checks if a default value string looks like a SQL expression (not a literal).
    /// SQL expressions include function calls like "NOW()", "gen_random_uuid()", etc.
    /// Literals are wrapped in quotes like "'active'" or just numbers like "0".
    /// </summary>
    private static bool IsDefaultValueSql(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        // SQL expressions contain parentheses or are uppercase functions
        return value.Contains("(") || value.Contains(")") || value.Any(char.IsUpper);
    }

    /// <summary>
    /// Gets the full namespace for domain module models.
    /// Example: "Pervaxis.Fiat.BillingService" → "Pervaxis.Fiat.BillingService.Models"
    /// </summary>
    public static string GetModelsNamespace(string baseNamespace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseNamespace);
        return $"{baseNamespace}.Models";
    }

    /// <summary>
    /// Gets the full namespace for EF Core entity configurations.
    /// Example: "Pervaxis.Fiat.BillingService" → "Pervaxis.Fiat.BillingService.Data.Configuration"
    /// </summary>
    public static string GetConfigurationNamespace(string baseNamespace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseNamespace);
        return $"{baseNamespace}.Data.Configuration";
    }
}
