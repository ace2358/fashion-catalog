# FashionCatalog

Product management for a fashion shop: a REST API (.NET 10, PostgreSQL 17) and a React admin front-end.
Built as a .NET developer interview test (Q4: database + API with scalability and strong consistency,
Q5: front-end).

- **Backend:** done. Products with size/colour variants, stock, images, categories; search, filters, paging;
  optimistic concurrency with ETags; atomic stock adjustments; caching; 25 automated tests.
- **Front-end (`web/`):** done. Product list with URL filters, create/edit form with variants, conflict handling
  (412), stock adjustments, image upload, delete; 3 component tests.

Design report (decisions and trade-offs): [docs/design.md](docs/design.md).
Status per slice, simplifications and open points: [PROGRESS.md](PROGRESS.md).

## Contents

- [Run locally](#run-locally) · [Run the tests](#run-the-tests) · [Postman](#postman)
- [API](#api) · [Errors](#errors)
- [Architecture](#architecture) · [Database](#database) · [Design decisions](#design-decisions)
- [Environment variables](#environment-variables) · [Limitations and future improvements](#limitations-and-future-improvements)

## Run locally

Prerequisites: .NET 10 SDK, Docker Desktop; for the front-end Node 22 LTS (22.22.2 or newer).

```powershell
# 1. Database (PostgreSQL 17 on localhost:5433)
Copy-Item .env.example .env          # then change POSTGRES_PASSWORD
docker compose up -d

# 2. API connection string, kept in user-secrets (never in appsettings.json)
dotnet user-secrets set "Database:ConnectionString" `
  "Host=localhost;Port=5433;Database=fashion_catalog;Username=fashion;Password=<your password>" `
  --project src/FashionCatalog.Api

# 3. API on http://localhost:5080
#    In Development it applies the EF Core migrations and seeds demo data (6 categories, 12 products).
dotnet run --project src/FashionCatalog.Api

# 4. Front-end on http://localhost:5173 (in a second terminal)
cd web
Copy-Item .env.example .env
npm ci
npm run dev
```

Front-end scripts: `npm test -- --run`, `npm run build`, `npm run lint`, and `npm run gen:api`, which regenerates
[web/src/types/api.d.ts](web/src/types/api.d.ts) from the running API (run it after every API change).

- Swagger UI: http://localhost:5080/swagger · OpenAPI: http://localhost:5080/openapi/v1.json
- Health: http://localhost:5080/health (503 if the database is unreachable)
- Requests for VS Code / Visual Studio: [src/FashionCatalog.Api/FashionCatalog.Api.http](src/FashionCatalog.Api/FashionCatalog.Api.http)

Migrations by hand (`dotnet tool install --global dotnet-ef`):

```powershell
dotnet ef database update --project src/FashionCatalog.Infrastructure --startup-project src/FashionCatalog.Api
dotnet ef migrations add <Name> --project src/FashionCatalog.Infrastructure `
  --startup-project src/FashionCatalog.Api --output-dir Persistence/Migrations
```

## Run the tests

```powershell
dotnet test   # Docker Desktop must be running

cd web
npm test -- --run   # front-end; no API or Docker needed
```

Integration tests start a throwaway PostgreSQL 17 container (Testcontainers) and call the real API in memory
(`WebApplicationFactory`); your local database is not touched. They cover, among others: 100 parallel stock
decrements on stock 10 → exactly 10 succeed and stock ends at 0; a stale ETag → 412; no `If-Match` → 428;
duplicate SKU → 409; invalid input → 400 with field errors. Unit tests cover the request validator, domain rules
and slug generation.

## Postman

Import [postman/FashionCatalog.postman_collection.json](postman/FashionCatalog.postman_collection.json) and the
environment [postman/local.postman_environment.json](postman/local.postman_environment.json), then run the
collection in order. Folders: Categories, Products, Variants, Stock, Images, Edge cases. Test scripts store ids
and ETags in the environment; **Edge cases** shows 400, 404, 409, 412, 422 and 428 with their error codes.
The image upload uses [postman/sample.png](postman/sample.png) (in the Postman app, set the working directory
to the `postman` folder or pick the file). From the command line:

```powershell
npx newman run postman/FashionCatalog.postman_collection.json `
  -e postman/local.postman_environment.json --working-dir postman
```

## API

Base URL `/api/v1`. JSON is camelCase, enums are strings, unknown properties are rejected.

| Method | Route | Result |
| --- | --- | --- |
| GET | `/products` | 200 `{ items, page, pageSize, totalCount, totalPages }`. Filters: `q` (name, case-insensitive), `categoryId` (includes child categories), `status`, `minPrice`, `maxPrice`, `size`, `color` (variant filters must match the same variant). Sort: `name`, `price`, `createdAt` (prefix `-` for descending, default `-createdAt`). `page`, `pageSize` (max 100). |
| GET | `/products/{id}` | 200 product + variants + images, `ETag` = product version |
| POST | `/products` | 201 + `Location` + `ETag`; product and its variants in one transaction |
| PUT | `/products/{id}` | 200 + new `ETag`. Requires `If-Match` (428 if missing, 412 if stale). Product fields only. |
| DELETE | `/products/{id}` | 204, soft delete |
| POST | `/products/{id}/variants` | 201 |
| PUT | `/products/{id}/variants/{variantId}` | 200. Requires `If-Match` with the variant version. |
| POST | `/variants/{variantId}/stock-adjustments` | 200 `{ variantId, stock }`. Body `{ delta, reason }`; 422 if stock would go below 0. |
| POST | `/products/{id}/images` | 201. Multipart `file` (JPEG/PNG/WebP, max 5 MB) + `altText`. |
| DELETE | `/products/{id}/images/{imageId}` | 204 |
| GET | `/categories` | 200 flat list with `parentId` |

Business rules: name 2–200 characters; SKU 3–64 characters `[A-Z0-9-]`, unique and never reused; price ≥ 0 with
at most 2 decimals; one variant per size/colour in a product; an Active product needs at least one active
variant; at most 10 images per product. Input is trimmed; SKUs and sizes are upper-cased.

## Errors

Every error is an RFC 9457 ProblemDetails with a `traceId`. Errors raised by the application also have a stable `code`
the client can switch on (framework errors such as an unknown route, 405 or 415 do not):

```json
{ "status": 422, "title": "Business rule violated", "code": "stock.insufficient",
  "detail": "Not enough stock: 3 in stock, cannot apply -5.", "currentStock": 3,
  "instance": "/api/v1/variants/…/stock-adjustments", "traceId": "00-…" }
```

| Status | When | Example codes |
| --- | --- | --- |
| 400 | invalid input; `errors` holds field paths like `variants[1].price` | `validation.failed` |
| 404 | not found (or soft-deleted) | `product.not_found`, `variant.not_found`, `image.not_found` |
| 409 | duplicate value; `field` names the field | `sku.duplicate`, `product.name_duplicate`, `variant.duplicate` |
| 412 | `If-Match` does not match the current version | `product.concurrency_conflict`, `variant.concurrency_conflict` |
| 413 | body over 1 MB (5 MB for uploads) | `request.too_large` |
| 422 | well-formed but breaks a business rule | `stock.insufficient`, `product.no_active_variant`, `image.limit_reached` |
| 428 | update without `If-Match` | `request.if_match_required` |

## Architecture

```
src/
  FashionCatalog.Domain          entities, enums, business rules (no packages)
  FashionCatalog.Application     services, DTOs, FluentValidation validators, interfaces
                                 (IAppDbContext, IStockWriter, IFileStorage), error codes
  FashionCatalog.Infrastructure  EF Core DbContext + configurations + migrations, StockWriter (SQL),
                                 LocalFileStorage, seed
  FashionCatalog.Api             controllers, GlobalExceptionHandler, Program.cs
tests/FashionCatalog.Api.Tests   integration (Testcontainers) + unit tests
```

References point inwards: Api → Application + Infrastructure → Application → Domain. Controllers only bind,
call a service and set headers. Services use `IAppDbContext` (EF Core LINQ) directly — no repository layer,
no MediatR, no AutoMapper — and throw typed exceptions that one `GlobalExceptionHandler` turns into
ProblemDetails. Provider-specific code (the stock SQL, `ILIKE`, Npgsql error mapping) stays in Infrastructure.

**Stack:** ASP.NET Core 10 controllers · EF Core 10 + Npgsql · PostgreSQL 17 · FluentValidation ·
HybridCache · built-in OpenAPI + Swagger UI · Serilog · xUnit, FluentAssertions, Testcontainers.

**Front-end stack** (exact versions in `web/package-lock.json`): Node 22 · React 19.3 · TypeScript 5.9 (strict) · Vite 8.4 ·
React Router 8.5 · TanStack Query 5.108 · Axios 1.21 · React Hook Form 7.92 + Zod 4.6 · Tailwind CSS 4.3 +
shadcn/ui (Radix) · Sonner 2.0 · react-dropzone 20.2 · openapi-typescript 7.13 · Vitest 5.1, React Testing Library 16.3,
MSW 3.0.

## Database

| Table | Key columns and constraints |
| --- | --- |
| `categories` | `slug` unique; `parent_id` → categories (two-level tree) |
| `products` | `slug` unique among non-deleted rows (partial index); `status` CHECK; `attributes` jsonb (GIN index); `deleted_at` (soft delete); index `(category_id, status, created_at desc)`; trigram index on `name` (pg_trgm) |
| `product_variants` | `sku` unique; unique `(product_id, size, color)`; `price numeric(18,2)` CHECK ≥ 0; `stock int` CHECK ≥ 0 |
| `product_images` | `url`, `sort_order`, `alt_text`; index `(product_id, sort_order)` |

Ids are Guid v7 (time-ordered) generated in the domain. Every row's `xmin` (a PostgreSQL system column) is used
as its version for optimistic concurrency.

## Design decisions

**Why PostgreSQL (SQL).** Products, variants, stock and categories are relational and need strong consistency:
unique SKUs, CHECK constraints, transactions, row locks. New product features or attributes still fit without
migrations, in a `jsonb` column with a GIN index — the flexibility of a document store where it is needed,
without giving up constraints elsewhere.

**No lost updates (optimistic concurrency).** `GET` returns the row version as an `ETag`; `PUT` must send it
back as `If-Match`. EF Core then updates with `WHERE id = @id AND xmin = @version`; if someone else saved first,
0 rows match and the API returns 412, so the client reloads instead of silently overwriting. An automated test
sends two PUTs with the same ETag (200, then 412); a manual check with 5 simultaneous PUTs gave one 200 and four 412.

**No overselling (atomic stock).** A stock change is one SQL statement:

```sql
UPDATE product_variants SET stock = stock + @delta
WHERE id = @id AND stock + @delta >= 0 AND <product not deleted>
RETURNING stock;
```

The check and the write cannot be separated, and PostgreSQL's row lock makes concurrent requests re-check
against the latest stock. 0 rows → 404 or 422. The `CHECK (stock >= 0)` constraint is the backstop. Tested: 100
parallel −1 on stock 10 → exactly 10 succeed, stock ends at 0.

**Database as the last line of defence.** Unique indexes and CHECK constraints enforce the rules even if two
requests race past the application checks; those violations are mapped to 409/422.

**Caching.** `GET /products/{id}` is cached with HybridCache for 10 minutes under the tag `product:{id}`. Every
write to the product, its variants, stock or images removes the tag after the save succeeds. Stock decisions
never read the cache. Lists are not cached (filters make keys too varied). In a rare race (a read that overlaps a
write) an old copy can return to the cache; see Limitations.

**Validation in layers.** The JSON serializer rejects unknown, missing, null or mistyped fields; FluentValidation
checks formats and limits after normalising input; rules that need data (category exists, SKU free, "Active needs
an active variant", stock) run in the services or the domain.

**Uploads.** The file type is detected from its first bytes (magic bytes), not the name or Content-Type; the
stored name is generated by the server; storage is behind `IFileStorage` so Azure Blob/S3 can replace the local
folder without touching the services.

**Search and lists.** One SQL query per page computes min/max price, total stock and the thumbnail; every sort
ends with the id for stable paging; `ILIKE` input is escaped so `%` and `_` are searched literally.

## Environment variables

| Variable | Used by | Default | Notes |
| --- | --- | --- | --- |
| `POSTGRES_USER` | docker compose | `fashion` | required |
| `POSTGRES_PASSWORD` | docker compose | none | required |
| `POSTGRES_PORT` | docker compose | `5433` | host port (5433 avoids a local PostgreSQL on 5432) |
| `Database__ConnectionString` | API | none | required; or user-secret `Database:ConnectionString`. The API refuses to start without it. |
| `Cors__AllowedOrigins__0` | API | `http://localhost:5173` | origins allowed to call the API (array) |
| `VITE_API_BASE_URL` | web | `http://localhost:5080` in `web/.env.example` | required; API origin without `/api/v1`. Read at build time, visible in the browser. |
| `ASPNETCORE_ENVIRONMENT` | API | `Development` (launch profile) | Development: migrations + seed on start, Swagger UI |

## Limitations and future improvements

Simplified on purpose in v1:

- **Stock** lives on the variant; no stock ledger (the adjustment reason is only logged). Next: a
  `stock_movements` table for history and audit.
- **Cache** is in-memory per instance; with several API instances invalidation is local. Next: Redis as
  HybridCache's distributed level with a backplane. In a rare race (a GET that overlaps
  a write) an old copy can be cached again, for up to 10 minutes or until the next write to that product. Displayed
  stock may then be wrong and an edit based on it gets 412; the database itself stays correct. Next: a shorter expiry.
- **Paging** is offset-based with `COUNT(*)`. Next: keyset (cursor) paging for deep pages.
- **List speed:** name search uses its index; the other filters and sorts scan (measurements in
  [docs/design.md](docs/design.md#8-caching-and-performance)). Next: better-fitting indexes.
- **Extreme input** gives 500: stock totals beyond 32 bits (this also breaks list pages that contain the product),
  very large page numbers, NUL characters in text. Next: stricter limits in the validators.
- **Images** are stored in `wwwroot/uploads` and buffered in memory (max 5 MB); no resizing, no re-ordering.
  Next: Azure Blob/S3 + CDN, thumbnails.
- **Search** is case-insensitive but not accent-insensitive ("vay" does not find "váy"). Next: `unaccent`.
- **Concurrency edge cases:** a stock change also changes the variant's version, so editing that variant
  afterwards needs a reload (412); a stale variant update that changes nothing gets 200 instead of 412; "an Active
  product needs an active variant", case-insensitive colours and the 10-image limit are checked per request, so
  simultaneous requests can break them. Next: lock or version the product row;
  a functional unique index on `(product_id, upper(size), lower(color))`.
- `GET /products/{id}` answers 200 every time (no `If-None-Match`/304), because variant and stock changes do not
  change the product's ETag.
- Changing a product name regenerates its slug (no redirects); categories are read-only and two levels deep.
- HTTP only locally; Swagger and automatic migrations only in Development.

Designed but not built:

- Authentication and roles (JWT bearer, Admin role)
- `Idempotency-Key` on POST requests
- Typed attribute definitions (`attribute_definitions` table) driving dynamic form fields
- Rate limiting, outbox events for integrations, audit history
