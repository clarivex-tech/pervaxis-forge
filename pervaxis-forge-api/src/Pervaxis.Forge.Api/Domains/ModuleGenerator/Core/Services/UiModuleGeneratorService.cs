// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.Collections.Generic;
using System.IO.Compression;
using System.Text;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>
/// Implementation of IUiModuleGeneratorService.
/// Generates UI module code using Scriban templates + package as ZIP.
/// Requires API contract from BFF generation for alignment.
/// </summary>
public sealed class UiModuleGeneratorService : IUiModuleGeneratorService
{
    public async Task<byte[]> GenerateUiModuleAsync(
        string moduleName,
        string vertical,
        IEnumerable<ModuleField> fields,
        ApiContract contract,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName, nameof(moduleName));
        ArgumentException.ThrowIfNullOrWhiteSpace(vertical, nameof(vertical));
        ArgumentNullException.ThrowIfNull(fields, nameof(fields));
        ArgumentNullException.ThrowIfNull(contract, nameof(contract));

        // Validate contract before generating UI
        ValidateApiContract(contract);

        // Generate Angular files using Scriban templates
        var angularFiles = await GenerateAngularFilesAsync(moduleName, vertical, fields, contract, cancellationToken);

        // Create ZIP with UI files
        using var memoryStream = new MemoryStream();
        using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (fileName, content) in angularFiles)
            {
                var entryPath = $"ui/domains/{ToPluralLowerKebabCase(moduleName)}/{fileName}";
                var entry = zipArchive.CreateEntry(entryPath);
                using var stream = entry.Open();
                await stream.WriteAsync(Encoding.UTF8.GetBytes(content), cancellationToken);
            }
        }

        return memoryStream.ToArray();
    }

    public bool ValidateApiContract(ApiContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);

        if (string.IsNullOrWhiteSpace(contract.Module))
            throw new ArgumentException("Contract.Module is required.", nameof(contract.Module));

        if (contract.Endpoints == null || !contract.Endpoints.Any())
            throw new ArgumentException("Contract.Endpoints is required and must not be empty.", nameof(contract.Endpoints));

        if (contract.Dtos == null || contract.Dtos.Count == 0)
            throw new ArgumentException("Contract.Dtos is required and must not be empty.", nameof(contract.Dtos));

        if (contract.Pagination == null)
            throw new ArgumentException("Contract.Pagination is required.", nameof(contract.Pagination));

        if (contract.Errors == null || contract.Errors.Count == 0)
            throw new ArgumentException("Contract.Errors is required and must not be empty.", nameof(contract.Errors));

        return true;
    }

    private async Task<Dictionary<string, string>> GenerateAngularFilesAsync(
        string moduleName,
        string vertical,
        IEnumerable<ModuleField> fields,
        ApiContract contract,
        CancellationToken cancellationToken = default)
    {
        var files = new Dictionary<string, string>();
        var engine = new ScribanTemplateEngine();
        var entity = ToKebabCase(moduleName);

        var model = new TemplateModel
        {
            ModuleName = moduleName,
            ModuleNamePlural = ToPluralEnglish(moduleName),
            Namespace = $"app.domains.{moduleName.ToLowerInvariant()}",
            ApiVersion = ApiVersionFrom(contract),
            PageSize = contract.Pagination.DefaultPageSize,
            Timestamp = DateTime.UtcNow.ToString("O"),
            Fields = fields.ToList(),
            IncludeStatus = true,
        };

        const string prefix = "Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.";
        var templates = new (string Resource, string OutputPath)[]
        {
            ($"{prefix}domain.json.cstemplate.sbn", "domain.json"),
            ($"{prefix}domain.config.json.cstemplate.sbn", "domain.config.json"),
            ($"{prefix}routes.ts.cstemplate.sbn", "routes.ts"),
            ($"{prefix}{{{{ module_name }}}}.api.ts.cstemplate.sbn", $"{entity}/api/{entity}.api.ts"),
            ($"{prefix}{{{{ module_name }}}}.model.ts.cstemplate.sbn", $"{entity}/contracts/{entity}.model.ts"),
            ($"{prefix}{{{{ module_name }}}}.state.ts.cstemplate.sbn", $"{entity}/state/{entity}.state.ts"),
            ($"{prefix}{{{{ module_name }}}}-list.component.ts.cstemplate.sbn", $"{entity}/pages/{entity}-list/{entity}-list.component.ts"),
            ($"{prefix}{{{{ module_name }}}}-status-badge.component.ts.cstemplate.sbn", $"{entity}/components/{entity}-status-badge/{entity}-status-badge.component.ts"),
        };

        foreach (var (resource, outputPath) in templates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            files[outputPath] = engine.RenderFromResource(resource, model);
        }

        await Task.CompletedTask;
        return files;
    }

    private static string ApiVersionFrom(ApiContract contract)
    {
        // Endpoint paths look like /api/v1/invoices; fall back to v1 when the path has no version segment.
        var match = System.Text.RegularExpressions.Regex.Match(contract.Endpoints.First().Path, "^/api/(v\\d+)/");
        return match.Success ? match.Groups[1].Value : "v1";
    }

    private static string ToPluralEnglish(string singular)
    {
        return singular.EndsWith("y") ? singular[..^1] + "ies" : singular + "s";
    }

    private static string ToPluralLowerKebabCase(string moduleName)
    {
        var plural = ToPluralEnglish(moduleName);
        return ToKebabCase(plural);
    }

    private static string ToKebabCase(string pascalCase)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < pascalCase.Length; i++)
        {
            if (char.IsUpper(pascalCase[i]) && i > 0)
                sb.Append('-');
            sb.Append(char.ToLowerInvariant(pascalCase[i]));
        }
        return sb.ToString();
    }
}
