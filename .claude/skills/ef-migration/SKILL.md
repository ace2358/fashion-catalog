---
name: ef-migration
description: Use whenever the EF Core model changes (entities, configurations, indexes, constraints, seed). Creates, reviews and applies a migration safely.
---

# EF Core migration

Paths (PowerShell, from the repo root):
`--project src/FashionCatalog.Infrastructure --startup-project src/FashionCatalog.Api`

1. Change the entity in `FashionCatalog.Domain` and its `IEntityTypeConfiguration` in
   `FashionCatalog.Infrastructure/Persistence/Configurations`. Never edit a migration that has been applied.
2. Add the migration with a descriptive PascalCase name (e.g. `AddProductImages`):
   `dotnet ef migrations add <Name> --project src/FashionCatalog.Infrastructure --startup-project src/FashionCatalog.Api`
3. Review the SQL before applying:
   `dotnet ef migrations script <Previous> <Name> --project src/FashionCatalog.Infrastructure --startup-project src/FashionCatalog.Api`
   Check that:
   - table and column names are snake_case
   - CHECK constraints, unique and partial unique indexes, GIN (attributes) and trigram (name) indexes exist
   - `xmin` is NOT created as a real column (it is a PostgreSQL system column)
   - no column or table is dropped by accident
4. Apply: `dotnet ef database update --project src/FashionCatalog.Infrastructure --startup-project src/FashionCatalog.Api`
5. Run the API once: the Development seed must still run and stay idempotent (running twice adds nothing).
6. In the reply, show the key SQL (tables, constraints, indexes) in a `sql` block.
