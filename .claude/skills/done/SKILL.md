---
name: done
description: Finish the current task on the baggage project. Verifies the build and every acceptance criterion, updates the progress file and session log (with defense notes), updates docs if contracts or decisions changed, and commits on the task branch. Use when a task's implementation is complete.
argument-hint: "[task-id, defaults to the task marked in progress]"
---

# /done: close out a task (Definition of Done)

## 1. Identify the task
Use `$ARGUMENTS`, or else the `[~]` task in this developer's progress file (see `CLAUDE.local.md`), or else the current branch name.

## 2. Verify (no shortcuts)
1. `dotnet build BaggageRecovery.sln`. It must succeed with no new warnings. Fix anything it reports.
2. If entities changed: make sure a migration exists and applies (`dotnet ef database update` or app startup).
3. Check **each acceptance criterion** for real: run the app (infra via `docker compose up -d sqlserver rabbitmq`),
   use the UI (the browser pane works for localhost), check `/Diagnostics` and the RabbitMQ UI for message flows.
   For consumers whose producer isn't built yet, publish a test message from the RabbitMQ UI.
4. Make a list: criterion → how it was verified → result. If a criterion can't be verified (e.g. needs the other app),
   it goes in the notes as "not verified: …". Don't claim it.

If any criterion fails, fix it before continuing, or stop and run `/handoff` instead.

## 3. Update docs
- New or changed messages → `docs/message-catalogue.md` (only on `SH` tasks; otherwise stop and create an SH task).
- A design choice someone could ask "why?" about → add a `D-0xx` entry to `docs/DECISIONS.md`
  (on an app task, add it to the log entry instead and mention it for the next SH PR).
- New work discovered → add new `[ ]` tasks (next free id) to the right progress file, in the right milestone.

## 4. Update progress
- Mark the task `[x]` and fill in `Notes:` with one line (what was built + anything not verified).
- If this completes a milestone, update the "Current milestone" line at the top of the file.
- Check whether an `IC-x` checkpoint in `SHARED.md` just became runnable and mention it to the user.

## 5. Log entry
Prepend (newest first) to the app's log file, in this format:

```markdown
## YYYY-MM-DD · <ID> <title> · done
- **Changed:** main files/areas
- **How to test:** concrete steps
- **Defense notes:** 2–4 bullets the developer must be able to explain (the pattern used, why, trade-offs)
- **Next / open issues:** anything the next session should know
```

## 6. Commit
- `git add` only the files that belong to this task (never `.env`, `logs/`, `bin/`, `obj/`).
- `git commit -m "<ID>: <summary>"`, ending with the attribution trailer required by the session.
- Ask the user whether to push the branch and open a PR to `main` (needed for `SH` tasks; recommended for app tasks).
- Finish with a short summary: what was built, verification table, defense notes, and the next suggested task.
