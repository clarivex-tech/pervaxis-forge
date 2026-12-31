// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.IO.Compression;
using System.Text;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>Renders the Angular (PrimeNG) half of a module from the Liquid templates and packages it as a ZIP.</summary>
public sealed class UiModuleGeneratorService : IUiModuleGeneratorService
{
    public async Task<byte[]> GenerateUiModuleAsync(TemplateModel model, ApiContract contract, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        ValidateApiContract(contract);

        var root = $"ui/domains/{model.ModuleNamePluralKebab}";
        var engine = new ScribanTemplateEngine();

        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (file, outputPath) in Templates(model))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var content = engine.RenderTemplate("UI", file + ".cstemplate.sbn", model);
                var entry = zip.CreateEntry($"{root}/{outputPath}");
                await using var stream = entry.Open();
                await stream.WriteAsync(Encoding.UTF8.GetBytes(content), cancellationToken);
            }
        }

        return memory.ToArray();
    }

    public bool ValidateApiContract(ApiContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);

        if (string.IsNullOrWhiteSpace(contract.Module))
        {
            throw new ArgumentException("Contract.Module is required.", nameof(contract));
        }

        if (contract.Endpoints is null || !contract.Endpoints.Any())
        {
            throw new ArgumentException("Contract.Endpoints is required and must not be empty.", nameof(contract));
        }

        if (contract.Dtos is null || contract.Dtos.Count == 0)
        {
            throw new ArgumentException("Contract.Dtos is required and must not be empty.", nameof(contract));
        }

        if (contract.Pagination is null)
        {
            throw new ArgumentException("Contract.Pagination is required.", nameof(contract));
        }

        if (contract.Errors is null || contract.Errors.Count == 0)
        {
            throw new ArgumentException("Contract.Errors is required and must not be empty.", nameof(contract));
        }

        return true;
    }

    /// <summary>The 20-file domain blueprint (18 when the module has no status field).</summary>
    private static IEnumerable<(string Template, string OutputPath)> Templates(TemplateModel m)
    {
        var k = m.ModuleNameKebab;
        var entity = $"{k}";

        yield return ("domain.json", "domain.json");
        yield return ("domain.config.json", "domain.config.json");
        yield return ("routes.ts", "routes.ts");
        yield return ("README.md", "README.md");

        yield return ("{{ module_name }}.api.ts", $"{entity}/api/{k}.api.ts");
        yield return ("{{ module_name }}.api.spec.ts", $"{entity}/api/{k}.api.spec.ts");

        yield return ("{{ module_name }}-form.component.ts", $"{entity}/components/{k}-form/{k}-form.component.ts");
        yield return ("{{ module_name }}-form.component.html", $"{entity}/components/{k}-form/{k}-form.component.html");
        yield return ("{{ module_name }}-form.component.scss", $"{entity}/components/{k}-form/{k}-form.component.scss");
        yield return ("{{ module_name }}-form.component.spec.ts", $"{entity}/components/{k}-form/{k}-form.component.spec.ts");

        if (m.IncludeStatus)
        {
            yield return ("{{ module_name }}-status-badge.component.ts", $"{entity}/components/{k}-status-badge/{k}-status-badge.component.ts");
            yield return ("{{ module_name }}-status-badge.component.spec.ts", $"{entity}/components/{k}-status-badge/{k}-status-badge.component.spec.ts");
        }

        yield return ("{{ module_name }}.constants.ts", $"{entity}/constants/{k}.constants.ts");
        yield return ("{{ module_name }}.model.ts", $"{entity}/contracts/{k}.model.ts");

        yield return ("{{ module_name }}-list.component.ts", $"{entity}/pages/{k}-list/{k}-list.component.ts");
        yield return ("{{ module_name }}-list.component.html", $"{entity}/pages/{k}-list/{k}-list.component.html");
        yield return ("{{ module_name }}-list.component.scss", $"{entity}/pages/{k}-list/{k}-list.component.scss");
        yield return ("{{ module_name }}-list.component.spec.ts", $"{entity}/pages/{k}-list/{k}-list.component.spec.ts");

        yield return ("{{ module_name }}.state.ts", $"{entity}/state/{k}.state.ts");
        yield return ("{{ module_name }}.state.spec.ts", $"{entity}/state/{k}.state.spec.ts");
    }
}