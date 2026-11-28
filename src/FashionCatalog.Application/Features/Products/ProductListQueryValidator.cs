using FashionCatalog.Domain.Entities;
using FluentValidation;

namespace FashionCatalog.Application.Features.Products;

public sealed class ProductListQueryValidator : AbstractValidator<ProductListQuery>
{
    public ProductListQueryValidator()
    {
        RuleFor(query => query.Q).MaximumLength(Product.NameMaxLength);
        RuleFor(query => query.Status).IsInEnum();
        RuleFor(query => query.MinPrice).GreaterThanOrEqualTo(0);
        RuleFor(query => query.MaxPrice)
            .GreaterThanOrEqualTo(0)
            .GreaterThanOrEqualTo(query => query.MinPrice).When(query => query.MinPrice is not null)
            .WithMessage("maxPrice must be greater than or equal to minPrice.");
        RuleFor(query => query.Size).MaximumLength(ProductVariant.SizeMaxLength);
        RuleFor(query => query.Color).MaximumLength(ProductVariant.ColorMaxLength);

        RuleFor(query => query.Sort)
            .Must(sort => ProductListQuery.SortOptions.Contains(sort))
            .WithMessage($"Sort must be one of: {string.Join(", ", ProductListQuery.SortOptions)}.");
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, ProductListQuery.MaxPageSize);
    }
}
