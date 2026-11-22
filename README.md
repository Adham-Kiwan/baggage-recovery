# Airport Lost Baggage & Recovery Management System

Two ASP.NET Core MVC apps (.NET 10) that communicate **only through RabbitMQ**:

- **SkyBook** (`src/SkyBook`): flight booking and passenger app. Book flights, check in bags, report lost bags, track recovery, pay for home delivery.
- **BagTrace** (`src/BagTrace`): airport staff app. Register found bags (AI photo analysis), match them to reports, verify ownership, deliver, view reports.

Each app has its own SQL Server database (`SkyBookDb`, `BagTraceDb`). They share only the message contracts.

```
SkyBook.Web ──(outbox)──► [skybook.events] ──► bagtrace.inbox ──► BagTrace.Web
     ▲                                                               │
     └──── skybook.inbox ◄── [bagtrace.events] ◄──(outbox)───────────┘
```

## Solution layout

| Project | Purpose |
|---|---|
| `src/Shared/BaggageRecovery.Contracts` | Message classes, enums, routing keys, RabbitMQ topology constants. **The contract between the apps.** |
| `src/Shared/BaggageRecovery.Messaging` | RabbitMQ connection, topology declaration, outbox publisher, inbox consumer (manual ack, retry, DLQ, idempotency), health check. |
| `src/SkyBook/SkyBook.Web` | Passenger app (MVC + Identity + EF Core). |
| `src/BagTrace/BagTrace.Web` | Staff app (MVC + Identity + EF Core). |

Each web app uses the same folders: `Controllers/`, `Models/`, `Data/` (DbContext, migrations, seed), `Repositories/`, `Services/`, `Messaging/Handlers/`, `Hubs/`, `Views/`.

## Prerequisites

- .NET 10 SDK
- Docker Desktop (on Apple Silicon: Settings → General → enable **"Use Rosetta for x86_64/amd64 emulation"**, which SQL Server needs)
- An IDE: Visual Studio 2022+, Rider, or VS Code with C# Dev Kit

## Run everything in Docker

```bash
cp .env.example .env
docker compose up --build
```

| What | URL |
|---|---|
| SkyBook | http://localhost:5001 |
| BagTrace | http://localhost:5002 |
| RabbitMQ Management | http://localhost:15672 (user/pass from `.env`) |
| Health | http://localhost:5001/health, http://localhost:5002/health |

Seeded admin accounts (from `.env`): `admin@skybook.local` / `admin@bagtrace.local`, password `Admin#2026`.

## Run the apps from your IDE (faster while coding)

```bash
docker compose up -d sqlserver rabbitmq
dotnet run --project src/SkyBook/SkyBook.Web
dotnet run --project src/BagTrace/BagTrace.Web
```

`appsettings.Development.json` already points at `localhost` with the `.env.example` credentials. Databases are created and migrated automatically on startup.

## Smoke test (Milestone 1)

1. Log in to SkyBook as admin → **Diagnostics** → **Send ping to BagTrace**.
2. Refresh after a few seconds. SkyBook shows `PingRequested` *Published* and `PongReplied` *Consumed*. BagTrace's Diagnostics page shows the opposite.
3. Offline test: `docker compose stop bagtrace`, send a ping, and watch it wait in `bagtrace.inbox` in the Management UI. Then `docker compose start bagtrace` and it is processed.

## EF Core migrations

```bash
dotnet tool restore
dotnet ef migrations add <Name> -p src/SkyBook/SkyBook.Web -o Data/Migrations
dotnet ef migrations add <Name> -p src/BagTrace/BagTrace.Web -o Data/Migrations
```

## Adding a new consumed message

1. Add the record to `Contracts/Events/...` with a `[RoutingKey("...")]` (make sure `Topology.Bindings` covers the key).
2. In the consuming app, create `Messaging/Handlers/XxxHandler : IMessageHandler<Xxx>`.
3. Register it in `Program.cs`: `.AddHandler<Xxx, XxxHandler>()`.
4. To publish: inject `IOutbox`, call `outbox.Add(new Xxx { ... })`, then `SaveChangesAsync()`.

## Team workflow

Development is done with Claude Code in many windows on both laptops. Progress is shared through `docs/progress/` and git:

1. One-time setup per laptop: `cp CLAUDE.local.md.example CLAUDE.local.md`, then fill in your name and app (SkyBook or BagTrace).
2. In each new Claude Code window: `/next` picks up the next unblocked task and creates its branch.
3. When the task is complete: `/done` verifies it, updates progress and the log, and commits. Stopping early: `/handoff`.
4. Anytime: `/status` for the overall picture.

Rules for Claude live in [CLAUDE.md](CLAUDE.md). Backlogs: [SkyBook](docs/progress/SKYBOOK.md) · [BagTrace](docs/progress/BAGTRACE.md) · [Shared](docs/progress/SHARED.md). Decisions: [DECISIONS.md](docs/DECISIONS.md).

- `main` is protected. Use `feature/skybook-*`, `feature/bagtrace-*` and `shared/*` branches, merged by PR.
- Anything under `src/Shared/` changes the contract, so it needs the other person's review.
- Never commit `.env` or API keys.

See [docs/PROJECT_PLAN.md](docs/PROJECT_PLAN.md) and [docs/message-catalogue.md](docs/message-catalogue.md).
How SkyBook behaves on each message, the sequences it expects for the integration checkpoints, and test scripts (`tools/rabbit/`):
[docs/skybook-integration-guide.md](docs/skybook-integration-guide.md).
