// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.Collections.Concurrent;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>
/// In-memory contract store shared across requests. Registered as a singleton, so keys must not be reused
/// by concurrent requests for the same module name.
/// </summary>
public sealed class ModuleGeneratorContractService : IModuleGeneratorContractService
{
    private readonly ConcurrentDictionary<string, ApiContract> _contracts = new(StringComparer.OrdinalIgnoreCase);

    public void StoreContract(string moduleName, ApiContract contract)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName);
        ArgumentNullException.ThrowIfNull(contract);
        _contracts[moduleName] = contract;
    }

    public ApiContract? GetContract(string moduleName) =>
        _contracts.TryGetValue(moduleName, out var contract) ? contract : null;

    public bool HasContract(string moduleName) => _contracts.ContainsKey(moduleName);

    public void RemoveContract(string moduleName) => _contracts.TryRemove(moduleName, out _);

    public void ClearAll() => _contracts.Clear();
}
