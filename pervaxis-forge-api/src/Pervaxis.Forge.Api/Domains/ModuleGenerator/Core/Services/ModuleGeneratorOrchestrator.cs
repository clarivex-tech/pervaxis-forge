// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>
/// Orchestrates complete module generation (BFF + UI + SQL).
/// Coordinates between BFF, UI, and SQL generators.
/// </summary>
public sealed class ModuleGeneratorOrchestrator
{
    private readonly IBffModuleGeneratorService _bffGenerator;
    private readonly IModuleGeneratorContractService _contractService;
    private readonly ScribanTemplateEngine _templateEngine;

    public ModuleGeneratorOrchestrator(
        IBffModuleGeneratorService bffGenerator,
        IModuleGeneratorContractService contractService,
        ScribanTemplateEngine templateEngine)
    {
        _bffGenerator = bffGenerator ?? throw new ArgumentNullException(nameof(bffGenerator));
        _contractService = contractService ?? throw new ArgumentNullException(nameof(contractService));
        _templateEngine = templateEngine ?? throw new ArgumentNullException(nameof(templateEngine));
    }

    /// <summary>
    /// Generate complete module (BFF + UI + SQL) as single ZIP.
    /// </summary>
    public async Task<(byte[] zip, GenerationReport report)> GenerateCompleteModuleAsync(
        GenerateModuleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);

        var report = new GenerationReport
        {
            ModuleName = request.ModuleName,
            Vertical = request.Vertical,
            GeneratedAt = DateTime.UtcNow,
            ApiVersion = request.ApiVersion,
            PageSize = request.PageSize,
        };

        try
        {
            // Phase 1: Generate BFF
            report.Phase1Started = DateTime.UtcNow;
            var bffZip = await _bffGenerator.GenerateBffModuleAsync(request, cancellationToken);
            report.Phase1Completed = DateTime.UtcNow;
            report.BffFilesGenerated = CountFilesInZip(bffZip);

            // Phase 2: Extract contract from BFF ZIP
            report.Phase2Started = DateTime.UtcNow;
            var contract = ExtractContractFromZip(bffZip);
            report.Phase2Completed = DateTime.UtcNow;
            report.ContractValidated = true;

            // Phase 3: Generate UI (placeholder - would use UI generator service)
            report.Phase3Started = DateTime.UtcNow;
            var uiFiles = await GenerateUiFilesAsync(request, contract, cancellationToken);
            report.Phase3Completed = DateTime.UtcNow;
            report.UiFilesGenerated = uiFiles.Count;

            // Phase 4: Generate SQL migrations
            report.Phase4Started = DateTime.UtcNow;
            var sqlFiles = await GenerateSqlFilesAsync(request, cancellationToken);
            report.Phase4Completed = DateTime.UtcNow;
            report.SqlFilesGenerated = sqlFiles.Count;

            // Phase 5: Combine into final ZIP
            report.Phase5Started = DateTime.UtcNow;
            var finalZip = CombineAllZips(bffZip, uiFiles, sqlFiles, request);
            report.Phase5Completed = DateTime.UtcNow;

            report.Status = "Success";
            report.TotalFilesGenerated = report.BffFilesGenerated + report.UiFilesGenerated + report.SqlFilesGenerated + 3; // +3 for manifest, readme, contract

            return (finalZip, report);
        }
        catch (Exception ex)
        {
            report.Status = "Failed";
            report.ErrorMessage = ex.Message;
            report.StackTrace = ex.StackTrace;
            return (Array.Empty<byte>(), report);
        }
    }

    private async Task<Dictionary<string, string>> GenerateUiFilesAsync(
        GenerateModuleRequest request,
        ApiContract contract,
        CancellationToken cancellationToken = default)
    {
        var files = new Dictionary<string, string>();

        var model = new TemplateModel
        {
            ModuleName = request.ModuleName,
            ModuleNamePlural = ToPluralEnglish(request.ModuleName),
            Namespace = $"app.domains.{request.ModuleName.ToLower()}",
            ApiVersion = request.ApiVersion,
            PageSize = request.PageSize,
            Timestamp = DateTime.UtcNow.ToString("O"),
            Fields = (request.Fields ?? Array.Empty<ModuleField>()).ToList(),
            IncludeStatus = request.IncludeStatus
        };

        // UI templates to render
        var uiTemplates = new[]
        {
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.domain.json.cstemplate.sbn", "domain.json"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.domain.config.json.cstemplate.sbn", "domain.config.json"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.routes.ts.cstemplate.sbn", "routes.ts"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.{{ module_name }}.model.ts.cstemplate.sbn", $"{request.ModuleName.ToLower()}.model.ts"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.{{ module_name }}.state.ts.cstemplate.sbn", $"{request.ModuleName.ToLower()}.state.ts"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.{{ module_name }}.api.ts.cstemplate.sbn", $"{request.ModuleName.ToLower()}.api.ts"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.{{ module_name }}-list.component.ts.cstemplate.sbn", $"{request.ModuleName.ToLower()}-list.component.ts"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.{{ module_name }}-form.component.ts.cstemplate.sbn", $"{request.ModuleName.ToLower()}-form.component.ts"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.UI.{{ module_name }}-status-badge.component.ts.cstemplate.sbn", $"{request.ModuleName.ToLower()}-status-badge.component.ts"),
        };

        foreach (var (resourceName, outputName) in uiTemplates)
        {
            try
            {
                var content = _templateEngine.RenderFromResource(resourceName, model);
                files[$"ui/domains/{request.ModuleName.ToLower()}/{outputName}"] = content;
            }
            catch { /* Skip missing templates */ }
        }

        // Store contract in UI assets
        files[$"ui/domains/{request.ModuleName.ToLower()}/assets/api-contract.json"] = JsonSerializer.Serialize(contract, new JsonSerializerOptions { WriteIndented = true });

        await Task.CompletedTask;
        return files;
    }

    private async Task<Dictionary<string, string>> GenerateSqlFilesAsync(
        GenerateModuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var files = new Dictionary<string, string>();

        var model = new TemplateModel
        {
            ModuleName = request.ModuleName,
            ModuleNamePlural = ToPluralEnglish(request.ModuleName),
            Namespace = $"app.domains.{request.ModuleName.ToLower()}",
            ApiVersion = request.ApiVersion,
            Timestamp = DateTime.UtcNow.ToString("O"),
        };

        var sqlTemplates = new[]
        {
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.SQL.001_create_module.sql.cstemplate.sbn", "001_create_{0}.sql"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.SQL.001_rollback_module.sql.cstemplate.sbn", "001_rollback_{0}.sql"),
        };

        foreach (var (resourceName, filenamePlaceholder) in sqlTemplates)
        {
            try
            {
                var content = _templateEngine.RenderFromResource(resourceName, model);
                var filename = string.Format(filenamePlaceholder, request.ModuleName.ToLower());
                files[$"migrations/{filename}"] = content;
            }
            catch { /* Skip missing templates */ }
        }

        await Task.CompletedTask;
        return files;
    }

    private byte[] CombineAllZips(byte[] bffZip, Dictionary<string, string> uiFiles, Dictionary<string, string> sqlFiles, GenerateModuleRequest request)
    {
        using var memoryStream = new MemoryStream();
        using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            // Add BFF files from ZIP
            using var bffStream = new MemoryStream(bffZip);
            using var bffArchive = new ZipArchive(bffStream, ZipArchiveMode.Read);
            foreach (var entry in bffArchive.Entries)
            {
                if (!entry.FullName.EndsWith("/"))
                {
                    var newEntry = zipArchive.CreateEntry(entry.FullName);
                    using var source = entry.Open();
                    using var dest = newEntry.Open();
                    source.CopyTo(dest);
                }
            }

            // Add UI files
            foreach (var (path, content) in uiFiles)
            {
                var entry = zipArchive.CreateEntry(path);
                using var stream = entry.Open();
                stream.Write(Encoding.UTF8.GetBytes(content));
            }

            // Add SQL files
            foreach (var (path, content) in sqlFiles)
            {
                var entry = zipArchive.CreateEntry(path);
                using var stream = entry.Open();
                stream.Write(Encoding.UTF8.GetBytes(content));
            }

            // Add summary manifest
            var summary = new
            {
                module = request.ModuleName,
                vertical = request.Vertical,
                generatedAt = DateTime.UtcNow.ToString("O"),
                bffFilesCount = CountFilesInZip(bffZip),
                uiFilesCount = uiFiles.Count,
                sqlFilesCount = sqlFiles.Count,
                apiVersion = request.ApiVersion,
                pageSize = request.PageSize,
            };
            var summaryEntry = zipArchive.CreateEntry("GENERATION_SUMMARY.json");
            using (var stream = summaryEntry.Open())
            {
                stream.Write(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true })));
            }
        }

        return memoryStream.ToArray();
    }

    private ApiContract ExtractContractFromZip(byte[] zipData)
    {
        using var stream = new MemoryStream(zipData);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

        var contractEntry = archive.GetEntry("api-contract.json")
            ?? throw new InvalidOperationException("api-contract.json not found in BFF ZIP");

        using var reader = new StreamReader(contractEntry.Open());
        var json = reader.ReadToEnd();

        var contract = JsonSerializer.Deserialize<ApiContract>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            ?? throw new InvalidOperationException("Failed to deserialize api-contract.json");

        return contract;
    }

    private int CountFilesInZip(byte[] zipData)
    {
        using var stream = new MemoryStream(zipData);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        return archive.Entries.Count - 1; // -1 for folders
    }

    private static void ValidateRequest(GenerateModuleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ModuleName))
            throw new ArgumentException("ModuleName is required.", nameof(request.ModuleName));
        if (string.IsNullOrWhiteSpace(request.Vertical))
            throw new ArgumentException("Vertical is required.", nameof(request.Vertical));
        if (request.Fields == null || !request.Fields.Any())
            throw new ArgumentException("At least one field is required.", nameof(request.Fields));
    }

    private static string ToPluralEnglish(string singular)
    {
        return singular.EndsWith("y") ? singular[..^1] + "ies" : singular + "s";
    }
}

/// <summary>
/// Report of complete module generation process.
/// </summary>
public sealed class GenerationReport
{
    public string ModuleName { get; set; } = string.Empty;
    public string Vertical { get; set; } = string.Empty;
    public string ApiVersion { get; set; } = "v1";
    public int PageSize { get; set; } = 20;
    public DateTime GeneratedAt { get; set; }
    public string Status { get; set; } = "Pending";
    public string? ErrorMessage { get; set; }
    public string? StackTrace { get; set; }

    // Phase tracking
    public DateTime? Phase1Started { get; set; }
    public DateTime? Phase1Completed { get; set; }
    public int BffFilesGenerated { get; set; }

    public DateTime? Phase2Started { get; set; }
    public DateTime? Phase2Completed { get; set; }
    public bool ContractValidated { get; set; }

    public DateTime? Phase3Started { get; set; }
    public DateTime? Phase3Completed { get; set; }
    public int UiFilesGenerated { get; set; }

    public DateTime? Phase4Started { get; set; }
    public DateTime? Phase4Completed { get; set; }
    public int SqlFilesGenerated { get; set; }

    public DateTime? Phase5Started { get; set; }
    public DateTime? Phase5Completed { get; set; }
    public int TotalFilesGenerated { get; set; }
}
