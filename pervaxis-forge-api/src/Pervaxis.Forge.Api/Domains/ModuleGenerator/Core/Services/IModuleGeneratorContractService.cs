// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>
/// Service for managing API contracts during module generation.
/// Contracts are stored in-memory cache during the generation session.
/// BFF generation creates contract → stored in cache.
/// UI generation retrieves contract from cache.
/// </summary>
public interface IModuleGeneratorContractService
{
    /// <summary>
    /// Store API contract in cache with module name as key.
    /// </summary>
    /// <param name="moduleName">Module name identifier.</param>
    /// <param name="contract">API contract to store.</param>
    void StoreContract(string moduleName, ApiContract contract);

    /// <summary>
    /// Retrieve API contract from cache.
    /// </summary>
    /// <param name="moduleName">Module name identifier.</param>
    /// <returns>API contract if found, null otherwise.</returns>
    ApiContract? GetContract(string moduleName);

    /// <summary>
    /// Check if contract exists in cache.
    /// </summary>
    /// <param name="moduleName">Module name identifier.</param>
    /// <returns>True if contract cached, false otherwise.</returns>
    bool HasContract(string moduleName);

    /// <summary>
    /// Remove contract from cache (cleanup after generation).
    /// </summary>
    /// <param name="moduleName">Module name identifier.</param>
    void RemoveContract(string moduleName);

    /// <summary>
    /// Clear all cached contracts.
    /// </summary>
    void ClearAll();
}
