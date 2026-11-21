---
name: handoff
description: Pause the current baggage-project task mid-way so another Claude Code window can resume it. Records exactly where work stopped in the session log, keeps the task marked in progress, and commits work-in-progress on the task branch. Use when a session must end before the task is done.
argument-hint: "[optional note]"
---

# /handoff: pause a task cleanly

1. Identify the `[~]` task (from `CLAUDE.local.md` → the app's progress file, or the branch name).
2. Run `dotnet build BaggageRecovery.sln` and note whether it builds. Don't hide a broken build.
3. In the progress file, keep the task `[~]` and update its `Notes:` with a one-line status (e.g. "entities + migration done; UI pending").
4. Prepend to the app's log file:

```markdown
## YYYY-MM-DD · <ID> <title> · handoff
- **Done so far:** concrete list
- **Remaining:** ordered checklist of what's left (map it to the acceptance criteria)
- **State:** builds yes/no · migrations added? · anything half-written and where
- **Gotchas:** decisions made, dead ends, things to watch out for
```

5. Commit on the task branch: `git commit -m "<ID>: WIP - <short status>"`, ending with the attribution trailer.
   Only task files (never `.env`, `logs/`, `bin/`, `obj/`). Push only if the user says so.
6. Tell the user the next window should start with `/next <ID>` to resume.
