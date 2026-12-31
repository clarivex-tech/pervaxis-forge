// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator;

internal static class ModuleGeneratorServiceCollectionExtensions
{
    internal static IServiceCollection AddModuleGenerator(this IServiceCollection services)
    {
        services.AddSingleton<IModuleGeneratorContractService, ModuleGeneratorContractService>();
        services.AddScoped<IBffModuleGeneratorService, BffModuleGeneratorService>();
        services.AddScoped<IUiModuleGeneratorService, UiModuleGeneratorService>();
        return services;
    }
}