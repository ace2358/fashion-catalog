using System.Net;
using FashionCatalog.Api.Tests.Infrastructure;
using FashionCatalog.Application.Features.Products;
using FashionCatalog.Domain.Enums;
using FluentAssertions;

namespace FashionCatalog.Api.Tests.Products;

[Collection(ApiCollection.Name)]
public sealed class ProductsApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task CreateProduct_WithValidRequest_Returns201WithLocationAndETag()
    {
        // Arrange
        var request = TestData.Product(factory.CategoryId, ProductStatus.Active,
            TestData.Variant(size: "M"), TestData.Variant(size: "L"));

        // Act
        var response = await _client.PostJsonAsync("/api/v1/products", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var product = await response.ReadAsync<ProductDto>();
        response.Headers.Location!.AbsolutePath.Should().Be($"/api/v1/products/{product.Id}");
        response.Headers.ETag!.Tag.Should().Be($"\"{product.Version}\"");
        product.Variants.Should().HaveCount(2);
        product.Status.Should().Be(ProductStatus.Active);
    }

    [Fact]
    public async Task UpdateProduct_TwiceWithSameETag_FirstReturns200SecondReturns412()
    {
        // Arrange: two clients loaded the same version
        var (product, etag) = await _client.CreateProductAsync(TestData.Product(factory.CategoryId));
        var update = new UpdateProductRequest(product.Name + " v2", factory.CategoryId, ProductStatus.Active);

        // Act
        var first = await _client.PutJsonAsync($"/api/v1/products/{product.Id}", update, ifMatch: etag);
        var second = await _client.PutJsonAsync($"/api/v1/products/{product.Id}", update with { Name = product.Name + " v3" }, ifMatch: etag);

        // Assert
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        first.Headers.ETag!.Tag.Should().NotBe(etag);
        second.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
        (await second.ReadProblemAsync()).Code().Should().Be("product.concurrency_conflict");
    }

    [Fact]
    public async Task UpdateProduct_WithoutIfMatch_Returns428()
    {
        // Arrange
        var (product, _) = await _client.CreateProductAsync(TestData.Product(factory.CategoryId));
        var update = new UpdateProductRequest(product.Name, factory.CategoryId, ProductStatus.Draft);

        // Act
        var response = await _client.PutJsonAsync($"/api/v1/products/{product.Id}", update);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.PreconditionRequired);
        (await response.ReadProblemAsync()).Code().Should().Be("request.if_match_required");
    }

    [Fact]
    public async Task CreateProduct_WithSkuOfExistingVariant_Returns409WithField()
    {
        // Arrange
        var sku = $"DUP-{TestData.Unique()}";
        await _client.CreateProductAsync(TestData.Product(factory.CategoryId, ProductStatus.Active, TestData.Variant(sku)));
        var second = TestData.Product(factory.CategoryId, ProductStatus.Active, TestData.Variant(sku));

        // Act
        var response = await _client.PostJsonAsync("/api/v1/products", second);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await response.ReadProblemAsync();
        problem.Code().Should().Be("sku.duplicate");
        problem.GetProperty("field").GetString().Should().Be("variants[0].sku");
    }

    [Fact]
    public async Task CreateProduct_WithNegativePriceAndDuplicateSizeColor_Returns400WithFieldErrors()
    {
        // Arrange: variant 0 has a negative price; variant 1 repeats size M / colour red (case ignored)
        var request = TestData.Product(factory.CategoryId, ProductStatus.Draft,
            TestData.Variant(size: "M", color: "Red", price: -1m),
            TestData.Variant(size: "M", color: "red"));

        // Act
        var response = await _client.PostJsonAsync("/api/v1/products", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.ReadProblemAsync();
        problem.Code().Should().Be("validation.failed");
        problem.ErrorKeys().Should().Contain(["variants[0].price", "variants[1].color"]);
    }

    [Fact]
    public async Task GetProduct_AfterDelete_Returns404()
    {
        // Arrange: also read it once so it is in the cache before the delete
        var (product, _) = await _client.CreateProductAsync(TestData.Product(factory.CategoryId));
        (await _client.GetAsync($"/api/v1/products/{product.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        var delete = await _client.DeleteAsync($"/api/v1/products/{product.Id}");
        var get = await _client.GetAsync($"/api/v1/products/{product.Id}");

        // Assert
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await get.ReadProblemAsync()).Code().Should().Be("product.not_found");
    }
}
