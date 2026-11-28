# FashionCatalog: project guide for Claude Code

This repo is my submission for a .NET developer interview test (ST Engineering).
It has two parts: a product management API (Q4) and a React admin front-end (Q5).
Full brief: `docs/requirements.md`. Build order and status: `docs/plan.md` and `PROGRESS.md`.
Design report: `docs/design.md`.

I must be able to explain every line in the interview. Prefer clear, conventional code
over clever code. Do not add libraries, layers or features that are not listed here.

## Environment

- Windows 11, PowerShell, Docker Desktop (Linux containers). Use PowerShell syntax in commands.

## Repo layout

```
fashion-catalog/
  CLAUDE.md            this file
  PROGRESS.md          what is done / simplified / not built (update after every slice)
  README.md            how to run, env vars, endpoints, limitations
  FashionCatalog.sln
  docker-compose.yml   postgres (and api later)
  .env.example
  docs/                requirements.md, plan.md, design.md
  postman/             collection + local environment
  src/
    FashionCatalog.Domain/
    FashionCatalog.Application/
    FashionCatalog.Infrastructure/
    FashionCatalog.Api/
  tests/FashionCatalog.Api.Tests/
  web/                 React app (has its own CLAUDE.md)
```

## Backend stack (fixed)

- .NET 10, ASP.NET Core Web API with **controllers**
- PostgreSQL 17 in docker-compose, EF Core 10 + Npgsql, code-first migrations
- FluentValidation for request validation (validators called explicitly from services)
- ProblemDetails (RFC 9457) for every error, via one `IExceptionHandler`
- HybridCache (`Microsoft.Extensions.Caching.Hybrid`), in-memory only
- OpenAPI (built-in `Microsoft.AspNetCore.OpenApi`) + Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI`) at `/swagger`
- Serilog console logging, health check at `/health`
- Tests: xUnit, FluentAssertions, Testcontainers.PostgreSql, WebApplicationFactory

## Backend architecture (Clean Architecture, pragmatic)

```
src/
  FashionCatalog.Domain/          entities, enums, domain rules. No package references.
  FashionCatalog.Application/
    Abstractions/                 IAppDbContext, IFileStorage, IStockWriter
    Common/                       exceptions, PagedResponse<T>, ETag helpers
    Features/
      Products/                   ProductService, DTOs, validators
      Variants/                   VariantService, DTOs, validators
      Categories/                 CategoryService, DTOs
    DependencyInjection.cs        AddApplication()
  FashionCatalog.Infrastructure/
    Persistence/                  AppDbContext : IAppDbContext, configurations, migrations,
                                  interceptors, seed, StockWriter : IStockWriter
    Storage/                      LocalFileStorage : IFileStorage
    DependencyInjection.cs        AddInfrastructure(configuration)
  FashionCatalog.Api/
    Controllers/                  ProductsController, VariantsController, CategoriesController
    Middleware/                   GlobalExceptionHandler
    Program.cs                    DI registration + middleware pipeline only
```

Project references: Api → Application + Infrastructure; Infrastructure → Application + Domain;
Application → Domain. Application may reference EF Core for `DbSet`/LINQ only.

Rules:
- Controllers are thin: bind, call the service, return the result. No EF in controllers.
- Services depend on `IAppDbContext` (and other Application interfaces), never on `AppDbContext`
  or Npgsql directly. The stock UPDATE lives in Infrastructure behind `IStockWriter`.
- **No generic repository, no MediatR, no AutoMapper.**
- DTOs are `record`s. Map with small static methods (`ToDto()`), by hand.
- Errors: services throw `NotFoundException`, `ConflictException`, `BusinessRuleException`,
  `PreconditionFailedException`, `PreconditionRequiredException`, or FluentValidation's
  `ValidationException`. The single `GlobalExceptionHandler` maps them to 404/409/422/412/428/400
  ProblemDetails. Postgres `23505` (unique) → 409, `23514` (check) → 422.
- Register everything with the built-in DI container, one extension method per layer.
- Read queries: `AsNoTracking()` + `Select` projection into DTOs.
- Async all the way, pass `CancellationToken`.

## Data model (simplified for v1)

- `Category`: Id, Name, Slug (unique), ParentId (nullable self-FK)
- `Product`: Id (Guid), Name, Slug (unique among non-deleted, partial index), Description, Brand,
  CategoryId (FK), Status (Draft/Active/Archived), Attributes (`jsonb`, `Dictionary<string, JsonElement>`
  or `JsonDocument`), CreatedAt, UpdatedAt, DeletedAt (soft delete + global query filter),
  Version (`uint`, `[Timestamp]` → Npgsql maps it to `xmin`)
- `ProductVariant`: Id, ProductId (FK), Sku (unique, upper-case), Size, Color, Price `numeric(18,2)`,
  Stock `int`, IsActive, Version (xmin). Constraints: `CHECK (price >= 0)`, `CHECK (stock >= 0)`,
  unique `(product_id, size, color)`.
- `ProductImage`: Id, ProductId, Url, SortOrder, AltText
- Indexes: `(category_id, status, created_at desc)`, GIN on `attributes`, trigram on `name` (pg_trgm).
- Stock lives on the variant (no separate inventory table in v1; documented as a simplification).
- Snake_case table and column names (`UseSnakeCaseNamingConvention`, EFCore.NamingConventions).

## API contract (base `/api/v1`)

| Method | Route | Notes |
| --- | --- | --- |
| GET | /products | filters: q, categoryId, status, minPrice, maxPrice, size, color; sort: name, -name, price, -price, createdAt, -createdAt; page, pageSize (max 100). Returns `PagedResponse<ProductListItemDto>` |
| GET | /products/{id} | product + variants + images; `ETag` header = product Version (for If-Match on PUT); `Cache-Control: no-cache`; no `If-None-Match`/304 (variant and stock changes do not change the product Version) |
| POST | /products | create product with ≥1 variant in one transaction → 201 + Location |
| PUT | /products/{id} | product fields only (not variants); **requires `If-Match`** (428 if missing, 412 if stale); returns 200 + new ETag |
| DELETE | /products/{id} | soft delete → 204 |
| POST | /products/{id}/variants | add variant → 201 |
| PUT | /products/{id}/variants/{variantId} | update price/size/color/isActive; requires `If-Match` with the variant Version |
| POST | /variants/{variantId}/stock-adjustments | body `{ delta, reason }`; atomic (see below); 422 if stock would go negative |
| POST | /products/{id}/images | multipart, jpg/png/webp, max 5 MB, saved to `wwwroot/uploads`, served as static files |
| DELETE | /products/{id}/images/{imageId} | 204 |
| GET | /categories | flat list with parentId |

Business rules: name 2–200 chars; price ≥ 0 with ≤ 2 decimals; SKU 3–64 chars `[A-Z0-9-]`; no duplicate
size/color within one product; a product cannot be set Active without at least one active variant;
unknown JSON properties rejected.

## API conventions

Responses
- No success envelope. Success = HTTP status + resource body. Errors = ProblemDetails only.
- Lists use one envelope: `PagedResponse<T> { items, page, pageSize, totalCount, totalPages }`.
- POST → 201 + Location header + body. PUT → 200 + body + new ETag. DELETE → 204. GET → 200.
- Every ProblemDetails has: type, title, status, detail, instance (request path), traceId.
  Validation errors add `errors: { "field.path": ["message"] }` with camelCase field paths
  (e.g. `variants[1].price`). Business errors add a stable `code` (e.g. `stock.insufficient`,
  `sku.duplicate`, `product.concurrency_conflict`) so the UI can react without parsing text.
- Never return EF entities, stack traces or database exception messages to the client.

Routing and controllers
- `[ApiController]`, route prefix `api/v1`, lowercase plural nouns, kebab-case for multi-word routes.
- Action return type `ActionResult<T>` with `[ProducesResponseType]` for every status it can return,
  so the OpenAPI doc is complete (the front-end generates its types from it).
- Route ids are Guid with a `:guid` constraint.

JSON
- camelCase, enums as strings (`JsonStringEnumConverter`), dates as ISO 8601 UTC (`DateTimeOffset`).
- Reject unknown properties (`JsonUnmappedMemberHandling.Disallow`).
- Money is `decimal` (`numeric(18,2)`); VND values are whole numbers in practice.

Data and persistence
- Ids are Guid v7 (`Guid.CreateVersion7()`), set in the domain, not by the database.
- CreatedAt/UpdatedAt set in one SaveChanges interceptor using `TimeProvider` (testable), never by hand.
- String max lengths in validators match the EF configuration.
- Never edit an applied migration; add a new one with a descriptive name (e.g. `AddProductImages`).
- Seed is idempotent and runs only in Development.
- Soft-deleted rows are invisible everywhere (global filter); slugs of deleted products can be reused,
  SKUs are never reused (plain unique index, a SKU stays taken after its product is deleted).

Code style
- Nullable reference types on; file-scoped namespaces; `sealed` classes by default;
  primary constructors for DI; `Async` suffix and a `CancellationToken` on every async method.
- Configuration via Options classes with `ValidateDataAnnotations().ValidateOnStart()`;
  no secrets in appsettings.json; they come from environment variables / user-secrets.
- Structured logging with message templates (`{ProductId}`), no string interpolation in logs,
  no personal or secret data in logs. Log 4xx at Information, 5xx at Error.

Security basics
- Parameterised SQL only (no string concatenation, including in the stock UPDATE).
- Request body limits (1 MB JSON, 5 MB upload); CORS limited to configured origins.
- Uploaded files: check magic bytes, generate the file name server-side, never trust the client name.

## Consistency and concurrency (most important part, keep it exactly like this)

- Optimistic concurrency: `Version` (xmin) is the concurrency token. GET returns it as a quoted ETag.
  PUT must send `If-Match`; set the original value on the tracked entity before `SaveChanges`;
  `DbUpdateConcurrencyException` → 412.
- Stock adjustment is ONE SQL statement, never read-modify-write in C#:
  ```sql
  UPDATE product_variants AS v
  SET stock = v.stock + @delta
  WHERE v.id = @id
    AND v.stock + @delta >= 0
    AND EXISTS (SELECT 1 FROM products AS p WHERE p.id = v.product_id AND p.deleted_at IS NULL)
  RETURNING v.stock;
  ```
  The `EXISTS` is needed because raw SQL bypasses EF's soft-delete query filter. Lives in
  `Infrastructure/Persistence/StockWriter` behind `IStockWriter`.
  0 rows → check whether the variant exists (404) else 422. The CHECK constraint is the backstop.
- Product create (product + variants) is one `SaveChanges` = one transaction.

## Caching

- `GET /products/{id}`: HybridCache key `product:{id}`, tag `product:{id}`, 10 min.
  Remove by tag after every successful write to that product or its variants/images/stock.
- Lists are not cached in v1 (documented). Stock decisions never use cache.

## Testing

- Test names: `Method_Scenario_ExpectedResult`.
- Integration tests assert the status code AND the ProblemDetails `code`/`errors`.

## Working rules for Claude Code

- Work one slice from `docs/plan.md` at a time. When a slice is done: build, run the relevant tests,
  update `PROGRESS.md`, then STOP and summarise what changed so I can review and commit.
- At the end of each slice, suggest a Conventional Commit message (`feat:`, `fix:`, `test:`,
  `docs:`, `chore:`, `refactor:`) with a short body listing the main changes.
- Explain anything non-obvious (concurrency token, stock SQL, exception mapping) in 2–3 lines.
- Never commit or push; I do that.
- If something in this file seems wrong or blocks you, ask instead of improvising.
- Keep `README.md` and `.env.example` in sync when you add config.