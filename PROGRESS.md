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
- Infrastructure: `AppDbContext` (Npgsql + snake_case, no entities yet), `DatabaseOptions` validated on start,
  DB health check, `AddInfrastructure(configuration)`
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

## Designed only (not built)

- Authentication / roles (JWT bearer, Admin role)
- Idempotency-Key on POST
- `attribute_definitions` table and dynamic attribute fields
- Redis, rate limiting, outbox events, audit history

## Slice log

| Slice | Status | Notes |
| --- | --- | --- |
| B0 Scaffold | Done | Build OK; `docker compose up -d` healthy; `dotnet run` → `/health` 200 (503 with DB stopped), `/swagger` 200 (Scalar swapped for Swagger UI on request; built-in OpenAPI document kept), `/openapi/v1.json` 200, unknown route → 404 ProblemDetails with traceId, CORS preflight from :5173 OK. No tests yet (B6). EF/Npgsql pinned to 10.x (11.x targets .NET 11); FluentAssertions pinned to 7.2.0 (v8 needs a commercial licence). |
