using System.Text.Json;
using FashionCatalog.Application.Common;
using FashionCatalog.Domain.Entities;
using FluentValidation;

namespace FashionCatalog.Application.Features.Products;

/// <summary>Rules shared by the create and update validators.</summary>
internal static class ProductRules
{
    public const int MaxAttributes = 50;
    public const int MaxAttributeKeyLength = 50;

    public static IRuleBuilderOptions<T, string> ValidProductName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .Length(Product.NameMinLength, Product.NameMaxLength)
            // The slug is built from the name, so the name needs at least one letter or digit.
            .Must(name => SlugGenerator.Generate(name, Product.SlugMaxLength).Length > 0)
            .WithMessage("Name must contain at least one letter or digit.");

    public static IRuleBuilderOptions<T, Dictionary<string, JsonElement>?> ValidAttributes<T>(
        this IRuleBuilder<T, Dictionary<string, JsonElement>?> rule) =>
        rule.Must(attributes => attributes is null
                                || (attributes.Count <= MaxAttributes
                                    && attributes.Keys.All(key => !string.IsNullOrWhiteSpace(key)
                                                                  && key.Length <= MaxAttributeKeyLength)))
            .WithMessage($"Attributes: at most {MaxAttributes} keys, each 1-{MaxAttributeKeyLength} characters.");
}
