// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>
/// Service for generating UI (Angular) module code.
/// Uses Scriban templates to generate 20 Angular files:
/// - 4 Config files (domain.json, domain.config.json, routes.ts, README.md)
/// - 2 API files (service + spec)
/// - 2 Constant files (enums, field limits)
/// - 1 Contract file (TypeScript interfaces)
/// - 2 Component folders (form + status badge = 6 files)
/// - 1 State management folder (state machine + spec = 2 files)
/// - 4 Page files (list page + template + styles + spec)
/// - 1 Shared folder placeholder
/// 
/// UI generation must have BFF API contract passed to ensure exact alignment.
/// </summary>
public interface IUiModuleGeneratorService
{
    /// <summary>
    /// Generate UI module code as a ZIP file.
    /// Requires API contract to ensure UI matches BFF exactly.
    /// </summary>
    /// <param name="moduleName">Module name (e.g., "Invoice").</param>
    /// <param name="vertical">Vertical identifier (e.g., "fiat-punto").</param>
    /// <param name="fields">Module fields (from request).</param>
    /// <param name="contract">API contract from BFF generation.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>ZIP byte array containing all 20 Angular files.</returns>
    /// <exception cref="ArgumentNullException">If contract is null.</exception>
    /// <exception cref="InvalidOperationException">If template rendering fails.</exception>
    Task<byte[]> GenerateUiModuleAsync(
        string moduleName,
        string vertical,
        IEnumerable<ModuleField> fields,
        ApiContract contract,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validate that API contract is properly formed before generating UI.
    /// Checks for required sections: endpoints, dtos, pagination, errors.
    /// </summary>
    /// <param name="contract">API contract to validate.</param>
    /// <returns>True if valid, throws if invalid.</returns>
    /// <exception cref="ArgumentException">If contract missing required fields.</exception>
    bool ValidateApiContract(ApiContract contract);
}
