// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>
/// Service for generating BFF (C# backend) module code.
/// Uses Scriban templates to generate 21 C# files:
/// - 1 Module registration
/// - 1 Controller (5 CRUD endpoints)
/// - 2 Service files (interface + implementation)
/// - 3 Data files (EF config, interface, repository)
/// - 2 Model files (entity + status enum)
/// - 4 DTO files (read, create, update, paginated response)
/// - 3 Validator files (create, update, list)
/// - 1 Constants file
/// - 1 Mappings file
/// - 1 Chat tools file
/// - 1 README
/// </summary>
public interface IBffModuleGeneratorService
{
    /// <summary>
    /// Generate BFF module code as a ZIP file.
    /// Calls Scriban templates with module metadata to produce C# files.
    /// Also generates api-contract.json inside ZIP for UI generator consumption.
    /// </summary>
    /// <param name="request">Module generation request with name and fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>ZIP byte array containing all 21 C# files + api-contract.json.</returns>
    /// <exception cref="ArgumentException">If module name or fields are invalid.</exception>
    /// <exception cref="InvalidOperationException">If template rendering fails.</exception>
    Task<byte[]> GenerateBffModuleAsync(
        GenerateModuleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generate API contract JSON describing module endpoints and DTOs.
    /// Contract format is deterministic and matches BFF implementation exactly.
    /// </summary>
    /// <param name="request">Module generation request.</param>
    /// <returns>API contract as JSON string.</returns>
    Task<string> GenerateApiContractAsync(GenerateModuleRequest request);
}
