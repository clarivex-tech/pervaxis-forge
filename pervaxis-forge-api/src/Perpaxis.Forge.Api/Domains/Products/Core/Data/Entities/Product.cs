/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

namespace Perpaxis.Forge.Reference.Domains.Products.Core.Data.Entities;

public class Product
{
    public string Id { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Sku { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public string Category { get; set; } = null!;

    public int Stock { get; set; }

    public string Status { get; set; } = null!;

    public string? Supplier { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
