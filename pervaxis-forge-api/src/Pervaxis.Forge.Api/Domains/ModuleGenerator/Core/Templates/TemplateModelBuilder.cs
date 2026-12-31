// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.Text;
using System.Text.RegularExpressions;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

/// <summary>Builds the <see cref="TemplateModel"/> for a generation request. Both the BFF and UI generators use it, so their outputs agree.</summary>
public sealed partial class TemplateModelBuilder
{
    // Names become C# identifiers and file paths, so only a safe subset is accepted.
    [GeneratedRegex("^[A-Za-z][A-Za-z0-9]*$")]
    private static partial Regex IdentifierPattern();

    public TemplateModel Build(GenerateModuleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateRequest(request);
        var moduleName = request.ModuleName;
        if (!IdentifierPattern().IsMatch(moduleName))
        {
            throw new ArgumentException("ModuleName must start with a letter and contain only letters and digits.", nameof(request));
        }

        var plural = ToPluralEnglish(moduleName);
        var fields = request.Fields.Select(BuildField).ToList();
        var duplicate = fields.GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new ArgumentException($"Field '{duplicate.Key}' is defined more than once.", nameof(request));
        }

        var reserved = fields.FirstOrDefault(f => ReservedNames.Contains(f.Name));
        if (reserved is not null)
        {
            throw new ArgumentException($"Field name '{reserved.Name}' is reserved; it is added automatically.", nameof(request));
        }

        return new TemplateModel
        {
            ModuleName = moduleName,
            ModuleNamePlural = plural,
            ModuleNameKebab = ToKebabCase(moduleName),
            ModuleNamePluralKebab = ToKebabCase(plural),
            TableName = ToSnakeCase(plural),
            ModuleNameCamel = ToCamelCase(moduleName),
            Namespace = BuildNamespace(request.Vertical, plural),
            ApiVersion = request.ApiVersion,
            Fields = fields,
            SearchFields = fields.Where(f => f.IsString && f.IncludeInList).ToList(),
            ListFields = fields.Where(f => f.IncludeInList).ToList(),
            FormFields = fields.Where(f => f.IncludeInForm && !f.IsReadOnly).ToList(),
            IncludeStatus = request.IncludeStatus,
            PageSize = request.PageSize,
            Description = SafeText(request.Description) is { Length: > 0 } moduleDescription ? moduleDescription : null,
            Timestamp = DateTime.UtcNow.ToString("O"),
            Vertical = SafeText(request.Vertical),
        };
    }

    private static void ValidateRequest(GenerateModuleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ModuleName))
        {
            throw new ArgumentException("ModuleName is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.Vertical))
        {
            throw new ArgumentException("Vertical is required.", nameof(request));
        }

        if (request.Fields is null || !request.Fields.Any())
        {
            throw new ArgumentException("At least one field is required.", nameof(request));
        }

        if (request.PageSize is < 1 or > 100)
        {
            throw new ArgumentException("PageSize must be between 1 and 100.", nameof(request));
        }

        if (!ApiVersionPattern().IsMatch(request.ApiVersion))
        {
            throw new ArgumentException("ApiVersion must look like 'v1'.", nameof(request));
        }
    }

    [GeneratedRegex("^v[0-9]{1,3}$")]
    private static partial Regex ApiVersionPattern();

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Status", "CreatedAt", "UpdatedAt", "Version",
    };

    private static TemplateField BuildField(ModuleField field)
    {
        if (!IdentifierPattern().IsMatch(field.Name))
        {
            throw new ArgumentException($"Field name '{field.Name}' must start with a letter and contain only letters and digits.");
        }

        var type = field.Type.ToLowerInvariant();
        var name = ToPascalCase(field.Name);
        var csType = type switch
        {
            "int" or "integer" => "int",
            "decimal" => "decimal",
            "bool" or "boolean" => "bool",
            "date" or "datetime" => "DateTime",
            _ => "string",
        };
        var tsType = type switch
        {
            "int" or "integer" or "decimal" => "number",
            "bool" or "boolean" => "boolean",
            _ => "string",
        };
        var isString = csType == "string";
        int? maxLength = isString ? field.MaxLength ?? 255 : null;
        var sqlType = type switch
        {
            "int" or "integer" => "integer",
            "decimal" => "numeric(18,2)",
            "bool" or "boolean" => "boolean",
            "date" => "date",
            "datetime" => "timestamp with time zone",
            "enum" => "varchar(50)",
            _ => $"varchar({maxLength})",
        };
        var enumValues = type == "enum" && !string.IsNullOrWhiteSpace(field.EnumValues)
            ? field.EnumValues.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(v => SafeText(v)).Where(v => v.Length > 0).Distinct().ToList()
            : [];

        var isNumeric = csType is "int" or "decimal";
        var minText = isNumeric ? NumberText(csType, field.MinValue, roundUp: true) : null;
        var maxText = isNumeric ? NumberText(csType, field.MaxValue, roundUp: false) : null;
        var minLiteral = minText is not null && csType == "decimal" ? minText + "m" : minText;
        var maxLiteral = maxText is not null && csType == "decimal" ? maxText + "m" : maxText;
        var isEnum = type == "enum" && enumValues.Count > 0;

        return new TemplateField
        {
            Name = name,
            NameCamel = ToCamelCase(name),
            ColumnName = ToSnakeCase(name),
            Label = SafeText(field.DisplayLabel) is { Length: > 0 } label ? label : ToLabel(name),
            CsType = csType,
            CsDeclaredType = field.IsRequired ? csType : csType + "?",
            TsType = tsType,
            TsDeclaredType = field.IsRequired ? tsType : tsType + " | null",
            SqlType = sqlType,
            IsRequired = field.IsRequired,
            IsString = isString,
            IsNumeric = isNumeric,
            IsBool = csType == "bool",
            IsDate = csType == "DateTime",
            IsDateOnly = type == "date",
            IsEnum = isEnum,
            MaxLength = maxLength,
            MinValue = field.MinValue,
            MaxValue = field.MaxValue,
            MinLiteral = minLiteral,
            MinText = minText,
            MaxText = maxText,
            MaxLiteral = maxLiteral,
            HasRules = isString || minLiteral is not null || maxLiteral is not null,
            Description = SafeText(field.Description) is { Length: > 0 } description ? description : null,
            IncludeInList = field.IncludeInList,
            IncludeInForm = field.IncludeInForm,
            IsReadOnly = field.IsReadOnly,
            EnumValues = enumValues,
        };
    }

    /// <summary>
    /// "fiat-punto" becomes "FiatPunto". The vertical is user input that ends up in a namespace, so anything that is not a letter or digit is dropped.
    /// </summary>
    private static string BuildNamespace(string vertical, string pluralModule)
    {
        var segment = new StringBuilder();
        foreach (var part in vertical.Split(['-', '_', ' ', '.'], StringSplitOptions.RemoveEmptyEntries))
        {
            var clean = new string(part.Where(char.IsLetterOrDigit).ToArray());
            if (clean.Length > 0)
            {
                segment.Append(char.ToUpperInvariant(clean[0])).Append(clean[1..]);
            }
        }

        if (segment.Length == 0 || char.IsDigit(segment[0]))
        {
            segment.Insert(0, 'V');
        }

        return $"Pervaxis.{segment}.Domains.{pluralModule}";
    }

    private static string ToPluralEnglish(string singular) =>
        singular.EndsWith('y') && singular.Length > 1 && !"aeiou".Contains(char.ToLowerInvariant(singular[^2]))
            ? singular[..^1] + "ies"
            : singular.EndsWith('s') || singular.EndsWith("x") || singular.EndsWith("ch") || singular.EndsWith("sh")
                ? singular + "es"
                : singular + "s";

    private static string ToKebabCase(string pascal) => ToSeparated(pascal, '-');

    private static string ToSnakeCase(string pascal) => ToSeparated(pascal, '_');

    private static string ToSeparated(string pascal, char separator)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < pascal.Length; i++)
        {
            if (char.IsUpper(pascal[i]) && i > 0)
            {
                sb.Append(separator);
            }

            sb.Append(char.ToLowerInvariant(pascal[i]));
        }

        return sb.ToString();
    }

    /// <summary>
    /// User text ends up in comments, string literals and markdown of generated code, so only a plain subset is kept.
    /// </summary>
    private static string SafeText(string? value) =>
        value is null ? string.Empty : Regex.Replace(Regex.Replace(value, @"[^\p{L}\p{N} \-_.,()]", " "), @"\s+", " ").Trim();

    private static string? NumberText(string csType, decimal? value, bool roundUp)
    {
        if (value is null)
        {
            return null;
        }

        return csType == "int"
            ? ((int)(roundUp ? Math.Ceiling(value.Value) : Math.Floor(value.Value))).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
    private static string ToPascalCase(string value) => char.ToUpperInvariant(value[0]) + value[1..];

    private static string ToCamelCase(string value) => char.ToLowerInvariant(value[0]) + value[1..];

    /// <summary>"InvoiceNumber" becomes "Invoice Number".</summary>
    private static string ToLabel(string pascal) => Regex.Replace(pascal, "(?<=[a-z0-9])(?=[A-Z])", " ");
}
