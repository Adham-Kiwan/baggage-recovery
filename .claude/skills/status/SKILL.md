---
name: status
description: Show the overall progress of the baggage project, including per-milestone completion for SkyBook, BagTrace and shared work, tasks in progress, blocked tasks, runnable integration checkpoints, and the suggested next task. Read-only. Use when asked about progress, status, or what's left.
---

# /status: project overview (read-only, changes nothing)

1. If a remote exists, `git fetch` and mention whether `main` has commits this checkout doesn't have yet
   (the other developer's progress lives there). Don't merge or switch branches.
2. Read `docs/progress/SHARED.md`, `SKYBOOK.md` and `BAGTRACE.md`. If `main` is ahead, read them from `origin/main`
   with `git show origin/main:docs/progress/<file>` so the picture includes Hassan's or Adham's latest work.
3. Report:
   - A table: milestone × (SkyBook, BagTrace, Shared) → done/total.
   - Tasks `[~]` (with dates; flag any older than 3 days as possibly stale) and `[!]` blocked (with reasons).
   - `IC-x` checkpoints whose dependencies are now all `[x]`.
   - The top "Next / open issues" from the latest entry of each log.
   - The next suggested task for the developer named in `CLAUDE.local.md`.
4. Keep it short: tables and bullets, no file dumps.
