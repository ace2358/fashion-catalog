# FashionCatalog: project guide for Claude Code

This repo is my submission for a .NET developer interview test (ST Engineering).
It has two parts: a product management API (Q4) and a React admin front-end (Q5).
Full brief: `docs/requirements.md`. Build order and status: `docs/plan.md` and `PROGRESS.md`.

I must be able to explain every line in the interview. Prefer clear, conventional code
over clever code. Do not add libraries, layers or features that are not listed here.

## Repo layout

```
fashion-catalog/
  CLAUDE.md            this file
  PROGRESS.md          what is done / simplified / not built (update after every slice)
  README.md            how to run, env vars, endpoints, limitations
  docker-compose.yml   postgres (and api later)
  .env.example
  docs/                requirements.md, plan.md, design.md (exported design report)
  postman/             collection + local environment
  src/FashionCatalog.Api/
  tests/FashionCatalog.Api.Tests/
  web/                 React app (has its own CLAUDE.md)
```

## Backend stack (fixed)

- .NET 10, ASP.NET Core Web API with **controllers**
- PostgreSQL 17 in docker-compose, EF Core 10 + Npgsql, code-first migrations
- FluentValidation for request validation (validators called explicitly from services)
- ProblemDetails (RFC 9457) for every error, via one `IExceptionHandler`
- HybridCache (`Microsoft.Extensions.Caching.Hybrid`), in-memory only
- OpenAPI (built-in `Microsoft.AspNetCore.OpenApi`) + Scalar UI at `/scalar`
- Serilog console logging, health check at `/health`
- Tests: xUnit, FluentAssertions, Testcontainers.PostgreSql, WebApplicationFactory

## Backend architecture

Single API project, folders:

```
src/FashionCatalog.Api/
  Program.cs                 DI registration + middleware pipeline only
  Common/                    exceptions, ExceptionHandler, ETag helpers, paging types
  Domain/                    entities + enums (no EF or HTTP code)
  Infrastructure/            AppDbContext, entity configurations, migrations, seed, file storage
  Features/
    Products/                ProductsController, ProductService, DTOs, validators
    Variants/                VariantsController, VariantService, DTOs, validators
    Categories/              CategoriesController (read-only)
```

Rules:
- Controllers are thin: bind, call the service, return the result. No EF in controllers.
- Services use `AppDbContext` directly. **No generic repository, no MediatR, no AutoMapper.**
- DTOs are `record`s. Map with small static methods (`ToDto()`), by hand.
- Errors: services throw `NotFoundException`, `ConflictException`, `BusinessRuleException`,
  `PreconditionFailedException`, `PreconditionRequiredException`, or FluentValidation's
  `ValidationException`. The single `GlobalExceptionHandler` maps them to 404/409/422/412/428/400
  ProblemDetails with `traceId`. Postgres `23505` (unique) → 409, `23514` (check) → 422.
- Register everything with the built-in DI container. Config via the Options pattern.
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
| GET | /products | filters: q, categoryId, status, minPrice, maxPrice, size, color; sort: name, -name, price, -price, createdAt, -createdAt; page, pageSize (max 100). Returns `{ items, page, pageSize, totalCount }` |
| GET | /products/{id} | product + variants + images; `ETag` header = product Version; supports `If-None-Match` → 304 |
| POST | /products | create product with ≥1 variant in one transaction → 201 + Location |
| PUT | /products/{id} | product fields only (not variants); **requires `If-Match`** (428 if missing, 412 if stale) |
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

## Consistency and concurrency (most important part, keep it exactly like this)

- Optimistic concurrency: `Version` (xmin) is the concurrency token. GET returns it as a quoted ETag.
  PUT must send `If-Match`; set the original value on the tracked entity before `SaveChanges`;
  `DbUpdateConcurrencyException` → 412.
- Stock adjustment is ONE SQL statement, never read-modify-write in C#:
  ```sql
  UPDATE product_variants SET stock = stock + @delta
  WHERE id = @id AND stock + @delta >= 0
  RETURNING stock;
  ```
  0 rows → check whether the variant exists (404) else 422. The CHECK constraint is the backstop.
- Product create (product + variants) is one `SaveChanges` = one transaction.

## Caching

- `GET /products/{id}`: HybridCache key `product:{id}`, tag `product:{id}`, 10 min.
  Remove by tag after every successful write to that product or its variants/images/stock.
- Lists are not cached in v1 (documented). Stock decisions never use cache.

## Working rules for Claude Code

- Work one slice from `docs/plan.md` at a time. When a slice is done: build, run the relevant tests,
  update `PROGRESS.md`, then STOP and summarise what changed so I can review and commit.
- Explain anything non-obvious (concurrency token, stock SQL, exception mapping) in 2–3 lines.
- Never commit or push; I do that.
- If something in this file seems wrong or blocks you, ask instead of improvising.
- Keep `README.md` and `.env.example` in sync when you add config.
