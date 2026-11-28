using FashionCatalog.Application.Features.Categories;
using FashionCatalog.Application.Features.Images;
using FashionCatalog.Application.Features.Products;
using FashionCatalog.Application.Features.Variants;
using FluentValidation;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace FashionCatalog.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Every AbstractValidator<T> in this assembly; services call them explicitly.
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        // In-memory HybridCache (Redis can be plugged in later as the distributed level).
        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(10),
                LocalCacheExpiration = TimeSpan.FromMinutes(10),
            };
        });

        // Feature services: concrete classes, no interfaces (only one implementation, nothing to swap).
        services.AddScoped<ProductService>();
        services.AddScoped<VariantService>();
        services.AddScoped<ImageService>();
        services.AddScoped<CategoryService>();

        return services;
    }
}
