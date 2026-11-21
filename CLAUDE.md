# Airport Lost Baggage & Recovery: Claude Code guide

Two ASP.NET Core MVC apps (.NET 10) that talk **only through RabbitMQ**:
**SkyBook** (passenger app, the first app, owner: **Adham Kiwan**) and **BagTrace** (airport staff app, the second app,
owner: **Hassan Kleit**).
University course project ("Advanced Programming"). Students must **explain every design choice orally**,
so clear, explainable code beats clever code.

- Plan and locked decisions: `docs/PROJECT_PLAN.md` (read it once per session if you haven't)
- Message contract: `docs/message-catalogue.md`
- Progress (the source of truth for what's done / next): `docs/progress/`
- Decisions log: `docs/DECISIONS.md`

## Session workflow (MANDATORY for every Claude Code window)

Several Claude Code windows on two laptops work on this repo. They share state **only through the
files in `docs/progress/` and git**, so follow this loop:

1. **Start:** run `/next` (or `/next SB-07` for a specific task). This means:
   - Read `CLAUDE.local.md` to know who the developer is and which app they own.
   - `git pull` (if a remote exists) and read `docs/progress/<APP>.md`, `docs/progress/SHARED.md`, and the
     top entries of `docs/progress/log/<app>.md`.
   - Pick the first `[ ]` task in the current milestone whose dependencies are `[x]`.
   - Mark it `[~]` with today's date, then create the branch `feature/<app>-<task-id>-<slug>`.
2. **Work:** stay inside the task's scope and the app's folder (see "Ownership" below). If you discover
   new work, add it as a new task in the progress file instead of silently doing it.
3. **Finish:** run `/done`. This means: build passes → check the acceptance criteria → mark `[x]` → write a log entry
   (what changed, how to test, defense notes) → commit.
4. **Stopping mid-task:** run `/handoff`. It writes a log entry saying exactly where you stopped, and leaves the task `[~]`.
5. **Overview:** `/status` summarizes all progress files.

Never mark a task `[x]` unless the solution builds and its acceptance criteria were actually checked.
If something couldn't be checked (e.g. needs the other app), say so in the log and in the task notes.

### Status markers (used in `docs/progress/*.md`)
`[ ]` todo · `[~]` in progress (add date) · `[x]` done · `[!]` blocked (say why) · `[-]` dropped (say why)

## Team & ownership (prevents the two developers from colliding)

| Developer | App | Task prefix | Branches |
|---|---|---|---|
| **Adham Kiwan** | SkyBook (first app) only | `SB-xx` | `feature/skybook-*` |
| **Hassan Kleit** | BagTrace (second app) only | `BT-xx` | `feature/bagtrace-*` |

**Hard rule for every session:** first identify the developer from `CLAUDE.local.md`. If it's missing, ask
"Are you Adham (SkyBook) or Hassan (BagTrace)?" and create it from `CLAUDE.local.md.example` before doing anything else.
Then **only edit the owned app's files**. If asked to change the other developer's app, don't do it. Instead, explain
that the app belongs to Adham or Hassan, and offer to write the request as a new task in their backlog file through a
`shared/*` PR, or as a note for them. Reading the other app's code to understand it is fine.

| Path | Owner | Rule |
|---|---|---|
| `src/SkyBook/**`, `docs/progress/SKYBOOK.md`, `docs/progress/log/skybook.md` | Adham Kiwan | Only Adham's sessions edit these. |
| `src/BagTrace/**`, `docs/progress/BAGTRACE.md`, `docs/progress/log/bagtrace.md` | Hassan Kleit | Only Hassan's sessions edit these. |
| `src/Shared/**`, `docker-compose.yml`, `docs/message-catalogue.md`, `docs/progress/SHARED.md`, `docs/DECISIONS.md`, this file | Both | Only via an `SH-xx` task on a `shared/*` branch, merged by PR reviewed by the other person. |

**Contract change protocol:** adding or changing a message means an `SH` task that updates
`Contracts` + `Topology.Bindings` (if new routing key) + `docs/message-catalogue.md` + a `DECISIONS.md` entry.
Prefer **adding** optional properties over renaming or removing them, so the other app keeps working.

## Architecture rules (non-negotiable; these are graded)

- The apps **never** call each other over HTTP and **never** share a database. Everything goes through RabbitMQ.
- **Publishing:** inject `IOutbox`, call `outbox.Add(new SomeEvent { ... })`, then `SaveChangesAsync()` in the
  same unit of work as the business change. Never publish to RabbitMQ directly from app code.
- **Consuming:** one `IMessageHandler<T>` per message in `Messaging/Handlers/`, registered in `Program.cs` with
  `.AddHandler<T, THandler>()`. Handlers **don't** call `SaveChanges` (the library commits the transaction).
  Throw to trigger a retry. Handlers must be safe to run on any order of arrival (check for missing entities).
- **Layers:** Controller → Service (business rules, publishes events) → Repository (EF queries) → DbContext.
  Controllers stay thin and never touch `DbContext` directly (the Diagnostics page is the only exception).
  Every service and repository has an interface and is registered as scoped.
- **Views** use dedicated ViewModels (`Models/ViewModels/`) with DataAnnotations; entities live in `Models/Entities/`.
  Always use `[ValidateAntiForgeryToken]` on POST, plus client validation via `_ValidationScriptsPartial`.
- **Authorization:** use `[Authorize(Roles = "...")]` on controllers/actions. SkyBook roles: Admin, Passenger.
  BagTrace roles: Admin, Manager, Staff.
- **Config/secrets:** come from `appsettings*.json` / env vars / `.env` only. Never hard-code or commit keys.
- **Schema changes:** `dotnet ef migrations add <Name> -p src/<App>/<App>.Web -o Data/Migrations`.
  Never edit a migration that is already on `main`.
- Async all the way, nullable enabled, no warnings introduced. Use `ILogger<T>` with structured logging.
- UI: Bootstrap 5, responsive. SkyBook uses the blue brand (`#0b3d91`) and BagTrace the dark ops theme (`#1f2933`).

## Commands

```bash
docker compose up -d sqlserver rabbitmq          # infrastructure only
dotnet build BaggageRecovery.sln                 # must pass before /done
dotnet run --project src/SkyBook/SkyBook.Web     # http://localhost:5001
dotnet run --project src/BagTrace/BagTrace.Web   # http://localhost:5002
docker compose up --build -d                     # full stack in containers
dotnet tool restore                              # restores the local dotnet-ef tool
```

- RabbitMQ UI: http://localhost:15672 (`baggage` / `baggage_dev_pw`)
- Seeded admins: `admin@skybook.local`, `admin@bagtrace.local`, password `Admin#2026` (local test values)
- Each app has an admin-only `/Diagnostics` page (message log) and a `/health` endpoint.
- To test a consumer without the other app, publish a message by hand from the RabbitMQ UI (Exchanges → `skybook.events` or
  `bagtrace.events` → Publish message). Set the `type` property to the class name and `message_id` to a GUID.

## Definition of Done (checked by /done)

1. `dotnet build BaggageRecovery.sln` succeeds with no new warnings.
2. Every acceptance criterion of the task was verified (run the app, use the UI, check Diagnostics/RabbitMQ).
3. New messages are documented in `docs/message-catalogue.md`, and new decisions in `docs/DECISIONS.md`.
4. The task is marked `[x]` with a one-line note, and a log entry was added with **defense notes**
   (2–4 bullets the developer should be able to explain in the oral exam).
5. Changes are committed on the task branch with message `<TASK-ID>: <summary>`.
