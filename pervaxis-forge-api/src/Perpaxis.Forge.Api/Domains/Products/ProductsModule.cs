/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Perpaxis.Forge.Contracts.V1;
using Perpaxis.Forge.Reference.Domains.Products.Core.Data.Repositories;
using Perpaxis.Forge.Reference.Domains.Products.Core.Services;
using Perpaxis.Forge.Reference.Domains.Products.Core.Validators;

namespace Perpaxis.Forge.Reference.Domains.Products;

public sealed class ProductsModule : IDomainModule
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        // Services
        services.AddScoped<IProductService, ProductService>();

        // Repositories
        services.AddScoped<IProductRepository, ProductRepository>();

        // Validators
        services.AddScoped<CreateProductValidator>();
        services.AddScoped<UpdateProductValidator>();
    }
}
