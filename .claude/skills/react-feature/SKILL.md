---
name: react-feature
description: Use when adding or changing a page, form or API hook in web/. Checklist that keeps the React app consistent with web/CLAUDE.md (structure, data fetching, validation, states, performance).
---

# React feature checklist

## Structure
- [ ] Code lives in `src/features/<feature>/` (`api/`, `components/`, `pages/`, `schemas/`).
- [ ] Shared pieces go to `src/components/common`, `src/lib` or `src/hooks`, only if used by 2+ features.
- [ ] One component per file, PascalCase; named exports, except lazy-loaded pages.

## Data
- [ ] API functions in `api/<feature>Api.ts`, typed with `src/types/api.d.ts` (run `npm run gen:api` after API changes).
- [ ] Query keys from `api/queryKeys.ts`; hooks in `api/hooks.ts`. Components only use hooks.
- [ ] Pass TanStack Query's `signal` to Axios so stale requests are cancelled.
- [ ] Mutations invalidate exactly the affected keys (detail + lists).
- [ ] Updates send `If-Match` (product: ETag from GET; variant: `variant.version`). 412 opens
      `ConcurrencyConflictDialog`; never auto-retry a 412.

## Forms
- [ ] Zod schema in `schemas/`, mirroring backend rules; `zodResolver` with React Hook Form.
- [ ] Server 400 `errors` mapped to fields with `setError` (`variants[1].price` → `variants.1.price`).
- [ ] 409 `sku.duplicate` on the SKU field; other 4xx as a form-level message using `detail`.
- [ ] Submit disabled while pending; success toast; unsaved-changes prompt when dirty.

## UI states
- [ ] Loading skeleton, keep-previous-data while refetching, empty state with an action, error state with retry, 404 page.
- [ ] Every input has a label; status badges have text, not colour alone.

## Performance
- [ ] Page is lazy-loaded with an `errorElement`.
- [ ] Debounce typed filters (300 ms); filters live in URL search params.
- [ ] Images `loading="lazy"` with fixed width/height.
- [ ] No `useMemo`/`useCallback` without a reason.

## Proof
- [ ] At least one Vitest + RTL + MSW test for the main behaviour of the feature.
- [ ] `npm run build`, `npm run lint`, `npm test -- --run` pass.
