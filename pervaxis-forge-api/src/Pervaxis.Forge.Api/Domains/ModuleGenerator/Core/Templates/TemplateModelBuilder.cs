// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.Text;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

/// <summary>
/// Builds TemplateModel from GenerateModuleRequest.
/// Handles name transformations (PascalCase → camelCase, kebab-case, etc.).
/// </summary>
public sealed class TemplateModelBuilder
{
    public TemplateModel Build(GenerateModuleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var moduleName = request.ModuleName;
        var moduleNamePlural = ToPluralEnglish(moduleName);
        var moduleNameKebab = ToKebabCase(moduleName);
        var moduleNamePluralKebab = ToKebabCase(moduleNamePlural);
        var namespaceName = BuildNamespace(moduleName);

        // Build fields with type mappings
        var fields = request.Fields
            .Select(f => BuildTemplateField(f))
            .ToList();

        // Add status field if requested
        if (request.IncludeStatus)
        {
            fields.Add(new TemplateField
            {
                Name = "Status",
                NameCamel = "status",
                CSharpType = "string",
                TypeScriptType = "string",
                IsRequired = true,
                IsReadOnly = false,
                IsEnum = true,
                EnumValues = "Active,Inactive,Pending",
                DisplayLabel = "Status",
                Description = "Current status",
                IncludeInList = true,
                IncludeInForm = true,
                MaxLength = null,
                MinValue = null,
                MaxValue = null
            });
        }

        return new TemplateModel
        {
            ModuleName = moduleName,
            ModuleNamePlural = moduleNamePlural,
            ModuleNameKebab = moduleNameKebab,
            ModuleNamePluralKebab = moduleNamePluralKebab,
            Namespace = namespaceName,
            ApiVersion = request.ApiVersion,
            Fields = fields,
            IncludeStatus = request.IncludeStatus,
            StatusValues = new[] { "Active", "Inactive", "Pending" },
            PageSize = request.PageSize,
            Description = request.Description,
            GeneratedAt = DateTime.UtcNow,
            Vertical = request.Vertical
        };
    }

    private static TemplateField BuildTemplateField(ModuleField field)
    {
        var csharpType = MapTypeToCSharp(field.Type);
        var typeScriptType = MapTypeToTypeScript(field.Type);

        return new TemplateField
        {
            Name = field.Name,
            NameCamel = ToCamelCase(field.Name),
            CSharpType = csharpType,
            TypeScriptType = typeScriptType,
            IsRequired = field.IsRequired,
            IsReadOnly = field.IsReadOnly,
            MaxLength = field.MaxLength,
            MinValue = field.MinValue,
            MaxValue = field.MaxValue,
            DisplayLabel = field.DisplayLabel ?? field.Name,
            Description = field.Description,
            IncludeInList = field.IncludeInList,
            IncludeInForm = field.IncludeInForm,
            EnumValues = field.EnumValues,
            IsEnum = field.Type.Equals("enum", StringComparison.OrdinalIgnoreCase)
        };
    }

    private static string MapTypeToCSharp(string fieldType)
    {
        return fieldType.ToLowerInvariant() switch
        {
            "string" => "string",
            "int" or "integer" => "int",
            "decimal" => "decimal",
            "bool" or "boolean" => "bool",
            "date" => "DateTime",
            "datetime" => "DateTime",
            "enum" => "string",
            _ => "string"
        };
    }

    private static string MapTypeToTypeScript(string fieldType)
    {
        return fieldType.ToLowerInvariant() switch
        {
            "string" => "string",
            "int" or "integer" => "number",
            "decimal" => "number",
            "bool" or "boolean" => "boolean",
            "date" => "Date",
            "datetime" => "Date",
            "enum" => "string",
            _ => "string"
        };
    }

    private static string ToPluralEnglish(string singular)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(singular);

        return singular.EndsWith("y", StringComparison.OrdinalIgnoreCase)
            ? singular[..^1] + "ies"
            : singular + "s";
    }

    private static string ToKebabCase(string pascalCase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pascalCase);

        var sb = new StringBuilder();
        for (int i = 0; i < pascalCase.Length; i++)
        {
            if (char.IsUpper(pascalCase[i]) && i > 0)
                sb.Append('-');
            sb.Append(char.ToLowerInvariant(pascalCase[i]));
        }
        return sb.ToString();
    }

    private static string ToCamelCase(string pascalCase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pascalCase);

        if (pascalCase.Length == 0)
            return pascalCase;

        return char.ToLowerInvariant(pascalCase[0]) + pascalCase[1..];
    }

    private static string BuildNamespace(string moduleName)
    {
        return $"Perpaxis.Forge.Reference.Domains.{moduleName}";
    }
}
