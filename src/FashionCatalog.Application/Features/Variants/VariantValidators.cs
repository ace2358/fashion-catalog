using FashionCatalog.Domain.Entities;
using FluentValidation;

namespace FashionCatalog.Application.Features.Variants;

public sealed class UpdateVariantRequestValidator : AbstractValidator<UpdateVariantRequest>
{
    public UpdateVariantRequestValidator()
    {
        RuleFor(request => request.Size).NotEmpty().MaximumLength(ProductVariant.SizeMaxLength);
        RuleFor(request => request.Color).NotEmpty().MaximumLength(ProductVariant.ColorMaxLength);
        RuleFor(request => request.Price)
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Price can have at most 2 decimal places.");
    }
}

public sealed class StockAdjustmentRequestValidator : AbstractValidator<StockAdjustmentRequest>
{
    public const int MaxDelta = 10_000;
    public const int ReasonMaxLength = 200;

    public StockAdjustmentRequestValidator()
    {
        RuleFor(request => request.Delta)
            .NotEqual(0).WithMessage("Delta cannot be 0.")
            .InclusiveBetween(-MaxDelta, MaxDelta);
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(ReasonMaxLength);
    }
}
