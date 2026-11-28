# Progress

Updated by Claude Code after every slice. Used to keep the docs honest:
"Implemented" items are in the code; "Designed only" items are in the docs as future work.

## Implemented

- Solution with four projects (Domain, Application, Infrastructure, Api) + test project;
  references Api → Application + Infrastructure, Infrastructure → Application + Domain, Application → Domain
- docker-compose PostgreSQL 17 (db `fashion_catalog`, credentials from `.env`, named volume, `pg_isready` healthcheck,
  host port 5433 by default)
- Application: typed exceptions with a stable `code` (`AppException` base + NotFound/Conflict/BusinessRule/
  PreconditionFailed/PreconditionRequired), `IAppDbContext`, `AddApplication()` (validators, HybridCache 10 min)
- Error codes as constants in `Application/Common/Errors/ErrorCodes` ("area.reason" format): `validation.failed`,
  `request.concurrency_conflict`, `db.unique_violation`, `db.check_violation`, `server.internal_error`
- Infrastructure: `AppDbContext` (Npgsql + snake_case), `DatabaseOptions` validated on start,
  DB health check, `AddInfrastructure(configuration)`
- Domain: `Category`, `Product`, `ProductVariant`, `ProductImage`, `ProductStatus`, `IAuditableEntity`;
  Guid v7 ids set in the domain; `Product.HasActiveVariant()` rule; no package references
- Schema (migration `InitialCreate`): snake_case tables; `attributes` jsonb (default `{}`) with GIN index;
  `xmin` concurrency token on products and variants; CHECK price >= 0, stock >= 0, status in enum values;
  unique sku (never reused), unique (product_id, size, color), unique slug among non-deleted products (partial);
  `(category_id, status, created_at desc)` index; pg_trgm extension + trigram index on name;
  soft-delete query filter on products, also applied to their variants and images
- `AuditableEntityInterceptor` sets CreatedAt/UpdatedAt from `TimeProvider`
- Development startup applies migrations and seeds (idempotent): 6 categories (Men > Shirts/Trousers,
  Women > Dresses/Skirts), 12 products (Vietnamese + English names, fictional brands), 33 variants, VND prices,
  one Draft and one Archived product, one inactive and some out-of-stock variants
- Api: `GlobalExceptionHandler` → ProblemDetails (400/404/409/412/422/428/500, plus 23505/23514/concurrency
  backstops), `traceId` + `instance` on every problem, JSON options (enums as strings, unknown properties rejected),
  OpenAPI + Swagger UI (Development), CORS from config (exposes `ETag`, `Location`), `/health` with DB check,
  static files, Serilog console + request logging (outermost, so handled 4xx are logged with their real status)
- Products API (`/api/v1/products`), `ProductsController` + `ProductService`:
  - `GET /{id}`: product + variants + images (one projected, untracked query); `ETag` = product xmin (for If-Match);
    `Cache-Control: no-cache`; no If-None-Match/304 (removed in B4, see slice log)
  - `POST`: product with 1–50 variants in one `SaveChanges` → 201 + `Location` + `ETag`
  - `PUT /{id}`: product fields only; `If-Match` required (missing → 428 `request.if_match_required`,
    stale/invalid/`*` → 412 `product.concurrency_conflict`); EF sends `UPDATE ... WHERE id = @id AND xmin = @version`;
    200 + new `ETag`
  - `DELETE /{id}`: soft delete (`DeletedAt` from `TimeProvider`) → 204; afterwards 404 everywhere
- Validation (FluentValidation, called from the service after normalising: trim, SKU/size upper-case, blank → null):
  name 2–200 with at least one letter/digit, description ≤ 4000, brand ≤ 100, category required and must exist (400),
  status in enum, ≤ 50 attribute keys (≤ 50 chars); variants: SKU 3–64 `[A-Z0-9-]`, size ≤ 20, colour ≤ 50,
  price ≥ 0 with ≤ 2 decimals, stock ≥ 0, no duplicate SKU or size/colour within the request.
  Field errors use camelCase paths (`variants[1].price`). Length limits are constants on the entities, shared with EF.
- JSON: unknown properties, missing required properties, nulls for non-nullable fields and numbers sent as strings → 400
  (`RespectNullableAnnotations`, `RespectRequiredConstructorParameters`, strict number handling); serializer messages
  hidden; same JSON settings for MVC and OpenAPI so the document shows enums as strings
- Business rules: "Active needs an active variant" in `Product.CanHaveStatus` → 422 `product.no_active_variant`
  (create and update); slug generated from the name (Vietnamese diacritics removed, `đ` → `d`)
- Conflicts → 409 with `field`: SKU checked before insert, including SKUs of deleted products (`sku.duplicate`,
  `variants[i].sku`); unique-index violations mapped in `AppDbContext.SaveChangesAsync` by index name
  (`product.name_duplicate` / `sku.duplicate` / `variant.duplicate`), so races also give 409
- `FashionCatalog.Api.http` with the happy path and every error case
- `GET /api/v1/products` (list) → `PagedResponse<ProductListItemDto> { items, page, pageSize, totalCount, totalPages }`:
  - filters: `q` (case-insensitive name search via `ILIKE`, `%`/`_`/`\` escaped, served by the trigram index),
    `categoryId` (the category or its children), `status`, and variant filters `minPrice`/`maxPrice`/`size`/`color`
    that must all match the SAME variant (one `EXISTS` subquery; size/colour case-insensitive)
  - sort: `name`, `-name`, `price`, `-price` (cheapest variant), `createdAt`, `-createdAt` (default); `id` tie-breaker
    for stable paging
  - paging: `page` ≥ 1, `pageSize` 1–100 (default 20); invalid sort/page/pageSize/price range → 400 with field errors
  - list items: min/max price, total stock, variant count, first image as thumbnail — all computed in SQL
    (`AsNoTracking` + projection, `COUNT(*)` + one page query; the page query is skipped when the page is empty)
  - `ILIKE` lives in `AppDbContext.ProductsWithNameContaining` (Npgsql-specific, kept out of Application)
- Variants (`VariantsController` + `VariantService`):
  - `POST /api/v1/products/{productId}/variants` (same body and rules as variants on product create) → 201,
    `Location` = the product, `ETag` = variant version; unknown product → 404; same size/colour in the product
    (colour case-insensitive, `Product.HasVariantWith`) → 409 `variant.duplicate`; SKU taken (also by deleted
    products) → 409 `sku.duplicate` with `field: sku`
  - `PUT /api/v1/products/{productId}/variants/{variantId}` (size, colour, price, isActive; SKU and stock cannot
    change here): `If-Match` = variant version (428/412 `variant.concurrency_conflict`, xmin in the UPDATE WHERE);
    deactivating the last active variant of an Active product → 422 `product.no_active_variant`; 200 + new `ETag`
- Stock: `POST /api/v1/variants/{variantId}/stock-adjustments { delta, reason }` → 200 `{ variantId, stock }`:
  - ONE parameterised SQL statement in `StockWriter` (behind `IStockWriter`):
    `UPDATE product_variants SET stock = stock + @delta WHERE id = @id AND stock + @delta >= 0 AND <product not
    deleted> RETURNING stock`; no read-modify-write in C#; CHECK (stock >= 0) is the backstop
  - 0 rows → variant missing or product deleted → 404 `variant.not_found`, else 422 `stock.insufficient` with
    `currentStock`; delta non-zero and |delta| ≤ 10,000, reason required (≤ 200) → 400 otherwise
  - verified: 100 parallel −1 on stock 10 → exactly 10×200, 90×422, final stock 0
  - reason written to the structured log (no stock ledger in v1)
- `ETagHelper.ParseIfMatch` shared by product and variant updates (428 missing, 412 unparseable/stale)
- Caching: `GET /products/{id}` reads through HybridCache (key and tag `product:{id}`, 10 min, in-memory).
  The tag is removed AFTER every successful write: product PUT/DELETE, variant add/update, stock adjustment
  (`StockWriter` returns the product id) and image upload/delete. PUT re-reads and re-fills the cache.
  "Not found" is thrown inside the cache factory, so it is never cached. Stock decisions never read the cache.
  Verified by counting SQL commands: repeat GET = 0 queries; GET after each kind of write = fresh data.
- Images (`ProductImagesController` + `ImageService`):
  - `POST /api/v1/products/{productId}/images` (multipart `file` + `altText`) → 201 `{ id, url, sortOrder, altText }`,
    `Location` = the product; type detected from magic bytes (JPEG `FF D8 FF`, PNG `89 50 4E 47…`,
    WebP `RIFF….WEBP`), never from the file name or Content-Type; file name generated server-side
    (`{productId}/{guid v7}.{ext}`); empty/missing/over 5 MB/wrong type → 400 `errors.file`; body over ~5 MB → 413
    `request.too_large`; max 10 images per product (`Product.CanAddImage`) → 422 `image.limit_reached`;
    unknown product → 404; if the DB save fails the stored file is deleted again
  - `DELETE /api/v1/products/{productId}/images/{imageId}` → 204: row first, then file (a failed file delete only
    leaves an unused file, logged as a warning); unknown → 404 `image.not_found`
  - `IFileStorage` (Application) → `LocalFileStorage` (Infrastructure): `wwwroot/uploads`, served by static files at
    `/uploads/...`; paths are checked to stay inside the upload folder
- `GET /api/v1/categories` → flat list `{ id, name, slug, parentId }`, top-level first, then by name
- Request body limit 1 MB (Kestrel); the upload action allows ~5 MB. Too large → 413 `request.too_large`
  (`BadHttpRequestException` mapped in `GlobalExceptionHandler`; `ReadFormBeforeBinding` filter makes the
  upload's 413 reach the handler instead of becoming a 400 inside model binding)

- Tests (`tests/FashionCatalog.Api.Tests`, 25 tests, `dotnet test`, Docker required):
  - Integration (Testcontainers PostgreSQL 17 + `WebApplicationFactory`, one shared container via the "Api"
    collection, environment "Testing" so no seed; each test creates its own data with unique SKUs/names):
    100 parallel stock −1 on stock 10 → exactly 10×200, 90×422 `stock.insufficient`, final stock 0;
    two PUTs with the same ETag → 200 then 412 `product.concurrency_conflict`; PUT without If-Match → 428;
    duplicate SKU → 409 `sku.duplicate` with `field`; negative price + duplicate size/colour → 400 with
    `variants[0].price` and `variants[1].color`; deleted product → 404 (also after being cached);
    create → 201 with Location and ETag; stock below zero → 422 with `currentStock`; stock change → next GET
    shows it (cache invalidation)
  - Unit: `CreateProductRequestValidator` (name, empty variants, price sign/decimals, SKU format, duplicate
    SKU and size/colour in a request), `Product.CanHaveStatus` / `HasVariantWith`, `SlugGenerator` (Vietnamese)

- Postman (`postman/`): collection with 6 folders / 22 requests (Categories, Products, Variants, Stock, Images,
  Edge cases), test scripts that check status + ProblemDetails `code` and store ids/ETags in the environment;
  Edge cases shows 400, 404, 409, 412, 422 (×2), 428; local environment file; `sample.png` for the upload
- README: overview, how to run (Docker, user-secrets, migrations, tests, Postman/Newman), API and error tables,
  architecture, database, design decisions (PostgreSQL, concurrency, atomic stock, caching, validation,
  uploads), environment variables, limitations and future improvements

- Design report: `docs/design.md` (decisions, rejected alternatives, edge-case table, limitations)

- Front-end scaffold (`web/`, F0):
  - Vite + React 19 + TypeScript strict, Tailwind 4 + shadcn/ui (button, input, label, select, table, dialog, form, badge,
    skeleton, sonner), `@/` import alias, oxlint, `.nvmrc` (22), `.env.example` (`VITE_API_BASE_URL` = API origin)
  - `lib/apiClient.ts`: the only Axios instance; every failure becomes a typed `ApiError` (`status` or null when there
    was no response, `code`, `fieldErrors`, `isRetryable`); cancelled requests stay `CanceledError`
  - `types/api.d.ts` generated by `npm run gen:api`; `ProblemDetails` = generated type + the extension members
    (`code`, `traceId`, `field`, `currentStock`)
  - `app/`: QueryClient (retries only network/5xx, max 2; mutations never), data router, `React.lazy` pages, error element
    on the root and on every page, app shell (sidebar + top bar), 404 page; `/` redirects to `/products`
- Product list page (`/products`, F1):
  - `features/products/api`: `queryKeys`, `productsApi` (types from `api.d.ts`, `signal` passed to Axios), `useProducts`,
    `useCategories`
  - filters (name search, category tree, status, min/max price, size, colour), sort and page live only in the URL
    (`useProductListParams`); typed filters are debounced 300 ms (`DebouncedInput`); a filter change returns to page 1;
    invalid URL values are ignored; only page changes add a history entry
  - table: lazy 40x40 thumbnail, name with brand and category, variant count, price range (VND, vi-VN), total stock, status
    badge, Edit link; 10 rows per page
  - skeleton rows on first load, previous rows kept (dimmed) while fetching, empty state with "Clear filters",
    page past the end, network/5xx error with "Try again", 400 error with the field messages and "Clear filters"
- Create and edit pages (`/products/new`, `/products/:id`, F2):
  - `ProductForm` + `VariantFields` (`useFieldArray`); Zod schemas mirror the backend rules (trim, SKU/size upper-case, limits,
    price decimals, duplicate SKU and size/colour, Active needs an active variant, max 50 variants on create)
  - server errors (`lib/serverErrors`): 400 `errors` and 409 `field` shown on the field (also variant rows), 422
    `product.no_active_variant` on the status or the row, anything else as a form-level message
  - edit (`lib/saveSteps`): only the needed requests, in a safe order (product first; last when it becomes Active;
    deactivations after other variant changes); product PUT sends the ETag from GET, variant PUT its own version;
    a partly failed save tells the user, and Save then continues with what is missing; attributes are sent back unchanged
  - 412 opens `ConcurrencyConflictDialog` (reload latest / keep editing); background refetches never replace the ETag in use
  - Save disabled while pending (one request per save), toasts, list + detail queries invalidated, unsaved-changes prompt
    (links, Back button, reload/close tab), skeleton, not-found and error states
- Stock, images, delete (F3):
  - `StockDialog` per saved variant (delta, reason; Zod rules like the API); 422 `stock.insufficient` inline on the field with
    the current stock; no answer from the server → warns that the change may have been applied (never retried)
  - after an adjustment the edit form takes the variant's new version, but only if nobody else edited the variant
    (`lib/stockChange`), so the next save neither fails with 412 for our own change nor overwrites someone else's
  - `ImageUploader` (react-dropzone): type and size checked before upload (JPEG/PNG/WebP, 1 byte–5 MB), one upload after the
    other with progress, per-file error, Retry (not for a 400: the same file cannot succeed), Dismiss; disabled at 10 images
  - delete image and delete product (list row and edit page) with a confirm dialog that shows API errors; deleting a product
    with unsaved edits does not ask to save them
  - every route is lazy-loaded and has an error element
  - tests (Vitest + React Testing Library + MSW, `npm test -- --run`, 3): client validation sends no request; stale ETag → 412 dialog →
    reload latest; stock 422 inline, then a valid adjustment, then a save with the new version

## Simplified on purpose (v1)

- Stock stored on `product_variants` (no separate inventory table or stock ledger)
- HybridCache in-memory only (Redis is the scale-out step)
- Images saved to `wwwroot/uploads` (Azure Blob + CDN is the production step)
- Offset paging capped at 100 (keyset/cursor paging is the improvement)
- HTTP only for local dev (no HTTPS redirection; TLS would terminate at a reverse proxy in production)
- OpenAPI/Swagger UI exposed in Development only
- Migrations applied automatically on startup in Development (production would run them as a deploy step)
- SKUs are never reused, even after their product is soft-deleted (plain unique index)
- Product attributes stored as `JsonDocument`/jsonb without a schema (typed attribute definitions are future work)
- Changing a product's name regenerates its slug (no slug history / redirects)
- POST/PUT re-read the product after saving (one extra query) so the response is exactly what GET returns
- Lists are not cached; offset paging (`COUNT(*)` on every request)
- Name search is case-insensitive but not accent-insensitive ("vay" does not find "váy"; `unaccent` is the fix)
- Category filter covers two levels (category + direct children), matching the seeded tree
- Variant subqueries in the list repeat a join to `products` for the soft-delete filter (cheap PK lookups,
  kept so a deleted product's variants can never leak)
- No stock ledger/history: the adjustment reason is only logged (a `stock_movements` table is the improvement)
- A variant's version (xmin) also changes on every stock adjustment, so editing a variant whose stock moved since
  it was loaded returns 412 (safe, but can ask the admin to reload more often)
- Size/colour uniqueness ignores colour case in code only; the database index is case-sensitive, so two
  simultaneous requests with "Red" and "red" could both succeed
- "Active product needs an active variant" is checked per request: two admins deactivating the last two
  active variants at the same moment could both succeed (would need a lock on the product row)
- GET /products/{id} has no If-None-Match/304 (removed in B4, see slice log)
- HybridCache is in-memory per instance: with several API instances, invalidation is local (Redis as the
  distributed level + a backplane is the scale-out step). A GET that started before a write can, in a rare
  race, put the old version back in the cache; the 10-minute expiry bounds it
- Images: uploads are buffered in memory (max 5 MB each); no resizing/thumbnails; no image re-ordering endpoint;
  image URLs are relative (`/uploads/...`), the client prefixes the API origin
- The 10-image limit is checked per request: parallel uploads can exceed it and share a sort order (30 parallel uploads
  stored 19 images)
- A variant PUT with a stale version and unchanged values returns 200, not 412 (EF sends no UPDATE)
- Extreme input gives 500: total stock or an adjustment beyond 32 bits (a product like that also breaks list pages that
  contain it), very large page numbers, NUL characters in text
- List speed (100,000 generated products): name search uses its index; default list, category, size/colour and price
  sort scan (numbers in `docs/design.md`); the composite category index is not used because of the parent-category OR
- Framework errors (unknown route, 405, 415) have no `code`; numeric enum values are accepted as input
- `GET /categories` returns a plain array (small reference data), not `PagedResponse`
- Missing-property errors from the JSON serializer are reported under `$` without the field name
  (the generic message hides .NET type names)
- Front-end: light theme only; no i18n (English UI)
- Editing a product is several requests (the API saves product and variants separately), so it is not atomic: a failure
  half-way keeps the earlier steps and says so (one combined endpoint would fix it)
- Edit form: variants cannot be removed, only deactivated; SKU and stock are read-only for saved variants (stock: F3);
  attributes are not editable; swapping size/colour between two variants in one save gives 409
- Images: no alt text input (the API supports it) and no re-ordering; uploads continue, without a prompt, if the page is left
- After a partly saved edit, typing the old values back counts as "no unsaved changes" for the leave prompt
- Product list: page size fixed at 10; size and colour are free-text filters (exact match, like the API); if a background
  refresh fails, the last loaded rows stay visible without a message

## Designed only (not built)

- Authentication / roles (JWT bearer, Admin role)
- Idempotency-Key on POST
- `attribute_definitions` table and dynamic attribute fields
- Redis, rate limiting, outbox events, audit history

## Slice log

| Slice | Status | Notes |
| --- | --- | --- |
| B0 Scaffold | Done | Build OK; `docker compose up -d` healthy; `dotnet run` → `/health` 200 (503 with DB stopped), `/swagger` 200, `/openapi/v1.json` 200, unknown route → 404 ProblemDetails with traceId, CORS preflight from :5173 OK. No tests yet (B6). EF/Npgsql pinned to 10.x (11.x targets .NET 11); FluentAssertions pinned to 7.2.0 (v8 needs a commercial licence). |
| B1 Domain + DB | Done | Migration applied and seed ran on startup (6/12/33 rows); second start logs "Seed skipped". Verified in psql: all indexes and CHECKs present, xmin changes on UPDATE, CHECK rejects stock -1, inactive variant stored as false. Design-time decision: SKUs never reused (CLAUDE.md updated). |
| B1 review fixes | Done | Post-merge review with the new project skills. ef-migration checklist passed (snake_case, CHECKs, partial/GIN/trigram indexes, no real xmin column, no pending model changes). Fixed: inline error codes → `ErrorCodes` constants (generic codes renamed to "area.reason"); `DatabaseSeeder.SeedAsync` split (data moved to `CreateProducts`), re-verified on a throwaway DB (6/12/33). |
| B2 Product CRUD | Done | 22 curl scenarios pass (200/201/204/304/400/404/409/412/422/428), incl. reuse of a deleted product's slug (201) and of its SKU (409). Race: 5 parallel PUTs with one ETag → 1×200, 4×412. Log clean (0 WRN/ERR). Fixed on the way: request logging logged handled 4xx as 500 (pipeline order); OpenAPI showed enums as integers (MVC vs HTTP JSON options); EF logged expected unique violations at Error. Deferred by plan: integration tests (B6), cache invalidation (B5, no cache yet), `ProductListItemDto` (B3). |
| B3 Product list | Done | 22 list scenarios pass (filters, sorts, paging, past-the-end page, 6×400). Verified escaping: "50%" matches only the literal, "50_" matches nothing. EXPLAIN shows `ix_products_name_trgm` serving `ILIKE` (on 12 rows the planner may prefer the partial slug index). OpenAPI lists camelCase query params and `PagedResponseOfProductListItemDto`. Fixed on the way: two-argument `EF.Functions.ILike` generates `ESCAPE ''` (escaping off) → pass `\` explicitly. Tests deferred to B6. |
| B4 Variants + stock | Done | 24 scenarios pass (201/200/400/404/409/412/422/428). Stock race: 100 parallel −1 on stock 10 → exactly 10×200, 90×422, final 0 (counted with one result file per request). Log clean. Design change (agreed): GET /products/{id} no longer answers 304 — its ETag is the product row version, which variant/stock changes do not touch, so a 304 could serve stale stock; now `Cache-Control: no-cache`, ETag kept for If-Match (CLAUDE.md, plan.md updated). Stock SQL extends the CLAUDE.md statement with a soft-delete EXISTS (raw SQL bypasses query filters). POST variant reuses `CreateVariantRequest`. Tests deferred to B6, cache invalidation to B5. |
| B5 Cache + images + categories | Done | 24 scenarios pass. Cache verified by counting SQL commands per GET (repeat GET = 0; fresh data after stock, variant, product, image writes; 404 never cached). Upload accepts real PNG/JPEG/WebP bytes, rejects a renamed .exe and HTML (magic bytes), empty/missing/oversized files (400), 7 MB body (413), 11th image (422); delete removes row and file. Fixed on the way: a too-large multipart body was turned into a 400 with an internal message by MVC model binding → `ReadFormBeforeBinding` resource filter; `RequestFormLimits` dropped so one limit applies. Tests deferred to B6. |
| B6 Tests | Done | 25/25 pass, 4 runs in a row (~25 s each, mostly container start-up). Assertions check status AND ProblemDetails `code`/`errors`/`field`. Infrastructure: `ApiFactory` (container + factory in one class, migrations + one test category on start), `TestData` builders, `HttpExtensions` (API JSON options, If-Match helper, ProblemDetails readers). Testcontainers 4.17: image passed to the `PostgreSqlBuilder` constructor (parameterless one is obsolete). README: how to run tests. |
| B7 Postman + README | Done | Collection generated from a script (valid JSON, 23 scripts pass `node --check`). Newman itself was not run here (downloading it was not permitted in this session); instead every request was sent in order against the running API with variables substituted: 22/22 got the expected status and `code`. README rewritten for reviewers; front-end documented as in progress. |
| F0 Front-end scaffold | Done | `npm run build` and `npm run lint` clean; no front-end tests yet (Vitest comes in F3). Checked in headless Chrome against the running API: `/` → `/products`, 404 page, blocked page chunk → error boundary inside the shell, no overflow at 390 px; `apiClient` 200, readable ETag (CORS), 400 with field errors, 404, 428, aborted, API down. Run on Node 24 (only version on this machine), not on 22. TypeScript pinned to 5.9 (openapi-typescript 7 needs 5.x); React Router 8 needs Node ≥ 22.22. shadcn: the current Radix style has no `form`, so it comes from the `new-york-v4` registry; `cn` (by the shadcn author) replaces clsx + tailwind-merge; `next-themes` removed. oxlint is the linter of the Vite template. |
| F1 Product list | Done | `npm run build` and `npm run lint` clean; Vitest tests come in F3. Checked in headless Chrome against the running API: paging + Back, debounced search (1 request for 2 keystrokes), two filters changed in quick succession, reload keeps filters, clear, category tree, sort, empty, page 99, min > max (400), invalid URL values, price range; with simulated responses: slow API (skeleton, previous rows kept), API down (3 attempts, error, retry works), thumbnail. No page overflow at 390 px. |
| F2 Create / edit form | Done | `npm run build` and `npm run lint` clean; Vitest tests come in F3. Checked in headless Chrome against the real API on a throwaway database: client rules, 409 SKU (create and edit row) and name, created (1 POST even with a forced second submit) without leave prompt, edit = PUT product + PUT variant + POST variant with the right If-Match, 412 on product and on variant (stock moved) + reload + save again, partial failure + retry, status/variant ordering both ways, leave prompts, deleted/unknown product, no overflow at 390 px. The 400 mapping used a simulated response (the client rules catch real ones first). Fixed on the way: a forced submit while saving sent a second POST. shadcn `textarea` added; `FormField` got the third React Hook Form type parameter; `ListMessage` renamed to `MessagePanel`. |
| F3 Stock + images + delete | Done | `npm run build`, `npm run lint` clean; 3/3 tests pass, and each was checked to fail when the behaviour it covers is broken. Checked in headless Chrome against the real API on a throwaway database and upload folder: stock rules, 422, adjust + save without 412, edited elsewhere + adjust → still 412, no answer; rejected files (no request), renamed text file (400), two uploads in order, 4 MB with progress, network error + Retry, 11th image (422), image and product delete incl. already deleted elsewhere (404), product save after uploads without 412, no overflow at 390 px. Files were chosen through the file input; the drag-and-drop gesture itself was not exercised. Versions: react-dropzone 20.2, Vitest 5.1, RTL 16.3, MSW 3.0 (`onUnhandledFrame` replaces `onUnhandledRequest`), jsdom 31 (needs Node ≥ 22.22.2). |
| Review + design report | Done | Whole repo reviewed against the brief; probes against a throwaway database (findings above). Forced race with one reader: 13 of 60 products kept an old cached copy after a stock write (known trade-off, kept at 10 minutes). Cache, 500s and races not changed in code. `docs/design.md` written; README corrected (cache race, "never 500", "index-backed", `code`, image limit). Tests at review: 25/25 backend, 3/3 front-end. |
