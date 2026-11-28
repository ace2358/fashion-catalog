---
name: finish-slice
description: Use at the end of every slice from docs/plan.md, before handing back for review. Builds, tests, self-reviews, updates PROGRESS.md and proposes a commit message.
---

# Finish a slice

1. Build
   - Backend: `dotnet build` from the repo root. Zero errors, no new warnings.
   - Front-end: `npm run build` and `npm run lint` in `web/`.
2. Test
   - Backend: `dotnet test` (Docker Desktop must be running for Testcontainers).
   - Front-end: `npm test -- --run` in `web/`.
   - All tests pass. If a test is flaky, say so; do not skip or delete it.
3. Self-review: run the `review-diff` skill on the changes of this slice and fix what it finds.
4. Check the slice against `CLAUDE.md` (architecture, API conventions, consistency rules).
   List any deviation and the reason.
5. Update `PROGRESS.md`
   - "Implemented": concrete items (endpoints, rules, tests), not vague phrases.
   - "Simplified on purpose": any new shortcut taken.
   - Slice log: one row with status and short notes (decisions, pinned versions, open issues).
6. If config or env vars changed, update `README.md` and `.env.example`.
7. Reply with
   - what changed, grouped by project, 5–10 lines
   - how to verify manually: URLs, `.http` requests, expected status codes
   - non-obvious parts explained in 2–3 lines each
   - a Conventional Commit message (`feat:`, `fix:`, `test:`, `docs:`, `chore:`, `refactor:`)
     with a short bullet body
8. Stop. Do not commit, push or start the next slice.
