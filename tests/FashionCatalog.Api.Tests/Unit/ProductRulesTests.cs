using FashionCatalog.Application.Common;
using FashionCatalog.Domain.Entities;
using FashionCatalog.Domain.Enums;
using FluentAssertions;

namespace FashionCatalog.Api.Tests.Unit;

/// <summary>Domain rules and helpers that need no database.</summary>
public sealed class ProductRulesTests
{
    private static Product ProductWith(params ProductVariant[] variants)
    {
        var product = new Product { Name = "Tee", Slug = "tee" };
        product.Variants.AddRange(variants);
        return product;
    }

    private static ProductVariant Variant(string size, string color, bool isActive = true) =>
        new() { Sku = $"SKU-{size}-{color}", Size = size, Color = color, Price = 1, IsActive = isActive };

    [Fact]
    public void CanHaveStatus_ActiveWithoutActiveVariant_ReturnsFalse()
    {
        var product = ProductWith(Variant("M", "Red", isActive: false));

        product.CanHaveStatus(ProductStatus.Active).Should().BeFalse();
        product.CanHaveStatus(ProductStatus.Draft).Should().BeTrue();
    }

    [Fact]
    public void CanHaveStatus_ActiveWithOneActiveVariant_ReturnsTrue()
    {
        var product = ProductWith(Variant("M", "Red", isActive: false), Variant("L", "Red"));

        product.CanHaveStatus(ProductStatus.Active).Should().BeTrue();
    }

    [Fact]
    public void HasVariantWith_SameSizeAndColorIgnoringCase_ReturnsTrueExceptForItself()
    {
        var red = Variant("M", "Red");
        var product = ProductWith(red);

        product.HasVariantWith("m", "RED").Should().BeTrue();
        product.HasVariantWith("M", "Red", exceptVariantId: red.Id).Should().BeFalse();
    }

    [Theory]
    [InlineData("Áo sơ mi Oxford trắng", "ao-so-mi-oxford-trang")]
    [InlineData("Đầm lụa hoa nhí", "dam-lua-hoa-nhi")]          // "đ" is not a letter + accent, handled separately
    [InlineData("  Linen   Shirt -- 2026! ", "linen-shirt-2026")]
    public void SlugGenerator_Generate_RemovesDiacriticsAndPunctuation(string name, string expected)
    {
        SlugGenerator.Generate(name, Product.SlugMaxLength).Should().Be(expected);
    }
}
