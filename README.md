# FashionCatalog

Product management API (.NET 10, PostgreSQL 17) and React admin front-end.
Full write-up (architecture, design decisions, endpoints, limitations) is added in slice B7.

## Run locally

Prerequisites: .NET 10 SDK, Docker Desktop.

```powershell
# 1. Database
Copy-Item .env.example .env          # then change POSTGRES_PASSWORD
docker compose up -d                 # PostgreSQL on localhost:5433

# 2. API connection string (user-secrets, so the password never lands in appsettings.json)
dotnet user-secrets set "Database:ConnectionString" `
  "Host=localhost;Port=5433;Database=fashion_catalog;Username=fashion;Password=<your password>" `
  --project src/FashionCatalog.Api

# 3. API (in Development it applies EF migrations and seeds demo data on startup)
dotnet run --project src/FashionCatalog.Api
```

To manage migrations by hand (requires `dotnet tool install --global dotnet-ef`):

```powershell
dotnet ef database update --project src/FashionCatalog.Infrastructure --startup-project src/FashionCatalog.Api
dotnet ef migrations add <Name> --project src/FashionCatalog.Infrastructure `
  --startup-project src/FashionCatalog.Api --output-dir Persistence/Migrations
```

- API docs (Swagger UI): http://localhost:5080/swagger
- OpenAPI document: http://localhost:5080/openapi/v1.json
- Health check: http://localhost:5080/health (503 if the database is unreachable)

## Run the tests

```powershell
dotnet test   # Docker Desktop must be running
```

Integration tests start a throwaway PostgreSQL 17 container (Testcontainers) and call the real API in memory
(`WebApplicationFactory`); your local database is not touched. Unit tests cover the request validator,
domain rules and slug generation.

## Environment variables

| Variable | Used by | Default | Notes |
| --- | --- | --- | --- |
| `POSTGRES_USER` | docker compose | `fashion` | required |
| `POSTGRES_PASSWORD` | docker compose | none | required |
| `POSTGRES_PORT` | docker compose | `5433` | host port (5433 avoids a local PostgreSQL on 5432) |
| `Database__ConnectionString` | API | none | required; or user-secret `Database:ConnectionString`. The API refuses to start without it. |
| `Cors__AllowedOrigins__0` | API | `http://localhost:5173` | origins allowed to call the API (array) |
