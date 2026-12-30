// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Perpaxis.Forge.Contracts.V1;
using Perpaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

namespace Perpaxis.Forge.Api.Domains.ModuleGenerator;

/// <summary>
/// Module orchestrator for module generation feature.
/// Registers BFF and UI module generation services with dependency injection.
/// </summary>
public sealed class ModuleGeneratorModule : IDomainModule
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IBffModuleGeneratorService, BffModuleGeneratorService>();
        services.AddScoped<IUiModuleGeneratorService, UiModuleGeneratorService>();
        services.AddScoped<IModuleGeneratorContractService, ModuleGeneratorContractService>();
    }
}
