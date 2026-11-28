# Build plan and prompts

Paste one prompt at a time into Claude Code. After each slice: review the diff, run it, commit,
then move on. Times are targets for tonight (start ~22:00).

---

## Kickoff (paste once, at the start of the session)

```
Read CLAUDE.md, docs/requirements.md, docs/plan.md and PROGRESS.md.
Then summarise in 10 lines: what we are building, the backend architecture, and the
three most important consistency rules. Do not write any code yet.
```

---

## Backend

### B0 · Scaffold (20 min)

```
Do slice B0 only.
- Create the solution FashionCatalog.sln with src/FashionCatalog.Api (.NET 10, controllers) and
  tests/FashionCatalog.Api.Tests (xUnit).
- docker-compose.yml with postgres:17 (db fashion_catalog, user/password from .env), a volume and a healthcheck.
- .env.example, .gitignore (dotnet + node + .env + wwwroot/uploads), editorconfig.
- Add packages: Npgsql.EntityFrameworkCore.PostgreSQL, EFCore.NamingConventions, Microsoft.EntityFrameworkCore.Design,
  FluentValidation.DependencyInjectionExtensions, Microsoft.Extensions.Caching.Hybrid, Scalar.AspNetCore,
  Serilog.AspNetCore. Tests: FluentAssertions, Testcontainers.PostgreSql, Microsoft.AspNetCore.Mvc.Testing.
- Program.cs: DI registrations, ProblemDetails, GlobalExceptionHandler (Common/), OpenAPI + Scalar,
  CORS for http://localhost:5173 from config, /health with a DB check, static files, Serilog request logging.
- Common/ exceptions as listed in CLAUDE.md, mapped in GlobalExceptionHandler.
Make sure `docker compose up -d` and `dotnet run` work and /scalar opens. Update PROGRESS.md and stop.
```

### B1 · Domain, DbContext, migration, seed (25 min)

```
Do slice B1 only.
- Domain entities and enums exactly as in CLAUDE.md "Data model".
- Infrastructure/AppDbContext with IEntityTypeConfiguration classes: snake_case, jsonb attributes,
  xmin Version tokens, check constraints, unique and partial indexes, GIN index on attributes,
  pg_trgm extension + trigram index on name, global query filter for soft delete.
- Initial migration.
- Seed on startup in Development only, if empty: 4 categories (Men>Shirts, Women>Dresses ...)
  and ~12 products with 2-4 variants each, realistic VND prices, Vietnamese and English names.
Apply the migration, run the app, show me the generated SQL for product_variants. Update PROGRESS.md and stop.
```

### B2 · Product CRUD + validation (45 min)

```
Do slice B2 only: Features/Products.
- DTOs (records): CreateProductRequest (with variants), UpdateProductRequest, ProductDto, ProductListItemDto, VariantDto.
- FluentValidation validators with all business rules from CLAUDE.md (incl. duplicate size/color,
  SKU format, price decimals, Active needs an active variant). Normalise: trim, SKU upper-case, slug from name.
- ProductService + ProductsController for GET by id, POST, PUT (If-Match / ETag / 412 / 428), DELETE (soft).
- GET by id returns the ETag header and honours If-None-Match → 304.
- Map unique-violation 23505 to 409 with the field name in ProblemDetails.
Test the happy path and each error code with curl or the .http file, and show me the results.
Update PROGRESS.md and stop.
```

### B3 · List endpoint (20 min)

```
Do slice B3 only: GET /api/v1/products with the filters, sort and paging from CLAUDE.md.
- Query object with validation (pageSize max 100, unknown sort → 400).
- AsNoTracking + projection; price range and size/color filters work through variants;
  q uses ILIKE on name (trigram index).
- Response { items, page, pageSize, totalCount }; list items show min/max price, total stock, variant count, thumbnail.
Show me the SQL EF generates for a filtered query. Update PROGRESS.md and stop.
```

### B4 · Variants + atomic stock (30 min)

```
Do slice B4 only: Features/Variants.
- POST /products/{id}/variants, PUT /products/{id}/variants/{variantId} (If-Match on the variant Version).
- POST /variants/{variantId}/stock-adjustments { delta (non-zero, |delta| <= 10000), reason (required) }
  using the single conditional UPDATE ... RETURNING from CLAUDE.md (ExecuteSql / SqlQuery, parameterised).
  0 rows → 404 if the variant does not exist, else 422 with current stock in the ProblemDetails.
Explain in 3 lines why this is safe under concurrency. Update PROGRESS.md and stop.
```

### B5 · Caching + images (25 min)

```
Do slice B5 only.
- HybridCache for GET /products/{id} (key and tag product:{id}, 10 min). Invalidate by tag after every
  successful write to the product, its variants, stock or images. Never read stock from cache for decisions.
- Images: POST /products/{id}/images (multipart, jpg/png/webp, max 5 MB, check magic bytes not just the
  extension), save to wwwroot/uploads/{productId}/{guid}.{ext}, return the URL; DELETE removes file + row.
  Put file storage behind an IFileStorage interface so Azure Blob can replace it later.
Update PROGRESS.md and stop.
```

### B6 · Tests (30 min)

```
Do slice B6 only: tests/FashionCatalog.Api.Tests.
- Integration tests with Testcontainers PostgreSQL + WebApplicationFactory (one shared container fixture):
  1. 100 parallel stock adjustments of -1 on a variant with stock 10 → exactly 10 succeed (200), 90 get 422, final stock 0.
  2. Two PUTs with the same ETag → first 200, second 412.
  3. PUT without If-Match → 428.
  4. Duplicate SKU → 409.
  5. Invalid create (negative price, duplicate size/color) → 400 with field errors.
  6. Deleted product → 404.
- A few unit tests for the CreateProductRequest validator.
Run them all and show me the output. Update PROGRESS.md and stop.
```

### B7 · Postman + README (20 min, can be done after the front-end)

```
Do slice B7 only.
- postman/FashionCatalog.postman_collection.json and postman/local.postman_environment.json
  (baseUrl, productId, variantId, etag). Folders: Products, Variants, Stock, Images, Categories, Edge cases.
  Test scripts save ids and the ETag; the Edge cases folder demonstrates 400, 404, 409, 412, 422, 428.
- README.md: overview, architecture summary, how to run (docker compose, migrations, dotnet run, npm run dev),
  environment variables table, endpoint table, design decisions (why PostgreSQL, concurrency, caching),
  limitations and future improvements (take them from PROGRESS.md).
Update PROGRESS.md and stop.
```

---

## Front-end (open a second Claude Code session in web/ once B4 works)

### F0 · Scaffold (20 min)

```
Read web/CLAUDE.md and the root CLAUDE.md. Do slice F0 only.
- Vite React 19 + TypeScript strict in web/, Tailwind + shadcn/ui (button, input, select, table, dialog,
  form, badge, skeleton, sonner), React Router with lazy routes, QueryClient provider, RootErrorBoundary.
- src/lib/apiClient.ts (Axios, VITE_API_BASE_URL, ProblemDetails → typed ApiError), .env.example, .nvmrc (22).
- Generate src/types/api.d.ts with openapi-typescript from http://localhost:<api-port>/openapi/v1.json (add an npm script).
- App shell: sidebar (Products), top bar.
Run it, update PROGRESS.md and stop.
```

### F1 · Product list (30 min)

```
Do slice F1 only: features/products api layer (queryKeys, productsApi, hooks) and ProductListPage.
- Filters (search debounced 300 ms, category, status, price range, size, color) + sort + page in URL params.
- Table: thumbnail, name, variants, price range (VND format), total stock, status badge, row actions.
- placeholderData keepPreviousData, skeleton rows, empty state with "Clear filters", error state with retry.
Update PROGRESS.md and stop.
```

### F2 · Create / edit form (40 min)

```
Do slice F2 only: ProductEditPage (create and edit) with ProductForm and VariantFields (useFieldArray).
- Zod schema mirroring the backend rules. Server 400 errors mapped to fields with setError; 409 on the SKU field.
- Edit: keep the ETag from GET, send If-Match. On 412 show a dialog to reload the latest version.
- Save disabled while pending; toast on success; invalidate list + detail queries; confirm before leaving with unsaved changes.
Update PROGRESS.md and stop.
```

### F3 · Stock + images + delete (30 min)

```
Do slice F3 only.
- StockDialog per variant (delta, reason), 422 shown inline with current stock.
- ImageUploader with react-dropzone: type/size check before upload, upload progress, per-file error and retry, delete image.
- Delete product with a confirm dialog.
- Make sure every route is lazy-loaded and has an error element. Add 2-3 Vitest + MSW tests (form validation, 412 dialog).
Update PROGRESS.md and stop.
```

---

## Before submitting (morning)

```
Review the whole repo against docs/requirements.md and CLAUDE.md. List anything missing, inconsistent,
or that I might not be able to explain, ordered by importance. Do not change code.
```
