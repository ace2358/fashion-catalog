# web/: React admin front-end (Q5)

Read the root `CLAUDE.md` first for the API contract. This file covers the front-end only.

## Stack (fixed versions, state them in the README)

- Node 22 LTS, Vite, React 19, TypeScript (strict)
- React Router (data router, lazy routes)
- TanStack Query v5 for server state; URL search params for list filters; Zustand only if truly needed
- Axios: one instance in `src/lib/apiClient.ts` (base URL from `VITE_API_BASE_URL`, ProblemDetails parsing)
- Types generated from the API's OpenAPI doc with `openapi-typescript` into `src/types/api.d.ts`
- React Hook Form + Zod (`@hookform/resolvers/zod`)
- Tailwind CSS + shadcn/ui
- react-dropzone for image upload, Sonner for toasts
- Vitest + React Testing Library + MSW (a few tests only)

## Structure (feature-based)

```
src/
  app/           providers.tsx (QueryClient, Router, Toaster), routes.tsx, RootErrorBoundary.tsx
  features/products/
    api/         productsApi.ts, queryKeys.ts, hooks.ts (useProducts, useProduct, useCreateProduct, ...)
    components/  ProductTable, ProductFilters, ProductForm, VariantFields, StockDialog, ImageUploader
    pages/       ProductListPage, ProductEditPage (create + edit)
    schemas/     product.schema.ts (Zod, mirrors backend rules)
  components/ui/ shadcn components
  lib/           apiClient.ts, problemDetails.ts, format.ts (VND via Intl.NumberFormat('vi-VN'))
  types/         api.d.ts (generated)
```

Pages load data; components get props. Components never call Axios directly, only hooks.

## Behaviour that must work

- List: filters + sort + page in the URL; debounced search (300 ms); skeleton while loading;
  keep previous page while fetching; empty state; error state with retry.
- Form: create and edit; variants as a field array; Zod validation before submit;
  server 400 `errors` mapped onto fields with `setError`; 409 duplicate SKU shown on the SKU field;
  Save disabled while pending; confirm before leaving with unsaved changes.
- Edit sends `If-Match` with the ETag from GET. On 412 show a dialog: "Someone else changed this
  product. Reload latest?"
- Stock dialog: delta + reason; 422 shows the message inline.
- Image upload: drag-and-drop, type/size checked before upload (jpg/png/webp, 5 MB), progress, per-file error.
- Route-level code splitting with `React.lazy`; error boundary per route; retry only on network/5xx.

## Rules

Same working rules as the root file: one slice at a time, update `PROGRESS.md`, stop for review, never commit.
