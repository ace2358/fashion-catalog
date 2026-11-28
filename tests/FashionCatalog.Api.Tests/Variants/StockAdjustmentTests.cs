using System.Net;
using FashionCatalog.Api.Tests.Infrastructure;
using FashionCatalog.Application.Features.Products;
using FashionCatalog.Application.Features.Variants;
using FashionCatalog.Domain.Enums;
using FluentAssertions;

namespace FashionCatalog.Api.Tests.Variants;

[Collection(ApiCollection.Name)]
public sealed class StockAdjustmentTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task AdjustStock_With100ParallelDecrementsOnStock10_Exactly10SucceedAndStockIsZero()
    {
        // Arrange
        var (product, _) = await _client.CreateProductAsync(
            TestData.Product(factory.CategoryId, ProductStatus.Active, TestData.Variant(stock: 10)));
        var variantId = product.Variants[0].Id;

        // Act: 100 requests at the same time, each taking one item
        var responses = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ =>
            _client.PostJsonAsync($"/api/v1/variants/{variantId}/stock-adjustments",
                new StockAdjustmentRequest(-1, "Concurrent sale"))));

        // Assert: no overselling, no lost update
        responses.Count(response => response.StatusCode == HttpStatusCode.OK).Should().Be(10);
        responses.Count(response => response.StatusCode == HttpStatusCode.UnprocessableEntity).Should().Be(90);

        var rejected = responses.First(response => response.StatusCode == HttpStatusCode.UnprocessableEntity);
        (await rejected.ReadProblemAsync()).Code().Should().Be("stock.insufficient");

        var reloaded = await (await _client.GetAsync($"/api/v1/products/{product.Id}")).ReadAsync<ProductDto>();
        reloaded.Variants[0].Stock.Should().Be(0);
    }

    [Fact]
    public async Task AdjustStock_BelowZero_Returns422WithCurrentStock()
    {
        // Arrange
        var (product, _) = await _client.CreateProductAsync(
            TestData.Product(factory.CategoryId, ProductStatus.Active, TestData.Variant(stock: 3)));

        // Act
        var response = await _client.PostJsonAsync($"/api/v1/variants/{product.Variants[0].Id}/stock-adjustments",
            new StockAdjustmentRequest(-5, "Order larger than stock"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var problem = await response.ReadProblemAsync();
        problem.Code().Should().Be("stock.insufficient");
        problem.GetProperty("currentStock").GetInt32().Should().Be(3);
    }

    [Fact]
    public async Task GetProduct_AfterStockAdjustment_ShowsNewStock()
    {
        // Arrange: the product page is cached after the first GET
        var (product, _) = await _client.CreateProductAsync(
            TestData.Product(factory.CategoryId, ProductStatus.Active, TestData.Variant(stock: 10)));
        await _client.GetAsync($"/api/v1/products/{product.Id}");

        // Act
        var adjust = await _client.PostJsonAsync($"/api/v1/variants/{product.Variants[0].Id}/stock-adjustments",
            new StockAdjustmentRequest(-4, "Sale"));
        var reloaded = await (await _client.GetAsync($"/api/v1/products/{product.Id}")).ReadAsync<ProductDto>();

        // Assert: the stock write invalidated the cached product
        adjust.StatusCode.Should().Be(HttpStatusCode.OK);
        (await adjust.ReadAsync<StockAdjustmentResponse>()).Stock.Should().Be(6);
        reloaded.Variants[0].Stock.Should().Be(6);
    }
}
