/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

namespace Perpaxis.Forge.Reference.Domains.Products.Core.Contracts;

public record ProductPageResponse(
    List<ProductResponse> Data,
    int Total,
    int Offset,
    int Limit
);
