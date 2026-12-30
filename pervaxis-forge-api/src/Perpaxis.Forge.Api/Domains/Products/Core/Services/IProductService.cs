/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

using Perpaxis.Forge.Reference.Domains.Products.Core.Contracts;
using Perpaxis.Forge.Reference.Domains.Products.Core.Data.Entities;

namespace Perpaxis.Forge.Reference.Domains.Products.Core.Services;

public interface IProductService
{
    Task<ProductResponse> GetProductAsync(string id);

    Task<ProductPageResponse> GetProductsAsync(int offset, int limit);

    Task<ProductResponse> CreateProductAsync(CreateProductRequest request);

    Task<ProductResponse> UpdateProductAsync(string id, UpdateProductRequest request);

    Task DeleteProductAsync(string id);
}
