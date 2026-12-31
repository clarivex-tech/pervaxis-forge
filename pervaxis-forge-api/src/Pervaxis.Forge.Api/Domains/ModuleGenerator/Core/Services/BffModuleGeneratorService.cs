// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>Renders the BFF (C#) half of a module from the Liquid templates and packages it as a ZIP.</summary>
public sealed class BffModuleGeneratorService : IBffModuleGeneratorService
{
    private static readonly JsonSerializerOptions ContractJson = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static readonly string[] StatusValues = ["active", "inactive", "pending"];

    public ApiContract BuildContract(TemplateModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var route = $"/api/{model.ApiVersion}/{model.ModuleNamePluralKebab}";
        var entity = $"{model.ModuleName}Dto";
        var createDto = $"Create{model.ModuleName}Dto";
        var updateDto = $"Update{model.ModuleName}Dto";

        var readShape = ReadShape(model);
        var createShape = WriteShape(model, includeVersion: false);
        var updateShape = WriteShape(model, includeVersion: true);

        var endpoints = new List<ApiEndpoint>
        {
            new()
            {
                Path = route,
                Method = "GET",
                QueryParameters = model.IncludeStatus ? ["page", "pageSize", "search", "status"] : ["page", "pageSize", "search"],
                Response = new()
                {
                    Type = $"{model.ModuleName}PageResponse",
                    Shape = new()
                    {
                        ["items"] = $"{entity}[]",
                        ["page"] = "number",
                        ["pageSize"] = "number",
                        ["totalCount"] = "number",
                        ["totalPages"] = "number",
                    },
                },
                ErrorCodes = [400, 500],
            },
            new() { Path = route + "/{id}", Method = "GET", Response = new() { Type = entity, Shape = readShape }, ErrorCodes = [404, 500] },
            new() { Path = route, Method = "POST", Request = new() { Type = createDto, Shape = createShape }, Response = new() { Type = entity, Shape = readShape }, ErrorCodes = [400, 500] },
            new() { Path = route + "/{id}", Method = "PUT", Request = new() { Type = updateDto, Shape = updateShape }, Response = new() { Type = entity, Shape = readShape }, ErrorCodes = [400, 404, 409, 500] },
            new() { Path = route + "/{id}", Method = "DELETE", ErrorCodes = [404, 500] },
        };

        return new ApiContract
        {
            Module = model.ModuleName,
            Version = "1.0",
            Endpoints = endpoints,
            Dtos = new()
            {
                [entity] = new() { Properties = Properties(model, read: true) },
                [createDto] = new() { Properties = Properties(model, read: false, includeVersion: false) },
                [updateDto] = new() { Properties = Properties(model, read: false, includeVersion: true) },
            },
            Pagination = new()
            {
                PageParam = "page",
                PageSizeParam = "pageSize",
                DefaultPageSize = model.PageSize,
                MaxPageSize = 100,
                ResponseShape = new()
                {
                    ["items"] = "T[]",
                    ["page"] = "number",
                    ["pageSize"] = "number",
                    ["totalCount"] = "number",
                    ["totalPages"] = "number",
                },
            },
            Errors = new()
            {
                ["400"] = "Bad Request",
                ["404"] = "Not Found",
                ["409"] = "Conflict (version mismatch)",
                ["500"] = "Internal Server Error",
            },
        };
    }

    public async Task<byte[]> GenerateBffModuleAsync(TemplateModel model, ApiContract contract, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(contract);

        var root = $"bff/domains/{model.ModuleNamePluralKebab}";
        var engine = new ScribanTemplateEngine();
        var files = new List<(string Path, string Content)>();

        foreach (var template in Templates(model))
        {
            cancellationToken.ThrowIfCancellationRequested();
            files.Add((template.OutputPath, engine.RenderTemplate(template.Folder, template.File, model)));
        }

        files.Add(("api-contract.json", JsonSerializer.Serialize(contract, ContractJson)));

        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (path, content) in files)
            {
                await WriteEntryAsync(zip, $"{root}/{path}", content, cancellationToken);
            }

            var manifest = new
            {
                module = model.ModuleName,
                vertical = model.Vertical,
                generatedAt = model.Timestamp,
                generatorVersion = "2.0",
                filesGenerated = files.Count,
            };
            await WriteEntryAsync(zip, "MANIFEST.json", JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }), cancellationToken);
            await WriteEntryAsync(zip, "README.md", Readme(model), cancellationToken);
        }

        return memory.ToArray();
    }

    private static IEnumerable<(string Folder, string File, string OutputPath)> Templates(TemplateModel m)
    {
        var name = m.ModuleName;
        var table = m.TableName;
        const string suffix = ".cstemplate.sbn";

        yield return ("Module", "{{ module_name }}_module" + suffix, $"{name}Module.cs");
        yield return ("Controllers", "{{ module_name }}_controller" + suffix, $"Controllers/{name}Controller.cs");
        yield return ("Services", "I{{ module_name }}_service" + suffix, $"Services/I{name}Service.cs");
        yield return ("Services", "{{ module_name }}_service" + suffix, $"Services/{name}Service.cs");
        yield return ("Data", "I{{ module_name }}_repository" + suffix, $"Data/I{name}Repository.cs");
        yield return ("Data", "{{ module_name }}_repository" + suffix, $"Data/{name}Repository.cs");
        yield return ("Data", "{{ module_name }}_configuration" + suffix, $"Data/{name}Configuration.cs");
        yield return ("Models", "{{ module_name }}" + suffix, $"Models/{name}.cs");
        if (m.IncludeStatus)
        {
            yield return ("Models", "{{ module_name }}_status" + suffix, $"Models/{name}Status.cs");
        }

        yield return ("Contracts", "{{ module_name }}_dto" + suffix, $"Contracts/{name}Dto.cs");
        yield return ("Contracts", "create_{{ module_name }}_dto" + suffix, $"Contracts/Create{name}Dto.cs");
        yield return ("Contracts", "update_{{ module_name }}_dto" + suffix, $"Contracts/Update{name}Dto.cs");
        yield return ("Contracts", "{{ module_name }}_page_response" + suffix, $"Contracts/{name}PageResponse.cs");
        yield return ("Validators", "create_{{ module_name }}_validator" + suffix, $"Validators/Create{name}Validator.cs");
        yield return ("Validators", "update_{{ module_name }}_validator" + suffix, $"Validators/Update{name}Validator.cs");
        yield return ("Validators", "list_{{ module_name }}_validator" + suffix, $"Validators/List{name}Validator.cs");
        yield return ("Mappings", "{{ module_name }}_mappings" + suffix, $"Mappings/{name}Mappings.cs");
        yield return ("Tools", "{{ module_name }}_tools" + suffix, $"Tools/{name}Tools.cs");
        yield return ("Constants", "{{ module_name }}_constants" + suffix, $"Constants/{name}Constants.cs");
        yield return ("SQL", "001_create_module.sql" + suffix, $"Sql/001_create_{table}.sql");
        yield return ("SQL", "001_rollback_module.sql" + suffix, $"Sql/001_rollback_{table}.sql");
    }

    private static Dictionary<string, string> ReadShape(TemplateModel m)
    {
        var shape = new Dictionary<string, string> { ["id"] = "UUID" };
        foreach (var f in m.Fields)
        {
            shape[f.NameCamel] = ShapeType(f);
        }

        if (m.IncludeStatus)
        {
            shape["status"] = "string";
        }

        shape["createdAt"] = "string(date-time)";
        shape["updatedAt"] = "string(date-time)";
        shape["version"] = "number";
        return shape;
    }

    private static Dictionary<string, string> WriteShape(TemplateModel m, bool includeVersion)
    {
        var shape = new Dictionary<string, string>();
        foreach (var f in m.Fields.Where(f => !f.IsReadOnly))
        {
            shape[f.NameCamel] = ShapeType(f);
        }

        if (m.IncludeStatus)
        {
            shape["status"] = "string";
        }

        if (includeVersion)
        {
            shape["version"] = "number";
        }

        return shape;
    }

    private static string ShapeType(TemplateField f) => f.IsDate ? "string(date-time)" : f.TsType;

    private static Dictionary<string, DtoProperty> Properties(TemplateModel m, bool read, bool includeVersion = true)
    {
        var props = new Dictionary<string, DtoProperty>();
        if (read)
        {
            props["id"] = new() { Type = "UUID" };
        }

        foreach (var f in m.Fields.Where(f => read || !f.IsReadOnly))
        {
            props[f.NameCamel] = new()
            {
                Type = ShapeType(f),
                Required = f.IsRequired,
                MaxLength = f.IsString ? f.MaxLength : null,
                Min = f.MinValue,
                Max = f.MaxValue,
                EnumValues = f.EnumValues.Count > 0 ? f.EnumValues : null,
            };
        }

        if (m.IncludeStatus)
        {
            props["status"] = new() { Type = "string", Required = read, EnumValues = StatusValues };
        }

        if (read)
        {
            props["createdAt"] = new() { Type = "string(date-time)" };
            props["updatedAt"] = new() { Type = "string(date-time)" };
        }

        if (read || includeVersion)
        {
            props["version"] = new() { Type = "number", Required = !read };
        }

        return props;
    }

    private static async Task WriteEntryAsync(ZipArchive zip, string path, string content, CancellationToken cancellationToken)
    {
        var entry = zip.CreateEntry(path);
        await using var stream = entry.Open();
        await stream.WriteAsync(Encoding.UTF8.GetBytes(content), cancellationToken);
    }

    private static string Readme(TemplateModel m) =>
        $"""
        # {m.ModuleName} module

        Generated: {m.Timestamp}
        Vertical: {m.Vertical}

        ## Merge
        1. Copy `bff/domains/{m.ModuleNamePluralKebab}/` into your BFF project's `Domains/` folder.
        2. Copy `ui/domains/{m.ModuleNamePluralKebab}/` into your UI project's `src/app/domains/` folder.
        3. Run `bff/domains/{m.ModuleNamePluralKebab}/Sql/001_create_{m.TableName}.sql` against your database, or add an EF migration.
        4. In `Program.cs` call `builder.Services.Add{m.ModuleNamePlural}Module();` and map controllers.
        5. Register `Microsoft.EntityFrameworkCore.DbContext` to resolve your own context, and apply the
           `{m.ModuleName}Configuration` in `OnModelCreating`.

        ## Packages the BFF code needs
        Microsoft.EntityFrameworkCore.Relational (or a provider such as Npgsql.EntityFrameworkCore.PostgreSQL) and FluentValidation, plus the ASP.NET Core shared framework.

        ## Namespace
        `{m.Namespace}` is derived from the vertical name. Change it if your project uses another root namespace.
        """;
}
