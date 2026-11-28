---
name: integration-test
description: Use when writing or changing backend tests. Conventions for xUnit + Testcontainers PostgreSQL + WebApplicationFactory integration tests and validator unit tests.
---

# Backend tests

## Setup (create once, reuse)
- `tests/FashionCatalog.Api.Tests/Infrastructure/`
  - `PostgresFixture`: one `PostgreSqlContainer` (postgres:17) per test run, started in `InitializeAsync`.
  - `ApiFactory : WebApplicationFactory<Program>`: sets `Database:ConnectionString` to the container,
    applies migrations on start, skips the Development seed.
  - xUnit collection `[Collection("Api")]` so all integration tests share one container.
  - Helper to reset data between tests (truncate tables) or create unique data per test (unique SKUs/slugs).
  - Small builders: `TestData.CreateProductRequest(...)` with sensible defaults.
- Docker Desktop must be running. If it is not, say so clearly instead of skipping tests.

## Writing a test
- Name: `Method_Scenario_ExpectedResult` (e.g. `UpdateProduct_WithStaleETag_Returns412`).
- Arrange / Act / Assert sections, one behaviour per test.
- Call the API over HTTP with `HttpClient` from the factory; do not call services directly in integration tests.
- Assert the status code AND, for errors, the ProblemDetails `code` (and `errors` keys for 400).
- Read response bodies with `ReadFromJsonAsync<T>` using the same JSON options as the API (camelCase, string enums).
- Never depend on test execution order or on seed data.

## Concurrency test pattern
```csharp
var tasks = Enumerable.Range(0, 100)
    .Select(_ => client.PostAsJsonAsync($"/api/v1/variants/{id}/stock-adjustments", new { delta = -1, reason = "sale" }));
var responses = await Task.WhenAll(tasks);
responses.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(10);
```
Then read the variant again and assert stock is exactly 0.

## Unit tests
- Validators: test with `FluentValidation.TestHelper` (`TestValidate`, `ShouldHaveValidationErrorFor`).
- Entity rules: plain unit tests on `Product.Activate()` etc.; no database.

Run with `dotnet test` and show the summary line in the reply.
