using FashionCatalog.Domain.Entities;
using FluentValidation;

namespace FashionCatalog.Application.Features.Products;

/// <summary>Input rules for POST /products. Rules that need the database (category exists, SKU free) are in ProductService.</summary>
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public const int MaxVariants = 50;

    public CreateProductRequestValidator()
    {
        RuleFor(request => request.Name).ValidProductName();
        RuleFor(request => request.Description).MaximumLength(Product.DescriptionMaxLength);
        RuleFor(request => request.Brand).MaximumLength(Product.BrandMaxLength);
        RuleFor(request => request.CategoryId).NotEmpty();
        RuleFor(request => request.Status).IsInEnum();
        RuleFor(request => request.Attributes).ValidAttributes();

        RuleFor(request => request.Variants)
            .NotEmpty().WithMessage("A product needs at least one variant.")
            .Must(variants => variants.Count <= MaxVariants).WithMessage($"A product can have at most {MaxVariants} variants.")
            .Custom(CheckForDuplicates);

        RuleForEach(request => request.Variants)
            .NotNull()
            .SetValidator(new CreateVariantRequestValidator());
    }

    /// <summary>Two variants in the same request may not share a SKU or a size/colour pair.</summary>
    private static void CheckForDuplicates(
        IReadOnlyList<CreateVariantRequest> variants, ValidationContext<CreateProductRequest> context)
    {
        var skus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sizeColors = new HashSet<(string, string)>();

        for (var index = 0; index < variants.Count; index++)
        {
            var variant = variants[index];
            if (variant is null)
            {
                continue; // reported by RuleForEach(...).NotNull()
            }

            if (!skus.Add(variant.Sku))
            {
                context.AddFailure($"Variants[{index}].Sku", "This SKU is used by another variant in the request.");
            }

            if (!sizeColors.Add((variant.Size.ToUpperInvariant(), variant.Color.ToUpperInvariant())))
            {
                context.AddFailure($"Variants[{index}].Color", "Another variant in the request has the same size and colour.");
            }
        }
    }
}

public sealed class CreateVariantRequestValidator : AbstractValidator<CreateVariantRequest>
{
    public CreateVariantRequestValidator()
    {
        RuleFor(variant => variant.Sku)
            .NotEmpty()
            .Length(ProductVariant.SkuMinLength, ProductVariant.SkuMaxLength)
            .Matches("^[A-Z0-9-]+$").WithMessage("SKU may only contain letters A-Z, digits and '-'.");
        RuleFor(variant => variant.Size).NotEmpty().MaximumLength(ProductVariant.SizeMaxLength);
        RuleFor(variant => variant.Color).NotEmpty().MaximumLength(ProductVariant.ColorMaxLength);
        RuleFor(variant => variant.Price)
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Price can have at most 2 decimal places.");
        RuleFor(variant => variant.Stock).GreaterThanOrEqualTo(0);
    }
}
