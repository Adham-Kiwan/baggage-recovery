# Shared session log (newest first)

## 2026-12-04 · SH-13 Architecture diagram + SH-14 Final documentation · done
- **Branch:** `shared/sh-13-14-public-readme` (by Adham, needs Hassan's review). Includes SB-22.
- **Changed:** `README.md` rewritten for public visitors; new `docs/images/` (6 screenshots); progress files.
  The team workflow section was removed from the README; it is still in `CLAUDE.md` and `docs/progress/README.md`.
- **How to test:** follow "Run it locally" and "Try it" in the README.
- **Verified 2026-12-04** on a throwaway Docker stack: both apps healthy, demo logins work, `FB-001` is the top match (100/100), the ownership
  question appears without a refresh. With BagTrace stopped, the answer waited in `bagtrace.inbox` and arrived after the restart.
  The full flow (report → verify → pay → deliver → closed) was run with `dotnet run`, not in Docker.
- **Defense notes:**
  - The apps share only messages. If BagTrace is down, SkyBook keeps working because the durable queue holds its messages.
  - The outbox saves the message in the same transaction as the data, so a crash between saving and publishing loses nothing.
  - Delivery is at least once, so a message can arrive twice. The stored `MessageId` makes the second one harmless.
  - Failed messages retry 3 times, 10 s apart, then go to the dead-letter queue so they don't block the others.
- **Next / open issues:** SH-21 (BagTrace SQL password, Hassan); choose a license together; IC-1 to IC-4 and SH-15 are still open.

## 2026-11-22 · SH-19 SkyBook hand-over guide + RabbitMQ test scripts · done
- **Branch:** `shared/sh-19-skybook-handover-guide` (by Adham, needs Hassan's review).
- **Changed:** new `docs/skybook-integration-guide.md`; new `tools/rabbit/{_api,publish,peek,move_dlq}.py`; `README.md` (link); `SHARED.md` (SH-19).
- **How to test:** `python3 tools/rabbit/peek.py bagtrace.inbox.dlq 5` lists waiting messages without removing them;
  `python3 tools/rabbit/publish.py bagtrace.events LostReportStatusChanged lostreport.status.changed '{"reportId":"<id>","newStatus":"Received"}'`
  with SkyBook running → the report updates live; `move_dlq.py … --dry-run` lists what a replay would move.
- **Verified 2026-11-22:** publish → consumed by SkyBook; same `--message-id` twice → `Ignored duplicate`; wrong routing key → "NOT ROUTED";
  `move_dlq.py skybook.inbox.dlq skybook.inbox` moved SkyBook's 2 poison messages, which were dead-lettered again with the same message ids
  (so type + message_id are kept). Guide facts checked against the code (colours, ignore rules, limits, seed accounts).
- **Correction:** earlier SkyBook logs said to use the RabbitMQ UI's "Move messages" button; it needs the shovel plugin, which isn't enabled.
  Use `tools/rabbit/move_dlq.py` (or enable `rabbitmq_shovel` + `rabbitmq_shovel_management`).
- **Defense notes:**
  - The consumer's duplicate check uses the `messageId` inside the JSON body; hand-published messages must include it (the script does).
  - Replaying the DLQ is safe because the inbox ignores messages it already processed (same messageId).
  - The scripts use the RabbitMQ management HTTP API, the same thing the web UI uses; they're dev tools, not part of either app.
- **Next / open issues:** Hassan: review; use section 6 of the guide for BT-11…BT-14 and the IC runs; decide replay vs `docker compose down -v` for the DLQ.

## 2026-11-22 · SH-18 MARS off for skybook + SH-12 SkyBook data-protection keys · SH-18 done, SH-12 SkyBook part done
- **Branch:** `shared/sh-12-sh-18-compose-keys` (by Adham, needs Hassan's review).
- **Changed:** `docker-compose.yml` (skybook: no `MultipleActiveResultSets`, `DataProtection__KeysPath: /keys`, volume `skybook-keys`),
  `src/SkyBook/SkyBook.Web/Program.cs` (`AddDataProtection().SetApplicationName("SkyBook")` + `PersistKeysToFileSystem` when the path is set),
  `src/SkyBook/SkyBook.Web/Dockerfile` (`/keys` mount point), `SHARED.md` (SH-18 `[x]`, SH-12 `[~]`), `DECISIONS.md` (D-013).
  Nothing in BagTrace or the bagtrace compose service changed.
- **How to test:** `docker compose up --build -d skybook sqlserver rabbitmq` → log in at http://localhost:5001 → `docker compose up --build --force-recreate -d skybook`
  → refresh: still logged in. `docker exec baggage-recovery-skybook-1 ls /keys` shows `key-….xml`. Consume any message (or book a flight) → no
  "Savepoints are disabled because MARS is enabled" in `docker logs baggage-recovery-skybook-1`.
- **Verified 2026-11-22:** scripted login → recreate → same cookie still opens `/LostBags` as the demo passenger; key file present; a consumed
  `LostReportStatusChanged` logged no savepoint warning.
- **Defense notes:**
  - Data protection = the keys ASP.NET Core uses to encrypt/sign the auth cookie and antiforgery tokens; new keys make every existing cookie unreadable.
  - Containers are disposable: anything that must outlive a rebuild goes in a volume (same reason as `sqldata` and `rabbitdata`).
  - One key ring and application name per app: SkyBook and BagTrace must not be able to decrypt each other's cookies.
  - MARS lets one connection read several result sets at once; SkyBook never does, and with MARS on, EF can't use savepoints in explicit transactions.
- **Next / open issues:** Hassan: review this PR, then add the BagTrace part of SH-12 (snippet in SHARED.md) and decide on MARS for the bagtrace line.

## 2026-11-21 · SH-10 `LostBagReportCancelled` contract · done
- **Changed:** `Contracts/Events/FromSkyBook/SkyBookEvents.cs` (new record), `docs/message-catalogue.md` (row 11),
  `docs/DECISIONS.md` (D-012), `SHARED.md` (SH-10 `[x]`).
- **How to test:** `dotnet build BaggageRecovery.sln`. Once SB-10 is in, cancel a report in SkyBook (BagTrace stopped) →
  RabbitMQ UI → `bagtrace.inbox` → Get messages shows `type = LostBagReportCancelled`, routing key `lostreport.cancelled`.
- **Defense notes:**
  - Adding a message is additive: a new record + routing key. `Topology.Bindings` already binds `lostreport.#` to
    `bagtrace.inbox`, so no topology change is needed and nothing existing breaks.
  - Until BagTrace registers a handler (BT-07), its consumer treats the type as unknown and dead-letters it (poison rule),
    so BT-07 should be done before IC-1.
  - `Reason` is optional so SkyBook can send it without forcing the passenger to type one.
- **Next / open issues:** Hassan to review the PR and implement the BT-07 handler (mark the LostCase `Cancelled`).

## 2026-11-21 · SH-17 Un-ignore the session logs · done
- **Changed:** `.gitignore` (negation `!docs/progress/log/`), `SHARED.md`; this file is now tracked.
- **How to test:** `git check-ignore -v docs/progress/log/shared.md` prints nothing; `git ls-files docs/progress/log` lists the logs.
- **Defense notes:**
  - Git ignore rules are read in order; a later `!pattern` re-includes paths an earlier rule excluded.
  - The logs are the hand-over memory between sessions and laptops, so they must be versioned like the progress files.
- **Next / open issues:** each owner commits their own log (`skybook.md` on the SkyBook M2 branch; `bagtrace.md` is Hassan's).

## 2026-11-21 · SH-11 Shared demo seed conventions · done
- **Changed:** new `docs/demo-data.md`; `SHARED.md` (SH-11 `[x]`); `DECISIONS.md` (D-011).
- **How to test:** read `docs/demo-data.md`; SkyBook's SB-07 seeder follows it (flights SB101–SB110, `passenger@skybook.local`,
  tags SB100001/SB100002). BagTrace's BT-05 should seed staff + found bags FB-001..FB-003 only.
- **Defense notes:**
  - "Same demo data" means same business keys (tag, flight number, email), never a shared database.
  - SkyBook's seeded bags go through the outbox as `BagCheckedIn`, so the seed also exercises the real message flow.
  - Seed tags use a reserved range, so a randomly generated tag can never collide with seed data.
- **Next / open issues:** Hassan to review (PR). BT-05 can start once this is merged.

## 2026-11-21 · SH-08 Claude workflow · done
- **Changed:** root `CLAUDE.md`, `src/SkyBook/CLAUDE.md`, `src/BagTrace/CLAUDE.md`, `docs/progress/*`, `docs/DECISIONS.md`,
  `.claude/skills/{next,done,handoff,status}`.
- **How to test:** open a new Claude Code window in the repo and run `/status`, then `/next`.
- **Defense notes:**
  - Progress is split per owner so the two developers never edit the same file.
  - The contract (`src/Shared`) only changes via reviewed `SH` tasks, because it's the API between the two apps.
- **Next / open issues:** SH-09 (GitHub repo) must be done by the humans before the teammate can start.

## 2026-11-21 · SH-01 … SH-07 Foundation (Milestone 1) · done
- **Changed:** solution, Contracts, Messaging library, both app skeletons, Docker Compose, docs.
- **How to test:** `docker compose up --build -d`, log in at http://localhost:5001 as `admin@skybook.local`,
  open Diagnostics, click "Send ping to BagTrace", and refresh: `PingRequested` Published + `PongReplied` Consumed.
- **Verified:** round trip (local and in containers), duplicate MessageId ignored, unknown type → `bagtrace.inbox.dlq`,
  BagTrace stopped → message waits in `bagtrace.inbox` → processed on restart.
- **Defense notes:**
  - The outbox row is saved in the same transaction as the business data. A background service publishes it with
    publisher confirms + `mandatory`, so a message is never lost or silently unroutable.
  - Consumers ack manually only after the DB commit. The inbox table makes redelivery harmless.
  - Retry = republish to a TTL queue that dead-letters back into the inbox. After 3 tries, `nack(requeue:false)` → DLQ.
- **Next / open issues:** logins reset when containers are recreated (data-protection keys not persisted → SH-12).
