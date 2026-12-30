// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using Microsoft.AspNetCore.Mvc;
using Perpaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Perpaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

namespace Perpaxis.Forge.Api.Domains.ModuleGenerator.Core.Controllers;

/// <summary>
/// REST controller for module generation endpoint.
/// Entry point for Launchpad to request BFF + UI generation.
/// </summary>
[ApiController]
[Route("api/v1/module-generator")]
public sealed class ModuleGeneratorController : ControllerBase
{
    private readonly IBffModuleGeneratorService _bffService;
    private readonly IUiModuleGeneratorService _uiService;
    private readonly IModuleGeneratorContractService _contractService;

    public ModuleGeneratorController(
        IBffModuleGeneratorService bffService,
        IUiModuleGeneratorService uiService,
        IModuleGeneratorContractService contractService)
    {
        _bffService = bffService ?? throw new ArgumentNullException(nameof(bffService));
        _uiService = uiService ?? throw new ArgumentNullException(nameof(uiService));
        _contractService = contractService ?? throw new ArgumentNullException(nameof(contractService));
    }

    /// <summary>
    /// Generate a complete module (BFF + UI combined).
    /// Single endpoint that orchestrates the full generation flow.
    /// </summary>
    /// <param name="request">Module generation request with name and fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>ZIP file (application/octet-stream) containing BFF + UI code.</returns>
    /// <response code="200">Successfully generated module ZIP file.</response>
    /// <response code="400">Invalid request (missing fields, invalid module name, etc.).</response>
    /// <response code="500">Generation error (template rendering, file I/O, etc.).</response>
    [HttpPost("generate")]
    [Produces("application/octet-stream")]
    public async Task<IActionResult> GenerateModule(
        [FromBody] GenerateModuleRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Step 1: Generate BFF module code + API contract
            var bffZipContent = await _bffService.GenerateBffModuleAsync(request, cancellationToken);

            // Step 2: Extract contract from cache (stored during BFF generation)
            var contract = _contractService.GetContract(request.ModuleName);
            if (contract == null)
                return StatusCode(500, "Contract generation failed: contract not cached.");

            // Step 3: Generate UI module code
            var uiZipContent = await _uiService.GenerateUiModuleAsync(
                request.ModuleName,
                request.Vertical,
                request.Fields,
                contract,
                cancellationToken);

            // Step 4: Merge both ZIPs into single output
            var mergedZip = MergeZips(bffZipContent, uiZipContent);

            // Step 5: Return as file download
            var fileName = $"module-{ToKebabCase(request.ModuleName)}.zip";
            return File(mergedZip, "application/octet-stream", fileName);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
        finally
        {
            // Clean up contract cache
            _contractService.RemoveContract(request.ModuleName);
        }
    }

    /// <summary>
    /// Merge two ZIP files into one.
    /// Used to combine BFF and UI ZIPs into single downloadable file.
    /// </summary>
    private static byte[] MergeZips(byte[] bffZip, byte[] uiZip)
    {
        using var outputStream = new MemoryStream();
        using (var outputZip = new System.IO.Compression.ZipArchive(outputStream, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            // Add all entries from BFF ZIP
            using (var bffArchive = new System.IO.Compression.ZipArchive(new MemoryStream(bffZip), System.IO.Compression.ZipArchiveMode.Read))
            {
                foreach (var entry in bffArchive.Entries)
                {
                    var newEntry = outputZip.CreateEntry(entry.FullName);
                    using var sourceStream = entry.Open();
                    using var destStream = newEntry.Open();
                    sourceStream.CopyTo(destStream);
                }
            }

            // Add all entries from UI ZIP
            using (var uiArchive = new System.IO.Compression.ZipArchive(new MemoryStream(uiZip), System.IO.Compression.ZipArchiveMode.Read))
            {
                foreach (var entry in uiArchive.Entries)
                {
                    var newEntry = outputZip.CreateEntry(entry.FullName);
                    using var sourceStream = entry.Open();
                    using var destStream = newEntry.Open();
                    sourceStream.CopyTo(destStream);
                }
            }
        }

        return outputStream.ToArray();
    }

    private static string ToKebabCase(string pascalCase)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < pascalCase.Length; i++)
        {
            if (char.IsUpper(pascalCase[i]) && i > 0)
                sb.Append('-');
            sb.Append(char.ToLowerInvariant(pascalCase[i]));
        }
        return sb.ToString();
    }
}
