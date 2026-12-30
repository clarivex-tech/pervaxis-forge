// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

namespace Perpaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

/// <summary>
/// Represents a single field definition for module generation.
/// Used to define entity fields with constraints and metadata.
/// </summary>
public record ModuleField
{
    /// <summary>
    /// Field name (singular, PascalCase for C#, camelCase for TypeScript).
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Field data type (string, int, decimal, boolean, date, datetime, enum).
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// Whether field is required (mandatory in forms and APIs).
    /// </summary>
    public bool IsRequired { get; init; }

    /// <summary>
    /// Maximum length (for string fields).
    /// </summary>
    public int? MaxLength { get; init; }

    /// <summary>
    /// Minimum value (for numeric fields).
    /// </summary>
    public decimal? MinValue { get; init; }

    /// <summary>
    /// Maximum value (for numeric fields).
    /// </summary>
    public decimal? MaxValue { get; init; }

    /// <summary>
    /// Display label (shown in UI forms).
    /// </summary>
    public string? DisplayLabel { get; init; }

    /// <summary>
    /// Field description/help text.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Whether field should appear in list view (DataTable).
    /// </summary>
    public bool IncludeInList { get; init; } = true;

    /// <summary>
    /// Whether field should appear in forms (create/edit).
    /// </summary>
    public bool IncludeInForm { get; init; } = true;

    /// <summary>
    /// For enum types: comma-separated values (e.g., "Active,Inactive,Pending").
    /// </summary>
    public string? EnumValues { get; init; }

    /// <summary>
    /// Whether this is a read-only field (auto-generated, ID, etc.).
    /// </summary>
    public bool IsReadOnly { get; init; }
}
