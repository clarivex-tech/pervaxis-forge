// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

/// <summary>Generates the C# half of a module and the API contract the UI half is built from.</summary>
public interface IBffModuleGeneratorService
{
    /// <summary>Builds the API contract (endpoints, DTO shapes, pagination, errors) for the module.</summary>
    ApiContract BuildContract(TemplateModel model);

    /// <summary>Renders the BFF files, the contract JSON, a manifest and a README into one ZIP.</summary>
    Task<byte[]> GenerateBffModuleAsync(TemplateModel model, ApiContract contract, CancellationToken cancellationToken = default);
}