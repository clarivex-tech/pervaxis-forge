/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

using Perpaxis.Forge.Reference.Domains.Products.Core.Contracts;
using Perpaxis.Forge.Reference.Domains.Products.Core.Data.Entities;
using Perpaxis.Forge.Reference.Domains.Products.Core.Data.Repositories;

namespace Perpaxis.Forge.Reference.Domains.Products.Core.Services;

public class ProductService(IProductRepository repository) : IProductService
{
    public async Task<ProductResponse> GetProductAsync(string id)
    {
        var product = await repository.GetByIdAsync(id);
        if (product is null)
        {
            throw new KeyNotFoundException($"Product with ID {id} not found");
        }

        return MapToResponse(product);
    }

    public async Task<ProductPageResponse> GetProductsAsync(int offset, int limit)
    {
        var (items, total) = await repository.GetPaginatedAsync(offset, limit);

        return new ProductPageResponse(
            items.Select(MapToResponse).ToList(),
            total,
            offset,
            limit
        );
    }

    public async Task<ProductResponse> CreateProductAsync(CreateProductRequest request)
    {
        var existingSku = await repository.GetBySkuAsync(request.Sku);
        if (existingSku is not null)
        {
            throw new InvalidOperationException($"Product with SKU {request.Sku} already exists");
        }

        var product = new Product
        {
            Name = request.Name,
            Sku = request.Sku,
            Description = request.Description,
            Price = request.Price,
            Category = request.Category,
            Stock = request.Stock,
            Status = request.Status,
            Supplier = request.Supplier,
        };

        var created = await repository.CreateAsync(product);
        return MapToResponse(created);
    }

    public async Task<ProductResponse> UpdateProductAsync(string id, UpdateProductRequest request)
    {
        var product = await repository.GetByIdAsync(id);
        if (product is null)
        {
            throw new KeyNotFoundException($"Product with ID {id} not found");
        }

        if (!string.IsNullOrEmpty(request.Name))
        {
            product.Name = request.Name;
        }

        if (request.Price.HasValue)
        {
            product.Price = request.Price.Value;
        }

        if (!string.IsNullOrEmpty(request.Category))
        {
            product.Category = request.Category;
        }

        if (request.Stock.HasValue)
        {
            product.Stock = request.Stock.Value;
        }

        if (!string.IsNullOrEmpty(request.Status))
        {
            product.Status = request.Status;
        }

        if (!string.IsNullOrEmpty(request.Description))
        {
            product.Description = request.Description;
        }

        if (!string.IsNullOrEmpty(request.Supplier))
        {
            product.Supplier = request.Supplier;
        }

        var updated = await repository.UpdateAsync(product);
        return MapToResponse(updated);
    }

    public async Task DeleteProductAsync(string id)
    {
        var exists = await repository.ExistsAsync(id);
        if (!exists)
        {
            throw new KeyNotFoundException($"Product with ID {id} not found");
        }

        await repository.DeleteAsync(id);
    }

    private static ProductResponse MapToResponse(Product product)
    {
        return new ProductResponse(
            product.Id,
            product.Name,
            product.Sku,
            product.Description,
            product.Price,
            product.Category,
            product.Stock,
            product.Status,
            product.Supplier,
            product.CreatedAt,
            product.UpdatedAt
        );
    }
}
