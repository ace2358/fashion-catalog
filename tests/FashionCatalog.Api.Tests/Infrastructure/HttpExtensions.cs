using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FashionCatalog.Application.Features.Products;
using FluentAssertions;

namespace FashionCatalog.Api.Tests.Infrastructure;

public static class HttpExtensions
{
    /// <summary>Same JSON conventions as the API: camelCase, enums as strings.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static Task<HttpResponseMessage> PostJsonAsync<T>(this HttpClient client, string url, T body) =>
        client.PostAsJsonAsync(url, body, Json);

    public static async Task<HttpResponseMessage> PutJsonAsync<T>(
        this HttpClient client, string url, T body, string? ifMatch = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(body, options: Json) };
        if (ifMatch is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        }

        return await client.SendAsync(request);
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    /// <summary>Reads a ProblemDetails body (asserting its media type) as raw JSON, to check "code" and "errors".</summary>
    public static async Task<JsonElement> ReadProblemAsync(this HttpResponseMessage response)
    {
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        return await response.Content.ReadFromJsonAsync<JsonElement>(Json);
    }

    public static string Code(this JsonElement problem) => problem.GetProperty("code").GetString()!;

    public static IEnumerable<string> ErrorKeys(this JsonElement problem) =>
        problem.GetProperty("errors").EnumerateObject().Select(property => property.Name);

    /// <summary>Creates a product through the API and returns it with its ETag (fails the test if not 201).</summary>
    public static async Task<(ProductDto Product, string ETag)> CreateProductAsync(
        this HttpClient client, CreateProductRequest request)
    {
        var response = await client.PostJsonAsync("/api/v1/products", request);
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        return (await response.ReadAsync<ProductDto>(), response.Headers.ETag!.Tag);
    }
}
