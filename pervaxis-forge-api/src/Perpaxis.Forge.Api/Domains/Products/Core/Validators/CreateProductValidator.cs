/**
 * Copyright (c) 2026 Clarivex Inc. All Rights Reserved.
 * See LICENSE file in the project root for license information.
 */

using FluentValidation;
using Perpaxis.Forge.Reference.Domains.Products.Core.Contracts;

namespace Perpaxis.Forge.Reference.Domains.Products.Core.Validators;

public class CreateProductValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Product name is required")
            .MaximumLength(150)
            .WithMessage("Product name must not exceed 150 characters");

        RuleFor(x => x.Sku)
            .NotEmpty()
            .WithMessage("SKU is required")
            .MaximumLength(50)
            .WithMessage("SKU must not exceed 50 characters");

        RuleFor(x => x.Price)
            .GreaterThan(0.01m)
            .WithMessage("Price must be greater than 0.01")
            .LessThanOrEqualTo(999999.99m)
            .WithMessage("Price must not exceed 999999.99");

        RuleFor(x => x.Category)
            .NotEmpty()
            .WithMessage("Category is required")
            .MaximumLength(100)
            .WithMessage("Category must not exceed 100 characters");

        RuleFor(x => x.Stock)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Stock cannot be negative");

        RuleFor(x => x.Status)
            .NotEmpty()
            .WithMessage("Status is required")
            .Must(x => new[] { "active", "inactive", "discontinued" }.Contains(x.ToLower()))
            .WithMessage("Status must be 'active', 'inactive', or 'discontinued'");

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .WithMessage("Description must not exceed 1000 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.Supplier)
            .MaximumLength(100)
            .WithMessage("Supplier must not exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.Supplier));
    }
}
