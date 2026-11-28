# Progress

Updated by Claude Code after every slice. Used to keep the docs honest:
"Implemented" items are in the code; "Designed only" items are in the docs as future work.

## Implemented

- (nothing yet)

## Simplified on purpose (v1)

- Stock stored on `product_variants` (no separate inventory table or stock ledger)
- HybridCache in-memory only (Redis is the scale-out step)
- Images saved to `wwwroot/uploads` (Azure Blob + CDN is the production step)
- Offset paging capped at 100 (keyset/cursor paging is the improvement)
- Single API project with folders (separate projects when the codebase grows)

## Designed only (not built)

- Authentication / roles (JWT bearer, Admin role)
- Idempotency-Key on POST
- `attribute_definitions` table and dynamic attribute fields
- Redis, rate limiting, outbox events, audit history

## Slice log

| Slice | Status | Notes |
| --- | --- | --- |
