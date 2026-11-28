using FashionCatalog.Domain.Entities;
using FluentValidation;

namespace FashionCatalog.Application.Features.Products;

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(request => request.Name).ValidProductName();
        RuleFor(request => request.Description).MaximumLength(Product.DescriptionMaxLength);
        RuleFor(request => request.Brand).MaximumLength(Product.BrandMaxLength);
        RuleFor(request => request.CategoryId).NotEmpty();
        RuleFor(request => request.Status).IsInEnum();
        RuleFor(request => request.Attributes).ValidAttributes();
    }
}
