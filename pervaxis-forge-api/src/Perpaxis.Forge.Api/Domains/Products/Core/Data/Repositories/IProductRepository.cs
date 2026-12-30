/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

using Perpaxis.Forge.Reference.Domains.Products.Core.Data.Entities;

namespace Perpaxis.Forge.Reference.Domains.Products.Core.Data.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(string id);

    Task<Product?> GetBySkuAsync(string sku);

    Task<(List<Product> Items, int Total)> GetPaginatedAsync(int offset, int limit);

    Task<Product> CreateAsync(Product product);

    Task<Product> UpdateAsync(Product product);

    Task DeleteAsync(string id);

    Task<bool> ExistsAsync(string id);
}
