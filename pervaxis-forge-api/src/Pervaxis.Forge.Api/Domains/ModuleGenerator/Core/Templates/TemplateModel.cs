// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

/// <summary>
/// Model bound to the Liquid templates. Scriban renames members to snake_case, so
/// <c>ModuleNamePlural</c> is <c>module_name_plural</c> in a template.
/// </summary>
public sealed record TemplateModel
{
    /// <summary>Module name, singular PascalCase (for example "Invoice").</summary>
    public required string ModuleName { get; init; }

    /// <summary>Module name, plural PascalCase (for example "Invoices").</summary>
    public required string ModuleNamePlural { get; init; }

    /// <summary>Singular kebab-case, used for UI file and folder names (for example "workspace-task").</summary>
    public required string ModuleNameKebab { get; init; }

    /// <summary>Plural kebab-case, used for the domain folder and the API route.</summary>
    public required string ModuleNamePluralKebab { get; init; }

    /// <summary>Plural snake_case, used as the database table name (for example "workspace_tasks").</summary>
    public required string TableName { get; init; }

    /// <summary>camelCase singular, used for variable names in generated UI code.</summary>
    public required string ModuleNameCamel { get; init; }

    /// <summary>C# namespace for the generated module. The last segment is the plural, so it never equals the entity type name.</summary>
    public required string Namespace { get; init; }

    public required string ApiVersion { get; init; }

    /// <summary>User-defined fields only. Id, status, timestamps and version are added by the templates.</summary>
    public required IReadOnlyList<TemplateField> Fields { get; init; }

    /// <summary>String fields the list search filters on.</summary>
    public required IReadOnlyList<TemplateField> SearchFields { get; init; }

    /// <summary>Fields shown as list columns.</summary>
    public required IReadOnlyList<TemplateField> ListFields { get; init; }

    /// <summary>Fields shown in the create and edit form.</summary>
    public required IReadOnlyList<TemplateField> FormFields { get; init; }

    /// <summary>Fields written by the create and update requests (everything except read-only fields).</summary>
    public required IReadOnlyList<TemplateField> WriteFields { get; init; }

    public required bool IncludeStatus { get; init; }

    /// <summary>True when any writable field is a date-time, so the service needs the UTC helper.</summary>
    public bool HasDateTime { get; init; }

    /// <summary>True when any writable field is an optional string, so the service needs the normalize helper.</summary>
    public bool HasOptionalString { get; init; }

    /// <summary>True when a list column is a date, so the list page needs the date pipe.</summary>
    public bool HasDateColumn { get; init; }

    public int PageSize { get; init; } = 20;

    public string? Description { get; init; }

    public required string Timestamp { get; init; }

    public string? Vertical { get; init; }
}

/// <summary>One user-defined entity field, with the type mappings the templates need.</summary>
public sealed record TemplateField
{
    /// <summary>PascalCase property name (C#).</summary>
    public required string Name { get; init; }

    /// <summary>camelCase property name (JSON, TypeScript).</summary>
    public required string NameCamel { get; init; }

    /// <summary>snake_case database column name.</summary>
    public required string ColumnName { get; init; }

    /// <summary>Human label for UI headings and form labels.</summary>
    public required string Label { get; init; }

    /// <summary>C# type without nullability, for example "decimal".</summary>
    public required string CsType { get; init; }

    /// <summary>C# type including "?" when the field is optional, for example "decimal?".</summary>
    public required string CsDeclaredType { get; init; }

    public required string TsType { get; init; }

    /// <summary>TypeScript type including "| null" when the field is optional.</summary>
    public required string TsDeclaredType { get; init; }

    /// <summary>PostgreSQL column type, for example "varchar(150)".</summary>
    public required string SqlType { get; init; }

    public bool IsRequired { get; init; }

    public bool IsString { get; init; }

    public bool IsNumeric { get; init; }

    public bool IsBool { get; init; }

    public bool IsDate { get; init; }

    /// <summary>True for a date without a time part.</summary>
    public bool IsDateOnly { get; init; }

    /// <summary>True for a date with a time part.</summary>
    public bool IsDateTime { get; init; }

    public bool IsEnum { get; init; }

    /// <summary>Length limit for string columns and validators.</summary>
    public int? MaxLength { get; init; }

    public decimal? MinValue { get; init; }

    public decimal? MaxValue { get; init; }

    public string? MinLiteral { get; init; }

    public string? MaxLiteral { get; init; }

    public bool HasRules { get; init; }

    /// <summary>Plain invariant-culture number for TypeScript, for example "0.01". Null when there is no minimum.</summary>
    public string? MinText { get; init; }

    public string? MaxText { get; init; }

    public string? Description { get; init; }

    public bool IncludeInList { get; init; } = true;

    public bool IncludeInForm { get; init; } = true;

    public bool IsReadOnly { get; init; }

    /// <summary>For enum fields: the allowed values.</summary>
    public IReadOnlyList<string> EnumValues { get; init; } = [];

    /// <summary>C# expression that turns the request value into the value stored, for example "request.Name.Trim()".</summary>
    public string RequestExpr { get; init; } = string.Empty;

    /// <summary>TypeScript check of the raw API value, for example "typeof value['name'] === 'string'".</summary>
    public string TsCheck { get; init; } = string.Empty;

    /// <summary>TypeScript Angular Forms control declaration.</summary>
    public string TsFormControl { get; init; } = string.Empty;

    /// <summary>TypeScript expression that fills the form control from the edited record.</summary>
    public string TsFormInitial { get; init; } = string.Empty;

    /// <summary>TypeScript expression that turns the form value into the draft value.</summary>
    public string TsSubmitExpr { get; init; } = string.Empty;

    /// <summary>Angular expression shown in a list cell (variable "item").</summary>
    public string CellExpr { get; init; } = string.Empty;

    /// <summary>TypeScript literal used as a sample value in generated specs.</summary>
    public string TsSample { get; init; } = string.Empty;
}
