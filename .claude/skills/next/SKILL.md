---
name: next
description: Start a work session on the baggage project. Figures out who the developer is, syncs with git, reads the progress files, picks the next unblocked task (or the one given as argument), marks it in progress, creates the task branch, and plans the work. Use at the start of every session or when asked "what's next".
argument-hint: "[task-id, e.g. SB-04]"
---

# /next: pick up the next task

Follow these steps in order. Don't write feature code until step 6.

## 1. Who am I working for?
Read `CLAUDE.local.md` at the repo root. It says the developer's name and which app they own
(`SkyBook` → prefix `SB`, progress `docs/progress/SKYBOOK.md`, log `docs/progress/log/skybook.md`;
`BagTrace` → prefix `BT`, `docs/progress/BAGTRACE.md`, `docs/progress/log/bagtrace.md`).
If it's missing, ask the user which app they own and create it from `CLAUDE.local.md.example`.

## 2. Sync
- `git status`. If there are uncommitted changes from another task, stop and tell the user (suggest `/done` or `/handoff` first).
- If a remote exists: `git switch main && git pull --ff-only`.
- If the previous session's branch is still open for an `[~]` task, offer to continue it instead of starting a new task.

## 3. Read the state
- The app's progress file, `docs/progress/SHARED.md`, and the **top 3 entries** of the app's log (look for "Next / open issues").
- Skim the root `CLAUDE.md` rules if this window hasn't seen them yet.

## 4. Choose the task
- If `$ARGUMENTS` names a task, use it (warn if its deps aren't `[x]`).
- Otherwise pick the **first `[ ]` task in the current milestone whose deps are all `[x]`**.
  `SH-xx` deps live in `SHARED.md`. If a dep belongs to the other app, it counts as satisfied when the
  contract exists (you can test with hand-published messages from the RabbitMQ UI).
- If an `[~]` task already exists for this app, ask whether to resume it first.
- If nothing is unblocked, report what's blocking and suggest the best option (e.g. an SH task or the other app's dependency).
- `SH-xx` tasks: allowed only if the user agrees. They go on a `shared/<id>-<slug>` branch and need the other developer's PR review.

## 5. Claim it
- In the progress file, change `[ ]` to `[~] (YYYY-MM-DD)` for that task.
- `git switch -c feature/<app>-<id-lowercase>-<short-slug>` (or `shared/...`), based on up-to-date `main`.
  If there are no commits yet, commit the current state on `main` first (ask the user).

## 6. Plan
- Read the relevant existing code before designing (entities, services, handlers already present).
- Present a short plan to the user: files to add/change, entities/migrations, messages published/consumed,
  and **how each acceptance criterion will be verified**. Then implement it, following the architecture rules in `CLAUDE.md`.
- When the work is complete, run `/done`. If the session must stop early, run `/handoff`.
