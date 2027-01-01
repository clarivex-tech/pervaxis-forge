// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>Generates the Angular half of a module from the BFF contract.</summary>
public interface IUiModuleGeneratorService
{
    Task<byte[]> GenerateUiModuleAsync(TemplateModel model, ApiContract contract, CancellationToken cancellationToken = default);

    /// <summary>Throws <see cref="ArgumentException"/> when the contract is missing a required section.</summary>
    bool ValidateApiContract(ApiContract contract);
}