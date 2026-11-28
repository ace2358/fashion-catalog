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
  static files, Serilog console + request logging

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
