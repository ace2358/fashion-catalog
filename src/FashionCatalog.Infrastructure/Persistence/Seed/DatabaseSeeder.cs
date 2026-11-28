using System.Text.Json;
using FashionCatalog.Domain.Entities;
using FashionCatalog.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FashionCatalog.Infrastructure.Persistence.Seed;

/// <summary>
/// Demo data for local development: 2 top-level and 4 leaf categories, 12 products with 2-4 variants.
/// Idempotent: does nothing if any category already exists. Brands are fictional.
/// </summary>
internal static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext, ILogger logger, CancellationToken cancellationToken)
    {
        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Seed skipped: database already has data");
            return;
        }

        var men = new Category { Name = "Men", Slug = "men" };
        var women = new Category { Name = "Women", Slug = "women" };
        var shirts = new Category { Name = "Shirts", Slug = "men-shirts", Parent = men };
        var trousers = new Category { Name = "Trousers", Slug = "men-trousers", Parent = men };
        var dresses = new Category { Name = "Dresses", Slug = "women-dresses", Parent = women };
        var skirts = new Category { Name = "Skirts", Slug = "women-skirts", Parent = women };
        Category[] categories = [men, women, shirts, trousers, dresses, skirts];

        var products = CreateProducts(shirts, trousers, dresses, skirts);

        dbContext.Categories.AddRange(categories);
        dbContext.Products.AddRange(products);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {CategoryCount} categories and {ProductCount} products",
            categories.Length, products.Length);
    }

    /// <summary>The demo catalogue: 3 products per leaf category.</summary>
    private static Product[] CreateProducts(Category shirts, Category trousers, Category dresses, Category skirts)
    {
        return
        [
            // ---- Men > Shirts ----
            CreateProduct("Áo sơ mi Oxford trắng", "ao-so-mi-oxford-trang", "Saigon Thread", shirts,
                ProductStatus.Active, """{"material":"cotton","fit":"regular"}""",
                "Áo sơ mi vải Oxford dày dặn, phù hợp đi làm và đi chơi.",
                Variant("SST-OXF-WHT-S", "S", "White", 459_000m, 25),
                Variant("SST-OXF-WHT-M", "M", "White", 459_000m, 40),
                Variant("SST-OXF-WHT-L", "L", "White", 459_000m, 18)),
            CreateProduct("Linen Short-Sleeve Shirt", "linen-short-sleeve-shirt", "Hanoi Linen Co.", shirts,
                ProductStatus.Active, """{"material":"linen","fit":"relaxed","season":"summer"}""",
                "Breathable linen shirt for hot days.",
                Variant("HLC-LSS-BEI-M", "M", "Beige", 529_000m, 12),
                Variant("HLC-LSS-BEI-L", "L", "Beige", 529_000m, 9),
                Variant("HLC-LSS-NAV-M", "M", "Navy", 529_000m, 15)),
            CreateProduct("Áo sơ mi kẻ caro flannel", "ao-so-mi-ke-caro-flannel", "Saigon Thread", shirts,
                ProductStatus.Draft, """{"material":"flannel","pattern":"check"}""",
                "Áo flannel kẻ caro cho mùa thu đông (đang chuẩn bị mở bán).",
                Variant("SST-FLN-RED-M", "M", "Red", 499_000m, 0),
                Variant("SST-FLN-RED-L", "L", "Red", 499_000m, 0)),

            // ---- Men > Trousers ----
            CreateProduct("Quần kaki slim fit", "quan-kaki-slim-fit", "Mekong Denim", trousers,
                ProductStatus.Active, """{"material":"cotton twill","fit":"slim"}""",
                "Quần kaki co giãn nhẹ, form ôm vừa.",
                Variant("MKD-KHK-BEI-30", "30", "Beige", 549_000m, 20),
                Variant("MKD-KHK-BEI-31", "31", "Beige", 549_000m, 14),
                Variant("MKD-KHK-BEI-32", "32", "Beige", 549_000m, 22)),
            CreateProduct("Straight-Leg Denim Jeans", "straight-leg-denim-jeans", "Mekong Denim", trousers,
                ProductStatus.Active, """{"material":"denim","fit":"straight","stretch":true}""",
                "Classic indigo jeans with a little stretch.",
                Variant("MKD-JNS-IND-30", "30", "Indigo", 699_000m, 10),
                Variant("MKD-JNS-IND-32", "32", "Indigo", 699_000m, 7),
                Variant("MKD-JNS-IND-34", "34", "Indigo", 699_000m, 0)),
            CreateProduct("Quần tây âu xám", "quan-tay-au-xam", "Lotus Atelier", trousers,
                ProductStatus.Archived, """{"material":"wool blend","fit":"tailored"}""",
                "Quần tây công sở, mẫu cũ đã ngừng kinh doanh.",
                Variant("LTA-TRS-GRY-30", "30", "Grey", 890_000m, 3),
                Variant("LTA-TRS-GRY-32", "32", "Grey", 890_000m, 1)),

            // ---- Women > Dresses ----
            CreateProduct("Đầm lụa hoa nhí", "dam-lua-hoa-nhi", "Lotus Atelier", dresses,
                ProductStatus.Active, """{"material":"silk","pattern":"floral","length":"midi"}""",
                "Đầm lụa dáng midi, họa tiết hoa nhí nhẹ nhàng.",
                Variant("LTA-DRS-FLR-S", "S", "Floral", 1_290_000m, 6),
                Variant("LTA-DRS-FLR-M", "M", "Floral", 1_290_000m, 8),
                Variant("LTA-DRS-FLR-L", "L", "Floral", 1_290_000m, 4)),
            CreateProduct("Linen Wrap Dress", "linen-wrap-dress", "Hanoi Linen Co.", dresses,
                ProductStatus.Active, """{"material":"linen","length":"maxi"}""",
                "Maxi wrap dress in washed linen.",
                Variant("HLC-WRP-OLV-S", "S", "Olive", 899_000m, 5),
                Variant("HLC-WRP-OLV-M", "M", "Olive", 899_000m, 9),
                Variant("HLC-WRP-WHT-M", "M", "White", 899_000m, 11)),
            CreateProduct("Váy suông công sở", "vay-suong-cong-so", "Lotus Atelier", dresses,
                ProductStatus.Active, """{"material":"polyester","occasion":"office"}""",
                "Váy suông thanh lịch cho môi trường công sở.",
                Variant("LTA-SFT-BLK-S", "S", "Black", 650_000m, 15),
                Variant("LTA-SFT-BLK-M", "M", "Black", 650_000m, 20),
                Variant("LTA-SFT-BLK-L", "L", "Black", 650_000m, 12),
                Variant("LTA-SFT-BLK-XL", "XL", "Black", 650_000m, 0, isActive: false)),

            // ---- Women > Skirts ----
            CreateProduct("Chân váy chữ A", "chan-vay-chu-a", "Saigon Thread", skirts,
                ProductStatus.Active, """{"material":"cotton","length":"knee"}""",
                "Chân váy chữ A dài qua gối, dễ phối đồ.",
                Variant("SST-ALN-NAV-S", "S", "Navy", 390_000m, 18),
                Variant("SST-ALN-NAV-M", "M", "Navy", 390_000m, 21)),
            CreateProduct("Pleated Midi Skirt", "pleated-midi-skirt", "Lotus Atelier", skirts,
                ProductStatus.Active, """{"material":"chiffon","length":"midi"}""",
                "Flowing pleated skirt in soft chiffon.",
                Variant("LTA-PLT-CRM-S", "S", "Cream", 590_000m, 7),
                Variant("LTA-PLT-CRM-M", "M", "Cream", 590_000m, 10),
                Variant("LTA-PLT-CRM-L", "L", "Cream", 590_000m, 6)),
            CreateProduct("Chân váy jean ngắn", "chan-vay-jean-ngan", "Mekong Denim", skirts,
                ProductStatus.Active, """{"material":"denim","length":"mini"}""",
                "Chân váy jean ngắn năng động.",
                Variant("MKD-DSK-LBL-S", "S", "Light Blue", 420_000m, 13),
                Variant("MKD-DSK-LBL-M", "M", "Light Blue", 420_000m, 16)),
        ];
    }

    private static Product CreateProduct(
        string name, string slug, string brand, Category category, ProductStatus status,
        string attributesJson, string description, params ProductVariant[] variants)
    {
        var product = new Product
        {
            Name = name,
            Slug = slug,
            Brand = brand,
            Description = description,
            Category = category,
            Status = status,
            Attributes = JsonDocument.Parse(attributesJson),
        };
        product.Variants.AddRange(variants);
        return product;
    }

    private static ProductVariant Variant(
        string sku, string size, string color, decimal price, int stock, bool isActive = true) => new()
    {
        Sku = sku,
        Size = size,
        Color = color,
        Price = price,
        Stock = stock,
        IsActive = isActive,
    };
}
