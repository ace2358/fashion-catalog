---
name: add-endpoint
description: Use whenever adding or changing a backend API endpoint. Checklist that keeps every endpoint consistent with CLAUDE.md (layers, validation, status codes, ETags, cache, tests).
---

# Add or change an endpoint

Go through every item. In the final reply, say which items did not apply and why.

## Application layer
- [ ] Request/response DTOs are `record`s in `Application/Features/<Feature>/`; mapping via static `ToDto()`.
- [ ] A FluentValidation validator for every request and query object. Max lengths match the EF configuration.
- [ ] Business rules live in entity methods (`Activate()`, `AddVariant()`...), not in the service or validator.
- [ ] Service method is `async`, ends in `Async`, takes a `CancellationToken`, uses only `IAppDbContext`
      and other Application interfaces.
- [ ] Reads: `AsNoTracking()` + `Select` projection straight into the DTO. No `Include` just to map.
- [ ] Writes: one `SaveChangesAsync` per use case (one transaction).
- [ ] Errors are typed exceptions with a code constant from `Application/Common/Errors/`. No inline code strings.
- [ ] Any write to a product, its variants, stock or images removes the HybridCache tag `product:{id}`
      AFTER the save succeeds.

## Api layer
- [ ] Thin controller action: bind, call service, return. No business `if`s, no EF.
- [ ] Route under `api/v1`, lowercase plural nouns, `{id:guid}` constraints.
- [ ] Return type `ActionResult<T>`; `[ProducesResponseType]` for every status, including
      `ProblemDetails`/`ValidationProblemDetails` responses.
- [ ] Status codes: GET 200, POST 201 + `CreatedAtAction` (Location), PUT 200 + new `ETag`, DELETE 204.
- [ ] Updates: `If-Match` required (428 if missing, 412 if stale). Product version in the `ETag` header;
      variant version in `VariantDto.version`. Use `ETagHelper` for parsing and formatting.

## Proof
- [ ] Integration tests via the `integration-test` skill: happy path + each error status, asserting the
      ProblemDetails `code` (and `errors` for 400).
- [ ] Requests added to `src/FashionCatalog.Api/FashionCatalog.Api.http` (and to the Postman collection once it exists).
- [ ] The endpoint and its response types look right in `/openapi/v1.json` (the front-end generates types from it).
