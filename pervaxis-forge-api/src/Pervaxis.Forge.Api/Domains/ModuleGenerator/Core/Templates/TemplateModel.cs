// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

/// <summary>
/// Model passed to Scriban templates for code generation.
/// Contains all metadata needed to render BFF and UI module code.
/// </summary>
public sealed record TemplateModel
{
    /// <summary>
    /// Module name (singular, PascalCase). Used for class names.
    /// Example: "Invoice", "Customer", "WorkspaceTask"
    /// </summary>
    public required string ModuleName { get; init; }

    /// <summary>
    /// Module name plural (derived). Used for URLs and collections.
    /// Example: "Invoices", "Customers", "WorkspaceTasks"
    /// </summary>
    public required string ModuleNamePlural { get; init; }

    /// <summary>
    /// Module name in kebab-case (lowercase, hyphens). Used for folder names and URLs.
    /// Example: "invoices", "customers", "workspace-tasks"
    /// </summary>
    public required string ModuleNameKebab { get; init; }

    /// <summary>
    /// Module name in kebab-case plural.
    /// Example: "invoices", "customers"
    /// </summary>
    public required string ModuleNamePluralKebab { get; init; }

    /// <summary>
    /// Namespace for C# code.
    /// Example: "Perpaxis.Forge.Reference.Domains.Invoice"
    /// </summary>
    public required string Namespace { get; init; }

    /// <summary>
    /// API version (default: "v1").
    /// Example: "v1", "v2"
    /// </summary>
    public required string ApiVersion { get; init; }

    /// <summary>
    /// Entity fields (properties).
    /// </summary>
    public required IEnumerable<TemplateField> Fields { get; init; }

    /// <summary>
    /// Whether to include status enum field.
    /// </summary>
    public required bool IncludeStatus { get; init; }

    /// <summary>
    /// Status enum values (if IncludeStatus is true).
    /// </summary>
    public IEnumerable<string> StatusValues { get; init; } = new[] { "Active", "Inactive", "Pending" };

    /// <summary>
    /// Default pagination page size.
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// Module description.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Generated timestamp.
    /// </summary>
    public DateTime GeneratedAt { get; init; }

    /// <summary>
    /// Vertical/environment identifier.
    /// </summary>
    public string? Vertical { get; init; }
}

/// <summary>
/// Individual field in template model.
/// Corresponds to entity property.
/// </summary>
public sealed record TemplateField
{
    /// <summary>
    /// Field name (PascalCase for C#, camelCase for TypeScript).
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Field name in camelCase (for TypeScript).
    /// </summary>
    public required string NameCamel { get; init; }

    /// <summary>
    /// C# type (string, int, decimal, bool, DateTime, etc.).
    /// </summary>
    public required string CSharpType { get; init; }

    /// <summary>
    /// TypeScript type (string, number, boolean, Date, etc.).
    /// </summary>
    public required string TypeScriptType { get; init; }

    /// <summary>
    /// Whether field is required (mandatory).
    /// </summary>
    public bool IsRequired { get; init; }

    /// <summary>
    /// Whether field is read-only (auto-generated).
    /// </summary>
    public bool IsReadOnly { get; init; }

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
    /// Display label (for UI).
    /// </summary>
    public string? DisplayLabel { get; init; }

    /// <summary>
    /// Field description.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Whether to include in list view.
    /// </summary>
    public bool IncludeInList { get; init; } = true;

    /// <summary>
    /// Whether to include in forms.
    /// </summary>
    public bool IncludeInForm { get; init; } = true;

    /// <summary>
    /// For enum fields: comma-separated values.
    /// </summary>
    public string? EnumValues { get; init; }

    /// <summary>
    /// Whether this is an enum field.
    /// </summary>
    public bool IsEnum { get; init; }
}
