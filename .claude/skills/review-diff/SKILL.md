---
name: review-diff
description: Use before handing work back or when asked to review changes. Self-review of the current diff against CLAUDE.md and common .NET / React mistakes; fixes issues before reporting.
---

# Review the diff

Look at `git diff` (and new untracked files). For each finding: file, line, problem, fix. Fix them unless the
fix is a design change; for those, ask.

## Backend
- [ ] Layering: Domain has no package references; Application uses only interfaces; no EF or Npgsql in controllers.
- [ ] N+1 queries, lazy loading inside `Select`, or `Include` where a projection fits.
- [ ] Tracked queries used for reads (missing `AsNoTracking()`).
- [ ] `.Result`, `.Wait()`, `async void`, or async methods missing a `CancellationToken`.
- [ ] `DateTime.Now`/`UtcNow` instead of `TimeProvider`.
- [ ] SQL built with string concatenation or interpolation outside `FormattableString`/parameters.
- [ ] `catch (Exception)` that swallows errors; exceptions that leak database messages.
- [ ] Inline error-code strings instead of constants in `Application/Common/Errors/`.
- [ ] EF entities returned from controllers; business logic in controllers or validators.
- [ ] Missing `[ProducesResponseType]`, wrong status codes, missing `If-Match` handling on updates.
- [ ] Cache not invalidated after a write, or invalidated before the save succeeded.
- [ ] Logging with string interpolation, or logging secrets/personal data.

## Front-end
- [ ] Components calling Axios directly instead of hooks.
- [ ] Hand-written types that exist in `src/types/api.d.ts`.
- [ ] Missing loading / empty / error states.
- [ ] Mutations not invalidating the right query keys; `queryClient.clear()` used.
- [ ] Retrying 4xx errors; swallowing errors without user feedback.
- [ ] `useEffect` used for data fetching or for deriving state that could be computed.
- [ ] Inputs without labels; colour as the only signal.

## General
- [ ] Unused code, files, packages or "just in case" abstractions.
- [ ] New compiler / TypeScript / ESLint warnings.
- [ ] Names that do not say what the thing does; methods longer than ~40 lines.
- [ ] Anything I (the developer) might not be able to explain in an interview: flag it and simplify.
