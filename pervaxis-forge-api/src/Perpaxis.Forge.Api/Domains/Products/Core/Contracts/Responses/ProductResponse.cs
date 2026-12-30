/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

namespace Perpaxis.Forge.Reference.Domains.Products.Core.Contracts;

public record ProductResponse(
    string Id,
    string Name,
    string Sku,
    string? Description,
    decimal Price,
    string Category,
    int Stock,
    string Status,
    string? Supplier,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
