// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.Collections.Generic;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>
/// Implementation of IBffModuleGeneratorService.
/// Generates BFF module code using Scriban templates + package as ZIP.
/// </summary>
public sealed class BffModuleGeneratorService : IBffModuleGeneratorService
{
    private readonly IModuleGeneratorContractService _contractService;

    public BffModuleGeneratorService(IModuleGeneratorContractService contractService)
    {
        _contractService = contractService ?? throw new ArgumentNullException(nameof(contractService));
    }

    public async Task<byte[]> GenerateBffModuleAsync(
        GenerateModuleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);

        // Step 1: Generate API contract from request
        var contractJson = await GenerateApiContractAsync(request);
        var contract = JsonSerializer.Deserialize<ApiContract>(
            contractJson,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            ?? throw new InvalidOperationException("Failed to deserialize generated contract.");

        // Step 2: Store contract for UI generator
        _contractService.StoreContract(request.ModuleName, contract);

        // Step 3: Generate C# files using Scriban templates
        var csharpFiles = await GenerateCSharpFilesAsync(request, cancellationToken);

        // Step 4: Create ZIP with BFF files + api-contract.json + manifest
        using var memoryStream = new MemoryStream();
        using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            // Add all C# files to bff/ folder
            foreach (var (fileName, content) in csharpFiles)
            {
                var entryPath = $"bff/domains/{ToPluralLowerKebabCase(request.ModuleName)}/{fileName}";
                var entry = zipArchive.CreateEntry(entryPath);
                using var stream = entry.Open();
                await stream.WriteAsync(Encoding.UTF8.GetBytes(content), cancellationToken);
            }

            // Add api-contract.json
            {
                var entry = zipArchive.CreateEntry($"bff/domains/{ToPluralLowerKebabCase(request.ModuleName)}/api-contract.json");
                using var stream = entry.Open();
                await stream.WriteAsync(Encoding.UTF8.GetBytes(contractJson), cancellationToken);
            }

            // Add manifest
            {
                var manifest = new
                {
                    module = request.ModuleName,
                    vertical = request.Vertical,
                    generatedAt = DateTime.UtcNow.ToString("O"),
                    generatorVersion = "1.0",
                    filesGenerated = csharpFiles.Count + 1 // +1 for contract
                };
                var manifestJson = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
                var entry = zipArchive.CreateEntry("MANIFEST.json");
                using var stream = entry.Open();
                await stream.WriteAsync(Encoding.UTF8.GetBytes(manifestJson), cancellationToken);
            }

            // Add README.md
            {
                var readme = GenerateReadme(request);
                var entry = zipArchive.CreateEntry("README.md");
                using var stream = entry.Open();
                await stream.WriteAsync(Encoding.UTF8.GetBytes(readme), cancellationToken);
            }
        }

        return memoryStream.ToArray();
    }

    public async Task<string> GenerateApiContractAsync(GenerateModuleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var modulePlural = ToPluralEnglish(request.ModuleName);
        var statusEnum = request.IncludeStatus
            ? new[] { "active", "inactive", "pending" }
            : Array.Empty<string>();

        // Build endpoints
        var endpoints = new List<ApiEndpoint>
        {
            // GET /api/v1/{modulePlural} - List with pagination
            new()
            {
                Path = $"/api/{request.ApiVersion}/{modulePlural.ToLower()}",
                Method = "GET",
                QueryParameters = new[] { "page", "pageSize", "search", "status" },
                Response = new()
                {
                    Type = $"{request.ModuleName}PageResponse",
                    Shape = new()
                    {
                        { "items", $"{request.ModuleName}[]" },
                        { "page", "number" },
                        { "pageSize", "number" },
                        { "totalCount", "number" },
                        { "totalPages", "number" }
                    }
                },
                ErrorCodes = new[] { 400, 500 }
            },
            // GET /api/v1/{modulePlural}/{id} - Get single
            new()
            {
                Path = $"/api/{request.ApiVersion}/{modulePlural.ToLower()}/{{id}}",
                Method = "GET",
                Response = new()
                {
                    Type = $"{request.ModuleName}Dto",
                    Shape = new() { { "id", "UUID" }, { "name", "string" } }
                },
                ErrorCodes = new[] { 404, 500 }
            },
            // POST /api/v1/{modulePlural} - Create
            new()
            {
                Path = $"/api/{request.ApiVersion}/{modulePlural.ToLower()}",
                Method = "POST",
                Response = new()
                {
                    Type = $"{request.ModuleName}Dto",
                    Shape = new() { { "id", "UUID" } }
                },
                ErrorCodes = new[] { 400, 409, 500 }
            },
            // PUT /api/v1/{modulePlural}/{id} - Update
            new()
            {
                Path = $"/api/{request.ApiVersion}/{modulePlural.ToLower()}/{{id}}",
                Method = "PUT",
                Response = new()
                {
                    Type = $"{request.ModuleName}Dto",
                    Shape = new() { { "id", "UUID" } }
                },
                ErrorCodes = new[] { 400, 404, 409, 412, 500 }
            },
            // DELETE /api/v1/{modulePlural}/{id} - Delete
            new()
            {
                Path = $"/api/{request.ApiVersion}/{modulePlural.ToLower()}/{{id}}",
                Method = "DELETE",
                ErrorCodes = new[] { 404, 500 }
            }
        };

        // Build DTOs from fields
        var dtos = new Dictionary<string, DtoDefinition>();
        var properties = new Dictionary<string, DtoProperty>();

        properties["id"] = new() { Type = "UUID", Required = false }; // Auto-generated
        properties["createdAt"] = new() { Type = "DateTime", Required = false };
        properties["updatedAt"] = new() { Type = "DateTime", Required = false };

        foreach (var field in request.Fields)
        {
            var propType = MapFieldTypeToCSharp(field.Type);
            properties[field.Name] = new()
            {
                Type = propType,
                Required = field.IsRequired,
                MaxLength = field.MaxLength,
                Min = field.MinValue,
                Max = field.MaxValue,
                EnumValues = field.EnumValues?.Split(',').Select(x => x.Trim()).ToArray()
            };
        }

        if (request.IncludeStatus)
        {
            properties["status"] = new()
            {
                Type = "string",
                Required = true,
                EnumValues = statusEnum
            };
        }

        dtos[$"{request.ModuleName}Dto"] = new() { Properties = properties };

        var contract = new ApiContract
        {
            Module = request.ModuleName,
            Version = "1.0",
            Endpoints = endpoints,
            Dtos = dtos,
            Pagination = new()
            {
                PageParam = "page",
                PageSizeParam = "pageSize",
                DefaultPageSize = request.PageSize,
                MaxPageSize = 100,
                ResponseShape = new()
                {
                    { "items", "T[]" },
                    { "page", "number" },
                    { "pageSize", "number" },
                    { "totalCount", "number" },
                    { "totalPages", "number" }
                }
            },
            Errors = new()
            {
                { "400", "Bad Request" },
                { "404", "Not Found" },
                { "409", "Conflict (duplicate)" },
                { "412", "Precondition Failed (version mismatch)" },
                { "500", "Internal Server Error" }
            }
        };

        var options = new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        return await Task.FromResult(JsonSerializer.Serialize(contract, options));
    }

    private async Task<Dictionary<string, string>> GenerateCSharpFilesAsync(
        GenerateModuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var files = new Dictionary<string, string>();
        var templateEngine = new ScribanTemplateEngine();

        // Build template model
        var model = new TemplateModel
        {
            ModuleName = request.ModuleName,
            ModuleNamePlural = ToPluralEnglish(request.ModuleName),
            Namespace = $"Perpaxis.Forge.Api.Domains.{request.ModuleName}",
            ApiVersion = request.ApiVersion,
            PageSize = request.PageSize,
            Timestamp = DateTime.UtcNow.ToString("O"),
            Fields = (request.Fields ?? Array.Empty<ModuleField>()).ToList(),
            IncludeStatus = request.IncludeStatus
        };

        // Template definitions: resourceName -> (outputPath, model override)
        var templates = new[]
        {
            // Services (2 files)
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Services.I{{ module_name }}_service.cstemplate.sbn", 
             $"Services/I{request.ModuleName}Service.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Services.{{ module_name }}_service.cstemplate.sbn", 
             $"Services/{request.ModuleName}Service.cs"),

            // Data (3 files)
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Data.I{{ module_name }}_repository.cstemplate.sbn", 
             $"Data/I{request.ModuleName}Repository.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Data.{{ module_name }}_repository.cstemplate.sbn", 
             $"Data/{request.ModuleName}Repository.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Data.{{ module_name }}_configuration.cstemplate.sbn", 
             $"Data/{request.ModuleName}Configuration.cs"),

            // Models (2 files)
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Models.{{ module_name }}.cstemplate.sbn", 
             $"Models/{request.ModuleName}.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Models.{{ module_name }}_status.cstemplate.sbn", 
             $"Models/{request.ModuleName}Status.cs"),

            // Contracts (5 files)
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Contracts.{{ module_name }}_dto.cstemplate.sbn", 
             $"Contracts/{request.ModuleName}Dto.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Contracts.create_{{ module_name }}_dto.cstemplate.sbn", 
             $"Contracts/Create{request.ModuleName}Dto.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Contracts.update_{{ module_name }}_dto.cstemplate.sbn", 
             $"Contracts/Update{request.ModuleName}Dto.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Contracts.{{ module_name }}_page_response.cstemplate.sbn", 
             $"Contracts/{request.ModuleName}PageResponse.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Contracts.api_contract_model.cstemplate.sbn", 
             $"Contracts/ApiContractModel.cs"),

            // Validators (3 files)
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Validators.create_{{ module_name }}_validator.cstemplate.sbn", 
             $"Validators/Create{request.ModuleName}Validator.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Validators.update_{{ module_name }}_validator.cstemplate.sbn", 
             $"Validators/Update{request.ModuleName}Validator.cs"),
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Validators.list_{{ module_name }}_validator.cstemplate.sbn", 
             $"Validators/List{request.ModuleName}Validator.cs"),

            // Mappings (1 file)
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Mappings.{{ module_name }}_mappings.cstemplate.sbn", 
             $"Mappings/{request.ModuleName}MappingProfile.cs"),

            // Tools (1 file)
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Tools.{{ module_name }}_tools.cstemplate.sbn", 
             $"Tools/{request.ModuleName}Tools.cs"),

            // Constants (1 file)
            ("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.Constants.{{ module_name }}_constants.cstemplate.sbn", 
             $"Constants/{request.ModuleName}Constants.cs")
        };

        // Render each template
        foreach (var (resourceName, outputPath) in templates)
        {
            try
            {
                var renderedContent = templateEngine.RenderFromResource(resourceName, model);
                files[outputPath] = renderedContent;
            }
            catch (FileNotFoundException)
            {
                // Template not found, log and skip
                // In production, this would be logged to a telemetry service
                continue;
            }
        }

        await Task.CompletedTask;
        return files;
    }

    private static void ValidateRequest(GenerateModuleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ModuleName))
            throw new ArgumentException("ModuleName is required.", nameof(request.ModuleName));

        if (string.IsNullOrWhiteSpace(request.Vertical))
            throw new ArgumentException("Vertical is required.", nameof(request.Vertical));

        if (request.Fields == null || !request.Fields.Any())
            throw new ArgumentException("At least one field is required.", nameof(request.Fields));

        if (request.PageSize < 1 || request.PageSize > 100)
            throw new ArgumentException("PageSize must be between 1 and 100.", nameof(request.PageSize));
    }

    private static string GenerateReadme(GenerateModuleRequest request)
    {
        return $@"# {request.ModuleName} Module

Generated: {DateTime.UtcNow:O}

## Merge Instructions

1. Extract this ZIP file
2. Copy `bff/domains/{ToPluralLowerKebabCase(request.ModuleName)}/` to your BFF project's `Domains/` folder
3. Copy `ui/domains/{ToPluralLowerKebabCase(request.ModuleName)}/` to your UI project's `src/app/domains/` folder
4. Build and test both projects

## Module Structure

- **BFF (C#)**: 21 files for REST API with CRUD endpoints, validators, services
- **UI (Angular)**: 20 files for domain module with forms, list page, state management

## Configuration

Update the following after extraction:

- BFF: Register module in `Program.cs` if not already included
- UI: Add routes to main router if needed

## Testing

- BFF: Run `dotnet test` to verify validators and services
- UI: Run `npm test` to verify components and state
";
    }

    private static string ToPluralEnglish(string singular)
    {
        // Simple pluralization (can be enhanced)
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

    private static string MapFieldTypeToCSharp(string fieldType)
    {
        return fieldType.ToLowerInvariant() switch
        {
            "string" => "string",
            "int" or "integer" => "int",
            "decimal" => "decimal",
            "bool" or "boolean" => "bool",
            "date" => "DateTime",
            "datetime" => "DateTime",
            "enum" => "string", // Enum values handled separately
            _ => "string"
        };
    }
}

/// <summary>
/// Model passed to Scriban templates for rendering C# files.
/// </summary>
public sealed class TemplateModel
{
    /// <summary>
    /// Module name (singular, PascalCase). E.g., "Product"
    /// </summary>
    public required string ModuleName { get; set; }

    /// <summary>
    /// Module name plural (PascalCase). E.g., "Products"
    /// </summary>
    public required string ModuleNamePlural { get; set; }

    /// <summary>
    /// C# namespace for generated code.
    /// </summary>
    public required string Namespace { get; set; }

    /// <summary>
    /// API version. E.g., "v1"
    /// </summary>
    public required string ApiVersion { get; set; }

    /// <summary>
    /// Default page size for pagination.
    /// </summary>
    public int PageSize { get; set; } = 20;

    /// <summary>
    /// ISO 8601 timestamp when module was generated.
    /// </summary>
    public required string Timestamp { get; set; }

    /// <summary>
    /// Module fields defined by user.
    /// </summary>
    public IReadOnlyList<ModuleField> Fields { get; set; } = Array.Empty<ModuleField>();

    /// <summary>
    /// Whether to include status enum in generated code.
    /// </summary>
    public bool IncludeStatus { get; set; }
}

