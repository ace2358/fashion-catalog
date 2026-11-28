using FashionCatalog.Application.Features.Products;
using FashionCatalog.Domain.Enums;
using FluentValidation.TestHelper;

namespace FashionCatalog.Api.Tests.Unit;

public sealed class CreateProductRequestValidatorTests
{
    private readonly CreateProductRequestValidator _validator = new();

    private static CreateVariantRequest Variant(string sku = "SKU-1", string size = "M", string color = "Red", decimal price = 100m) =>
        new(sku, size, color, price, Stock: 1);

    private static CreateProductRequest Request(params CreateVariantRequest[] variants) =>
        new("Áo thun basic", Guid.NewGuid(), variants.Length > 0 ? variants : [Variant()], Status: ProductStatus.Draft);

    [Fact]
    public void Validate_ValidRequest_HasNoErrors()
    {
        var result = _validator.TestValidate(Request(Variant("SKU-1", "M"), Variant("SKU-2", "L")));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("X")]                 // shorter than 2
    [InlineData("!!")]                // no letter or digit, so no slug
    public void Validate_InvalidName_HasNameError(string name)
    {
        var result = _validator.TestValidate(Request() with { Name = name });

        result.ShouldHaveValidationErrorFor(request => request.Name);
    }

    [Fact]
    public void Validate_NoVariants_HasVariantsError()
    {
        var result = _validator.TestValidate(Request() with { Variants = [] });

        result.ShouldHaveValidationErrorFor(request => request.Variants);
    }

    [Theory]
    [InlineData(-1)]       // negative
    [InlineData(10.123)]   // more than 2 decimals
    public void Validate_InvalidPrice_HasPriceError(double price)
    {
        var result = _validator.TestValidate(Request(Variant(price: (decimal)price)));

        result.ShouldHaveValidationErrorFor("Variants[0].Price");
    }

    [Theory]
    [InlineData("AB")]            // too short
    [InlineData("bad sku!")]      // lower case, space, "!"
    public void Validate_InvalidSku_HasSkuError(string sku)
    {
        var result = _validator.TestValidate(Request(Variant(sku)));

        result.ShouldHaveValidationErrorFor("Variants[0].Sku");
    }

    [Fact]
    public void Validate_DuplicateSkuInRequest_FlagsSecondVariant()
    {
        var result = _validator.TestValidate(Request(Variant("SKU-1", "M"), Variant("SKU-1", "L")));

        result.ShouldHaveValidationErrorFor("Variants[1].Sku");
    }

    [Fact]
    public void Validate_DuplicateSizeColorIgnoringCase_FlagsSecondVariant()
    {
        var result = _validator.TestValidate(Request(Variant("SKU-1", "M", "Red"), Variant("SKU-2", "m", "RED")));

        result.ShouldHaveValidationErrorFor("Variants[1].Color");
    }
}
