# Progress tracking

This folder is the **shared memory** between all Claude Code windows on both laptops.

| File | Who edits it | Content |
|---|---|---|
| `SHARED.md` | both, via `SH` tasks / PR | Contracts, messaging lib, infra, docs, integration checkpoints |
| `SKYBOOK.md` | SkyBook sessions only | SkyBook backlog (`SB-xx`) |
| `BAGTRACE.md` | BagTrace sessions only | BagTrace backlog (`BT-xx`) |
| `log/skybook.md` | SkyBook sessions only | Session log, newest entry first |
| `log/bagtrace.md` | BagTrace sessions only | Session log, newest entry first |
| `log/shared.md` | `SH` task sessions | Session log for shared work |

There is one file per owner, so the two developers never edit the same file and don't get merge conflicts.

## Task format

```markdown
- [ ] **SB-07** Short title · deps: SB-06
  - Accept: what must be true to call it done (checked by /done)
  - Notes: filled in while working / at completion
```

Markers: `[ ]` todo · `[~] (2026-11-22)` in progress · `[x]` done · `[!]` blocked · `[-]` dropped

## Log entry format (newest at the top of the log file)

```markdown
## 2026-11-22 · SB-07 Bag check-in · done | handoff
- **Changed:** files/areas touched
- **How to test:** steps to see it working
- **Defense notes:** 2–4 bullets the developer must be able to explain
- **Next / open issues:** what the next session should know
```

## Integration checkpoints
When both sides of a flow are `[x]`, run the matching `IC-x` checkpoint in `SHARED.md` together
(full Docker stack, real UI on both apps) before moving on to the next milestone.
