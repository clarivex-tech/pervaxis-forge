// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.
using System.IO.Compression;
using System.Text;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator;

internal static class ModuleGeneratorEndpoints
{
    internal static IEndpointRouteBuilder MapModuleGeneratorEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/module-generator")
            .WithTags("Module generator")
            .RequireAuthorization();

        group.MapPost("/generate", GenerateModule)
            .WithName("GenerateModule")
            .WithSummary("Generate a BFF and UI module and return both as one ZIP")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .RequireAuthorization("forge.generate");

        return app;
    }

    private static async Task<IResult> GenerateModule(
        GenerateModuleRequest request,
        IBffModuleGeneratorService bffService,
        IUiModuleGeneratorService uiService,
        IModuleGeneratorContractService contractService,
        CancellationToken cancellationToken)
    {
        try
        {
            var bffZip = await bffService.GenerateBffModuleAsync(request, cancellationToken);

            var contract = contractService.GetContract(request.ModuleName);
            if (contract is null)
            {
                return Results.Problem("Contract generation failed: contract not cached.", statusCode: StatusCodes.Status500InternalServerError);
            }

            var uiZip = await uiService.GenerateUiModuleAsync(
                request.ModuleName, request.Vertical, request.Fields, contract, cancellationToken);

            return Results.File(MergeZips(bffZip, uiZip), "application/octet-stream", $"module-{ToKebabCase(request.ModuleName)}.zip");
        }
        catch (ArgumentException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = [ex.Message] });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
        finally
        {
            contractService.RemoveContract(request.ModuleName);
        }
    }

    private static byte[] MergeZips(byte[] bffZip, byte[] uiZip)
    {
        using var output = new MemoryStream();
        using (var merged = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            CopyEntries(bffZip, merged);
            CopyEntries(uiZip, merged);
        }

        return output.ToArray();
    }

    private static void CopyEntries(byte[] sourceZip, ZipArchive target)
    {
        using var source = new ZipArchive(new MemoryStream(sourceZip), ZipArchiveMode.Read);
        foreach (var entry in source.Entries)
        {
            var copy = target.CreateEntry(entry.FullName);
            using var from = entry.Open();
            using var to = copy.Open();
            from.CopyTo(to);
        }
    }

    private static string ToKebabCase(string pascalCase)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < pascalCase.Length; i++)
        {
            if (char.IsUpper(pascalCase[i]) && i > 0)
            {
                sb.Append('-');
            }

            sb.Append(char.ToLowerInvariant(pascalCase[i]));
        }

        return sb.ToString();
    }
}