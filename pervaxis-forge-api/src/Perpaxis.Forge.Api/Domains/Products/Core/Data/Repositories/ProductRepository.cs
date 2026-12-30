/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

using Microsoft.EntityFrameworkCore;
using Perpaxis.Fit.FiatPuntoApi.Platform.Data;
using Perpaxis.Forge.Reference.Domains.Products.Core.Data.Entities;

namespace Perpaxis.Forge.Reference.Domains.Products.Core.Data.Repositories;

public class ProductRepository(FiatPuntoApiServiceDbContext dbContext) : IProductRepository
{
    public async Task<Product?> GetByIdAsync(string id)
    {
        return await dbContext.Set<Product>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<Product?> GetBySkuAsync(string sku)
    {
        return await dbContext.Set<Product>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Sku == sku);
    }

    public async Task<(List<Product> Items, int Total)> GetPaginatedAsync(int offset, int limit)
    {
        var query = dbContext.Set<Product>().AsNoTracking();

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();

        return (items, total);
    }

    public async Task<Product> CreateAsync(Product product)
    {
        product.Id = Guid.NewGuid().ToString();
        product.CreatedAt = DateTime.UtcNow;
        product.UpdatedAt = DateTime.UtcNow;

        dbContext.Set<Product>().Add(product);
        await dbContext.SaveChangesAsync();

        return product;
    }

    public async Task<Product> UpdateAsync(Product product)
    {
        product.UpdatedAt = DateTime.UtcNow;

        dbContext.Set<Product>().Update(product);
        await dbContext.SaveChangesAsync();

        return product;
    }

    public async Task DeleteAsync(string id)
    {
        var product = await GetByIdAsync(id);
        if (product is not null)
        {
            dbContext.Set<Product>().Remove(product);
            await dbContext.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(string id)
    {
        return await dbContext.Set<Product>()
            .AsNoTracking()
            .AnyAsync(x => x.Id == id);
    }
}
