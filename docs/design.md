# FashionCatalog: design report

This report explains the decisions behind the product management API (Q4) and the React admin front-end (Q5).
How to run everything is in the [README](../README.md); what was built in each step is in [PROGRESS.md](../PROGRESS.md).
Anything that does not exist in the code is marked **Designed, not implemented**.

Contents: [1 Overview](#1-overview) · [2 Approach](#2-development-approach) · [3 Architecture](#3-architecture) ·
[4 Database](#4-database-design) · [5 Stack](#5-technology-stack) · [6 API](#6-api-design-and-data-handling) ·
[7 Consistency](#7-consistency-and-concurrency) · [8 Caching and performance](#8-caching-and-performance) ·
[9 Front-end](#9-front-end) · [10 Edge cases](#10-edge-cases-covered) · [11 Testing](#11-testing) ·
[12 Postman and configuration](#12-postman-and-environment-variables) · [13 Limitations](#13-limitations-and-future-improvements)

## 1. Overview

FashionCatalog lets an admin manage the products of a fashion shop. A product has variants (size and colour), each
with its own SKU, price and stock, plus images and one category.

| Part | Scope |
| --- | --- |
| Q4: API | Products, variants, stock adjustments, images, categories; search, filters, sorting and paging |
| Q5: front-end | Product list, create and edit form, stock dialog, image upload, delete, conflict handling |

Two requirements drive most decisions:

- **Strong consistency.** No lost updates (two admins editing the same product), no overselling (two requests
  taking the last item), no duplicate SKUs, and no half-created product.
- **Scalability.** The API keeps no session state, reads are projected and paged, the product detail is cached, and
  the parts that would change with scale (cache level, file storage) have an abstraction in front of them.

Main simplification: stock is a column on the variant, with no stock ledger. The alternative, a separate inventory
with movements, adds audit history but also more tables and joins; it is listed in section 13.

## 2. Development approach

1. **Contract first.** The business rules, data model, endpoints, status codes and concurrency rules were written in
   [CLAUDE.md](../CLAUDE.md) in the first commit, before any code.
2. **Vertical slices.** Each slice in [plan.md](plan.md) ends with something that runs:

| Slice | Result |
| --- | --- |
| B0–B1 | Solution, PostgreSQL in Docker, domain model, schema, migration, seed |
| B2–B3 | Product create/read/update/delete, then the list with filters |
| B4 | Variants and atomic stock adjustments |
| B5 | Cache, images, categories |
| B6–B7 | Automated tests, Postman collection, README |
| F0–F3 | Front-end scaffold; product list; create/edit form; stock, images and delete |

3. **Verify each slice** against the real API, then record what was checked and what was simplified in PROGRESS.md.
4. **Generate, do not copy, the contract for the front-end.** Its types come from the API's OpenAPI document.

Commits follow Conventional Commits (`feat:`, `test:`, `docs:`, `refactor:`, `chore:`) with a short body, for example
`feat: add variant endpoints and atomic stock adjustments`. Backend slices B1–B7 were merged through pull requests.

**Rejected:** building layer by layer (all tables, then all services, then all controllers). Integration problems
would appear only at the end; with slices, the concurrency rules could be tried as soon as they existed.

## 3. Architecture

```mermaid
flowchart TD
    Web["web (React)"] -->|HTTP, JSON| Api["Api: controllers, exception handler, pipeline"]
    Api --> App["Application: services, DTOs, validators, interfaces"]
    Api --> Infra["Infrastructure: EF Core, migrations, StockWriter, file storage"]
    Infra --> App
    Infra --> Domain["Domain: entities and rules, no packages"]
    App --> Domain
    Infra --> Pg[("PostgreSQL 17")]
```

Arrows between the four projects are project references. They point inwards, so business code does not depend on
the web framework or on Npgsql.

| Project | Responsibility |
| --- | --- |
| [Domain](../src/FashionCatalog.Domain) | Entities and rules such as `Product.CanHaveStatus`, `HasVariantWith`, `CanAddImage` |
| [Application](../src/FashionCatalog.Application) | One service per feature, DTOs, validators, and the interfaces `IAppDbContext`, `IStockWriter`, `IFileStorage` |
| [Infrastructure](../src/FashionCatalog.Infrastructure) | `AppDbContext`, entity configurations, migration, seed, stock SQL, local file storage |
| [Api](../src/FashionCatalog.Api) | Thin controllers, `GlobalExceptionHandler`, dependency injection and middleware pipeline |

**Why Clean Architecture.** The consistency rules can be read in one place and the provider-specific code (stock SQL,
`ILIKE`, unique-index names) stays in Infrastructure. It is applied pragmatically: Application may use EF Core's
`DbSet` and LINQ. **Rejected:** one project. It has fewer files, but nothing would stop Npgsql code from spreading.

**What was left out on purpose:**

| Not used | Why |
| --- | --- |
| Generic repository | EF Core's `DbContext` is already a unit of work. A wrapper would hide the projections and the concurrency token |
| MediatR | Controllers call one service method; a mediator would add a handler class and indirection per endpoint |
| AutoMapper | Mappings are short, checked by the compiler, and the query projection must translate to SQL |

**Dependency injection.** The built-in container, with one extension method per layer:
[`AddApplication()`](../src/FashionCatalog.Application/DependencyInjection.cs) and
[`AddInfrastructure(configuration)`](../src/FashionCatalog.Infrastructure/DependencyInjection.cs). Feature services are
concrete classes: they have one implementation, so an interface would add nothing.

**Errors.** Services throw typed exceptions and one
[`GlobalExceptionHandler`](../src/FashionCatalog.Api/Middleware/GlobalExceptionHandler.cs) turns them into
ProblemDetails. **Rejected:** `try/catch` in controllers or result objects, because every action would repeat the
mapping to status codes.

## 4. Database design

### Why PostgreSQL

| Option | Assessment |
| --- | --- |
| **PostgreSQL (chosen)** | Transactions, unique and CHECK constraints, row locks and foreign keys, plus `jsonb` for flexible attributes, trigram search, partial indexes and `xmin` as a built-in row version |
| NoSQL document store | Attributes are natural there, but unique SKUs across products, relations and constraints would move into application code |
| SQL Server | Also meets the consistency needs (`rowversion`, filtered indexes). PostgreSQL was preferred because GIN-indexed `jsonb` and trigram search are available in the free server and its Docker image |

### Tables

```mermaid
erDiagram
    categories ||--o{ categories : "parent of"
    categories ||--o{ products : contains
    products ||--|{ product_variants : has
    products ||--o{ product_images : has
    categories {
        uuid id PK
        varchar name
        varchar slug UK
        uuid parent_id FK
    }
    products {
        uuid id PK
        varchar name
        varchar slug "unique among live rows"
        varchar description
        varchar brand
        uuid category_id FK
        varchar status "CHECK"
        jsonb attributes
        timestamptz created_at
        timestamptz updated_at
        timestamptz deleted_at
        xid xmin "version"
    }
    product_variants {
        uuid id PK
        uuid product_id FK
        varchar sku UK
        varchar size
        varchar color
        numeric price "CHECK not negative"
        int stock "CHECK not negative"
        bool is_active
        xid xmin "version"
    }
    product_images {
        uuid id PK
        uuid product_id FK
        varchar url
        int sort_order
        varchar alt_text
    }
```

`xmin` is a PostgreSQL system column, not a column the migration adds to the table. Ids are Guid v7, created in the
domain: they are time-ordered and known before the insert. "At least one variant" is enforced by the API, not by the
database. Configuration: [Configurations/](../src/FashionCatalog.Infrastructure/Persistence/Configurations).

### Indexes

| Index | Purpose |
| --- | --- |
| Unique `sku` | One SKU across all products, including deleted ones |
| Unique `(product_id, size, color)` | One variant per size and colour; also serves "variants of a product" |
| Unique `slug` where `deleted_at IS NULL` (partial) | A deleted product's slug can be reused |
| `(category_id, status, created_at desc)` | Intended for "category + status, newest first". The current category filter also matches the parent category (an `OR`), and measurement showed that PostgreSQL does not use the index for that form (section 8) |
| GIN on `name` with `gin_trgm_ops` | `ILIKE '%term%'`, which a b-tree cannot serve |
| GIN on `attributes` | Attribute queries such as `attributes @> '{"material":"linen"}'`. No endpoint filters by attribute yet |
| `(product_id, sort_order)` on images | Images of one product in display order |

### New product features and attributes

A new attribute (material, fit, season) needs no migration: it is a key in the `jsonb` column, accepted and returned by
the API. Fields that take part in rules or constraints (price, stock, status) stay real columns. **Rejected:** an
entity-attribute-value table, which turns every read into joins, and a column per attribute, which needs a migration
each time. Typed attribute definitions that drive form fields, attribute filters and attribute editing in the UI are
**Designed, not implemented**.

### Soft delete and SKUs

Deleting a product sets `deleted_at`; a global query filter hides the product, its variants and its images. **Rejected:**
hard delete, because history and references would be lost. A SKU may be printed on labels or old orders, so it is never
reused: its unique index covers deleted products too. Slugs are only names in a URL, so they can be reused.

## 5. Technology stack

Versions are those in the `.csproj` files and `web/package.json`; `package-lock.json` pins the same versions.

### Backend (.NET 10, PostgreSQL 17)

| Purpose | Package | Version |
| --- | --- | --- |
| ORM | Microsoft.EntityFrameworkCore | 10.0.15 |
| PostgreSQL provider | Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 |
| snake_case names | EFCore.NamingConventions | 10.0.1 |
| Migrations tooling | Microsoft.EntityFrameworkCore.Design | 10.0.15 |
| Validation | FluentValidation.DependencyInjectionExtensions | 12.2.0 |
| Cache | Microsoft.Extensions.Caching.Hybrid | 10.11.1 |
| OpenAPI document | Microsoft.AspNetCore.OpenApi | 10.0.11 |
| Swagger UI | Swashbuckle.AspNetCore.SwaggerUI | 11.0.1 |
| Logging | Serilog.AspNetCore | 10.0.0 |
| Tests | xunit | 2.9.3 |
| Test runner | xunit.runner.visualstudio / Microsoft.NET.Test.Sdk | 3.1.4 / 17.14.1 |
| Assertions | FluentAssertions | 7.2.0 |
| Test database | Testcontainers.PostgreSql | 4.17.0 |
| In-memory API host | Microsoft.AspNetCore.Mvc.Testing | 10.0.15 |
| Coverage collector | coverlet.collector | 6.0.4 |

FluentValidation was chosen over data annotations because rules span several fields and list items (duplicate
size/colour in a request) and are unit-tested without HTTP. FluentAssertions stays on 7.x: version 8 needs a commercial
licence. EF Core was chosen over Dapper for migrations, change tracking and concurrency tokens; raw SQL is used only for
the stock update.

### Front-end (Node 22.22.2 or newer)

| Purpose | Package | Version |
| --- | --- | --- |
| UI library | react, react-dom | 19.3.1 |
| Language | typescript | 5.9.3 |
| Build | vite / @vitejs/plugin-react | 8.4.0 / 6.3.0 |
| Routing | react-router | 8.5.3 |
| Server state | @tanstack/react-query | 5.108.4 |
| API client | axios | 1.21.1 |
| Forms | react-hook-form / @hookform/resolvers | 7.92.0 / 7.0.9 |
| Validation | zod | 4.6.7 |
| Styling | tailwindcss, @tailwindcss/vite / tw-animate-css | 4.3.5 / 1.4.0 |
| Components | shadcn / radix-ui | 4.23.1 / 1.8.1 |
| Class names | class-variance-authority / cn | 0.7.1 / 0.5.2 |
| Icons / font | lucide-react / @fontsource-variable/geist | 1.83.0 / 5.3.0 |
| File upload | react-dropzone | 20.2.1 |
| Toasts | sonner | 2.0.8 |
| API types | openapi-typescript | 7.13.0 |
| Tests | vitest / @testing-library/react / user-event / dom | 5.1.2 / 16.3.3 / 14.6.13 / 10.4.2 |
| Test API / DOM | msw / jsdom | 3.0.8 / 31.0.1 |
| Lint | oxlint | 1.95.0 |

**Rejected:** Redux or Zustand (almost all state is server state, which TanStack Query handles, or belongs in the URL),
and Material UI or Chakra UI (shadcn components are source files in the repository, so they can be read and changed).

## 6. API design and data handling

Base path `/api/v1`, plural nouns, kebab-case, JSON in camelCase, enums written as strings.

| Method | Route | Success | Expected errors |
| --- | --- | --- | --- |
| GET | `/products` | 200 | 400 |
| GET | `/products/{id}` | 200 + `ETag` | 404 |
| POST | `/products` | 201 + `Location` + `ETag` | 400, 409, 422 |
| PUT | `/products/{id}` (product fields only) | 200 + `ETag` | 400, 404, 409, 412, 422, 428 |
| DELETE | `/products/{id}` | 204 | 404, 412 (changed at the same moment) |
| POST | `/products/{productId}/variants` | 201 + `Location` + `ETag` | 400, 404, 409 |
| PUT | `/products/{productId}/variants/{variantId}` | 200 + `ETag` | 400, 404, 409, 412, 422, 428 |
| POST | `/variants/{variantId}/stock-adjustments` | 200 | 400, 404, 422 |
| POST | `/products/{productId}/images` | 201 + `Location` | 400, 404, 413, 422 |
| DELETE | `/products/{productId}/images/{imageId}` | 204 | 404 |
| GET | `/categories` | 200 | none |

Variants and stock have their own endpoints instead of one large PUT, because they change at different rates and need
separate concurrency rules. The cost is that an edit in the UI can be several requests (section 9).

**Lists** return `PagedResponse<T>`: `{ items, page, pageSize, totalCount, totalPages }`. Other responses are the plain
resource. A success envelope (`{ success, data }`) was rejected because HTTP status codes already say it.

**Errors** are RFC 9457 ProblemDetails with `type`, `title`, `status`, `instance` and `traceId`. Errors raised by the
application also have `detail` and a stable `code`; errors raised by the framework (unknown route, 405, 415) have no `code`.
Validation errors add `errors` with paths such as `variants[1].price`. Codes in
[ErrorCodes.cs](../src/FashionCatalog.Application/Common/Errors/ErrorCodes.cs):

| Area | Codes |
| --- | --- |
| Request | `validation.failed`, `request.if_match_required`, `request.concurrency_conflict`, `request.too_large`, `request.invalid` |
| Product | `product.not_found`, `product.concurrency_conflict`, `product.name_duplicate`, `product.no_active_variant` |
| Variant and stock | `sku.duplicate`, `variant.duplicate`, `variant.not_found`, `variant.concurrency_conflict`, `stock.insufficient` |
| Image | `image.not_found`, `image.limit_reached` |
| Backstops | `db.unique_violation`, `db.check_violation`, `server.internal_error` |

**Input passes three layers,** after the JSON serializer has rejected unknown, missing, null or mistyped properties:

| Layer | Example | Result |
| --- | --- | --- |
| 1. FluentValidation, called from the service after trimming and upper-casing | Price, SKU format, duplicate size/colour in the request | 400 |
| 2. Entity and service rules that need data | Active needs an active variant; SKU already taken | 422 / 409 |
| 3. Database constraints, which also hold when requests race | Unique SKU, `CHECK (stock >= 0)` | 409 / 422 |

Unknown properties are rejected (`UnmappedMemberHandling.Disallow`) so that a typing error such as `colour` fails
visibly instead of being ignored.

**Output** is always a DTO `record`, never an entity. Reads use a `Select` projection, so SQL fetches only the needed
columns; mapping is by hand in [ProductMappings.cs](../src/FashionCatalog.Application/Features/Products/ProductMappings.cs).

**Uploads** are identified by their first bytes, not by name or Content-Type; the server generates the file name.

## 7. Consistency and concurrency

### Lost updates: optimistic concurrency

PostgreSQL changes a row's `xmin` on every update. EF Core maps it as the concurrency token and the API returns it as
the `ETag`. An update must send it back as `If-Match`: missing gives 428, stale gives 412. The important line in
[ProductService.cs](../src/FashionCatalog.Application/Features/Products/ProductService.cs) makes EF compare with the
version the **client** saw instead of the one the server just loaded:

```csharp
dbContext.Entry(product).Property(product => product.Version).OriginalValue = expectedVersion;
```

The SQL then contains `WHERE id = @id AND xmin = @expectedVersion`. If no row matches, EF throws
`DbUpdateConcurrencyException` and the API answers 412. Variants work the same way with their own version; the one
exception is listed in section 13.

**Rejected:** last write wins, which loses data silently, and pessimistic locks, which would be held while a person
edits a form.

### Overselling: one atomic statement

From [StockWriter.cs](../src/FashionCatalog.Infrastructure/Persistence/StockWriter.cs):

```sql
UPDATE product_variants AS v
SET stock = v.stock + {delta}
WHERE v.id = {variantId}
  AND v.stock + {delta} >= 0
  AND EXISTS (SELECT 1 FROM products AS p WHERE p.id = v.product_id AND p.deleted_at IS NULL)
RETURNING v.product_id, v.stock
```

- The check and the write are one statement, so there is no gap between reading and writing.
- A concurrent update of the same row waits for the row lock, then evaluates `WHERE` again with the committed stock.
- `EXISTS` is needed because raw SQL bypasses EF Core's soft-delete filter. The braces are SQL parameters, created by
  EF Core from the interpolated string; nothing is concatenated.
- No row returned means 404 (no such variant) or 422 (not enough stock). `CHECK (stock >= 0)` is the backstop.

**Rejected:** read, compute in C#, save. Two requests could both read 1 and both succeed. Retrying on a concurrency
token would be correct but slower when many requests want the same item.

### Transactions, conflicts and idempotency

- **Create:** a product and its variants are saved by one `SaveChanges`, which is one transaction.
- **Duplicates:** the service checks SKUs first to name the exact field. If two requests pass that check together, the
  unique index rejects one and the API returns 409.
- **Idempotency:** repeating a product PUT with the same ETag gives 412 after the first success. Repeating a product or
  variant create gives 409, because its SKU or size/colour exists. Stock adjustments and image uploads are **not** idempotent, so the front-end
  never retries a write by itself. An `Idempotency-Key` header is **Designed, not implemented**.

### Why product detail has no `If-None-Match`/304

An early version answered 304 when the ETag matched. The ETag is the version of the **product row**, but the body also
holds variants and stock, which change without changing that row. A 304 could therefore confirm outdated stock. It was
removed; the response is `Cache-Control: no-cache` and the ETag is used only for `If-Match`. **Rejected:** updating the
product row on every stock change, because it would make every sale conflict with product edits.

## 8. Caching and performance

| Aspect | Decision |
| --- | --- |
| What | Only `GET /products/{id}`, with HybridCache in memory |
| Key and tag | `product:{id}` for both |
| Duration | 10 minutes |
| Invalidation | By tag, after `SaveChanges` or the stock statement succeeds: product, variant, stock and image writes |
| Not found | Never cached: the exception is thrown inside the cache factory |
| Stock decisions | Never use the cache |

HybridCache was chosen over `IMemoryCache` for tags, for protection against many simultaneous misses on one key, and
because Redis can become its distributed level (**Designed, not implemented**). Lists are not cached: filter
combinations make too many keys, and one write would invalidate many of them.

**Known trade-off.** A GET that starts before a write and finishes after it can put the old copy back into the cache.
The old copy stays until the next write to that product or until it expires. Until then displayed stock may be wrong and an edit
based on it gets 412; the database itself stays correct.

**Queries.** Reads use `AsNoTracking` and projections. A list request is one `COUNT(*)` and one page query, with price
range, total stock and thumbnail computed in SQL. Every sort ends with the id, so paging is stable. `ILIKE` wildcards in
user input are escaped.

**Paging** is offset-based, at most 100 rows per page, because an admin list needs page numbers and a total. Keyset
paging is faster on deep pages but cannot jump to a page; it is **Designed, not implemented**.

**Measured** once on a throwaway database with 100,000 generated products:

| List request | Time | Note |
| --- | --- | --- |
| Name search (`q`) | about 0.02 s | Uses the trigram index |
| Default, newest first | about 0.13 s | Scans the table, no index on `created_at` alone |
| Category + status | about 0.18 s | Scans the table because of the parent-category `OR` |
| Size + colour | about 1.8 s | Checks the variants of many products |
| Sort by price | about 2.2 s | Computes the lowest variant price per product |

Improvements: resolve the category ids before the query so the composite index fits, add an index on `created_at`, and
store the lowest price on the product (**Designed, not implemented**).

**Scaling out.** The API keeps no session, so several instances can share one database and the consistency guarantees
of section 7 still hold because they are enforced there. Cache invalidation and image files are local to an instance,
so Redis and blob storage (behind `IFileStorage`) come first. Both are **Designed, not implemented**.

## 9. Front-end

### Project structure

```
web/src/
  app/                providers, routes, shell, error boundary, 404 page
  components/ui/      shadcn components
  features/products/
    api/              requests, query keys, hooks
    components/       table, filters, forms, dialogs, uploader
    hooks/            URL parameters, image uploads
    lib/              form mapping, save steps, server errors
    pages/            ProductListPage, ProductEditPage
    schemas/          Zod schemas
  lib/                Axios client, ProblemDetails, formatting
  types/api.d.ts      generated from OpenAPI
```

Code is grouped by feature. Pages load data and pass it down as props; components reach the API only through hooks,
never through Axios. **Rejected:** grouping by type (`components/`, `hooks/` for the whole app), which scatters one
feature over many folders.

### UI layout

A shell with a sidebar and a top bar; on small screens the sidebar becomes a row on top. There are two working pages:
the list (filters, table, paging) and the form (product fields, variant rows, images, delete). Dialogs are used for
stock, confirmation and conflicts. Inputs have labels and status badges have text, not only colour.

### State management

| State | Where | Why |
| --- | --- | --- |
| Server data | TanStack Query | Caching, cancellation and invalidation |
| Filters, sort, page | URL parameters | Reload, sharing a link and Back work |
| Form values | React Hook Form | Field arrays and change tracking |
| Open dialogs | `useState` | Local to one component |

The edit page loads the product fresh on each visit and does not refetch on window focus. After a write the product is
reloaded (for example for new images), but the form keeps the version the user saw.

### API client and types

[apiClient.ts](../web/src/lib/apiClient.ts) is the only Axios instance. Every failure becomes one `ApiError` with
`status`, `code` and field errors. Types are generated from OpenAPI (`npm run gen:api`), so a contract change becomes a
compile error. **Successful responses are checked at compile time only;** error bodies are also checked at runtime
(`isProblemDetails`). Runtime validation of successful responses with Zod is **Designed, not implemented**: both sides
share one generated contract, and the same rules would be written twice.

### Form validation and server errors

Zod schemas mirror the backend rules. The API stays the authority, and its errors are shown where they belong:

| Response | Shown |
| --- | --- |
| 400 `errors` | On each field (`variants[1].price` becomes `variants.1.price`) |
| 409 with `field` | On that field, for example the SKU |
| 422 `product.no_active_variant` | On the status, or on the variant's Active checkbox |
| 412 | Conflict dialog |
| Anything else | Message above the Save button |

### Edit, ETag and 412

Saving an edit sends only the requests that are needed, in an order that keeps the rules valid
([saveSteps.ts](../web/src/features/products/lib/saveSteps.ts)). The product PUT sends its ETag and each variant PUT its
own version. If a request fails half-way, the user is told and the next Save continues with what is missing. A 412 opens
a dialog: reload the latest version, or keep editing to copy the changes first. It is never retried automatically.

A stock adjustment changes the variant's version. After one, the form takes the new version only if nobody else edited
the variant ([stockChange.ts](../web/src/features/products/lib/stockChange.ts)); otherwise the next save correctly gives 412.

### Image upload

react-dropzone checks type and size before any request. Files upload one after the other, because the server gives each
the next position, with progress and an error per file. Retry is offered except after a 400 (the same file cannot succeed).

### Performance

- **Code splitting:** each page is loaded with `React.lazy`, with an error boundary per route.
- **Debounce:** typed filters wait 300 ms.
- **Cancellation:** outdated queries are aborted through TanStack Query's `signal`.
- **Retries:** queries retry up to twice, only for network errors and 5xx; writes are never retried.
- **Images:** `loading="lazy"` and fixed sizes, so rows do not jump. No client-side resizing.

### Screen states

Skeleton on first load; previous rows kept and dimmed while new ones load; empty list, with "Clear filters" when filters
are set; page past the end; error with retry; product not found; unknown route; disabled form while saving; prompt
before leaving with unsaved changes.

## 10. Edge cases covered

"Test" names an automated test; "none" means it was checked by hand only (recorded in PROGRESS.md).

| Case | Backend | Front-end | Test |
| --- | --- | --- | --- |
| Two admins edit the same product | 412 `product.concurrency_conflict` | Reload dialog | Backend and front-end |
| Update without `If-Match` | 428 | Always sends it | Backend |
| 100 parallel decrements on stock 10 | 10 succeed, 90 get 422, stock 0 | n/a | Backend |
| Stock would go below zero | 422 with `currentStock` | Message on the field, current stock shown | Backend and front-end |
| Stock changed, then the variant is saved | New version required | Takes the new version | Front-end |
| No answer to a stock change | n/a | Warns it may have been applied; no retry | None |
| Duplicate SKU (also of a deleted product) | 409 `sku.duplicate` | Error on the SKU field | Backend (existing product only) |
| Duplicate product name | 409 `product.name_duplicate` | Error on the name field | None |
| Duplicate size/colour in one request | 400 on the second variant | Blocked by Zod | Backend |
| Negative price | 400 | Blocked by Zod, nothing sent | Backend and front-end |
| Active product without an active variant | 422 `product.no_active_variant` | Blocked by Zod; server error mapped | Backend (domain rule only) |
| Unknown JSON property | 400 | Bodies list their properties explicitly | None |
| Deleted product, also when cached | 404 | "Product not found" | Backend |
| Product or image already deleted elsewhere | 404 | Message in the dialog, data refreshed | None |
| `%` or `_` in the search text | Searched literally | Sent unchanged | None |
| Page past the end | 200 with no items | "This page does not exist" | None |
| Minimum price above maximum | 400 | Message and "Clear filters" | None |
| Invalid values in the URL | n/a | Ignored | None |
| Renamed file (not an image) | 400, detected from its bytes | Error on that file, no retry | None |
| File over 5 MB | 400, or 413 for a much larger body | Rejected before upload | None |
| 11th image | 422 `image.limit_reached` | Upload area disabled at 10 | None |
| Edit fails half-way | Earlier steps stay saved | Says so; Save continues | None |
| Double submit | n/a | One request per save | None |
| API unreachable | n/a | Retries, then error with "Try again" | None |

## 11. Testing

| Suite | What it covers | Run |
| --- | --- | --- |
| Backend, 25 test cases | Integration: create, ETag 200/412, 428, 409, 400, 404, stock race, 422, cache after a stock change. Unit: create validator, domain rules, slugs | `dotnet test` (Docker running) |
| Front-end, 3 tests | Create form rejects invalid input without a request; stale ETag, dialog, reload; stock 422, valid adjustment, save with the new version | `npm test -- --run` in `web/` |

Integration tests run the real API in memory against PostgreSQL 17 in a container, because the parts that matter most
(`xmin`, constraints, row locks) do not exist in EF Core's in-memory provider, which was rejected for that reason. MSW
answers HTTP requests in front-end tests, so the real Axios client and error mapping run. List filters, variant endpoints,
images and categories have no automated backend tests yet; they were checked by hand (slice log in PROGRESS.md).

## 12. Postman and environment variables

The [collection](../postman/FashionCatalog.postman_collection.json) and
[local environment](../postman/local.postman_environment.json) run in order: Categories, Products, Variants, Stock,
Images, Edge cases. Scripts store ids and ETags; Edge cases shows 400, 404, 409, 412, 422 and 428.

| Variable | Used by | Default | Notes |
| --- | --- | --- | --- |
| `POSTGRES_USER` | docker compose | `fashion` in `.env.example` | required |
| `POSTGRES_PASSWORD` | docker compose | none (placeholder in `.env.example`) | required |
| `POSTGRES_PORT` | docker compose | `5433` | host port |
| `Database__ConnectionString` | API | none | required; or user-secret `Database:ConnectionString` |
| `Cors__AllowedOrigins__0` | API | `http://localhost:5173` | allowed browser origins (array) |
| `VITE_API_BASE_URL` | web | `http://localhost:5080` in `web/.env.example` | required; visible in the browser |
| `ASPNETCORE_ENVIRONMENT` | API | `Development` (launch profile) | Development: migrations, seed, Swagger UI |

## 13. Limitations and future improvements

### Simplified on purpose

| Area | Now | Improvement (Designed, not implemented) |
| --- | --- | --- |
| Stock | Column on the variant; the reason is only logged | `stock_movements` table |
| Cache | In memory per instance; old-copy race (section 8) | Redis level and backplane; shorter expiry |
| Paging and list speed | Offset paging; some scans (section 8) | Keyset paging, better-fitting indexes |
| Images | Local folder, buffered, no resizing or re-ordering, no alt text input | Blob storage, CDN, thumbnails |
| Search | Case-insensitive, not accent-insensitive | `unaccent` |
| Attributes | `jsonb` without a schema; not editable in the UI | `attribute_definitions` table, dynamic fields |
| Slugs | Regenerated when the name changes, no redirects | Slug history |
| Categories | Read-only, two levels in the filter | Category management, deeper tree |
| Edit in the UI | Several requests, not atomic; variants are deactivated, not removed | One combined endpoint |
| Deployment | HTTP only; automatic migrations and Swagger in Development only | Migrations as a deployment step, TLS at a proxy |
| UI | English, light theme | Translations, themes |

### Known gaps in consistency and validation

- **Rules checked per request.** "Active needs an active variant", case-insensitive colours and the 10-image limit can
  be broken by simultaneous requests. SKU uniqueness and stock are not affected. Improvement: lock the product row in
  those writes (**Designed, not implemented**).
- **Stale variant update without changes.** If the submitted values equal the stored ones, EF Core sends no UPDATE and
  the API answers 200 instead of 412. No data is lost.
- **Stock changes affect the variant version,** so editing a variant whose stock moved gives 412 until it is reloaded.
- **Extreme input gives 500.** Total stock of a product or an adjustment beyond the 32-bit range, very large page
  numbers, and NUL characters in text are not limited yet. A product whose total stock is beyond that range also makes
  list pages that contain it fail. Improvement: stricter limits in the validators.
- **Enums** are written as strings, but numeric values are also accepted as input.

### Designed, not implemented

- Authentication and roles (JWT bearer, Admin role)
- `Idempotency-Key` on POST requests
- `attribute_definitions` table and dynamic attribute fields
- Redis, rate limiting, outbox events, audit history
