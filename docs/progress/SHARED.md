# Shared work (`SH`) and integration checkpoints (`IC`)

Edited only through `shared/*` branches merged by PR. See `docs/progress/README.md` for the format.

**Current milestone: M2 (Core CRUD)**

## M1 · Foundation
- [x] **SH-01** Solution, repo layout, .gitignore, local dotnet-ef tool manifest
  - Notes: `BaggageRecovery.sln` (classic .sln format for Visual Studio), .NET 10, packages on 10.0.15.
- [x] **SH-02** Contracts library: `IntegrationEvent`, 10 business messages + ping/pong, enums, `Topology`, `[RoutingKey]`
- [x] **SH-03** Messaging library: connection with retry, topology declaration, outbox publisher (confirms + mandatory),
  inbox consumer (manual ack, retry queue with TTL, DLQ, idempotency), `MessageLogs`, RabbitMQ health check
- [x] **SH-04** Both apps scaffolded: Identity + roles + seeded admin, EF migrations, Serilog, `/health`, `/Diagnostics`
- [x] **SH-05** Docker Compose (sqlserver, rabbitmq, skybook, bagtrace), Dockerfiles, `.env.example`
- [x] **SH-06** Docs: README, PROJECT_PLAN, message catalogue
- [x] **SH-07** Exit test: ping round trip, duplicate ignored, poison → DLQ, offline queueing (all verified 2026-11-21)
- [x] **SH-08** Claude workflow: CLAUDE.md files, progress tracking, `/next` `/done` `/handoff` `/status` skills

## M2 · Core CRUD
- [ ] **SH-09** Create the GitHub repo, push `main`, protect `main` (PR required), add Hassan Kleit as collaborator
  - Accept: both laptops can clone; `docker compose up --build` works on Hassan's machine too.
  - Notes: done by the humans (needs their GitHub accounts).
- [x] **SH-10** Contract addition: `LostBagReportCancelled` (SkyBook → BagTrace, key `lostreport.cancelled`)
  - Accept: record in Contracts, catalogue + DECISIONS updated, both apps build. (Needed by SB-10 / BT-07.)
  - Notes: done 2026-11-21. `LostBagReportCancelled { ReportId, Reason? }` in `FromSkyBook`; no new binding (`lostreport.#` already routes it to `bagtrace.inbox`); D-012.
- [x] **SH-11** Shared demo seed conventions: same demo passenger, flights and bag tags assumed by both apps' seeders
  - Accept: a table in `docs/demo-data.md` that both seeders follow (e.g. tag `SB100001` = demo passenger on SB101).
  - Notes: done 2026-11-21. Each app seeds only its own DB; seeded bags reach BagTrace via `BagCheckedIn` (no ExpectedBag seed in BagTrace). Tags SB100000–SB199999 reserved for seeds.
- [x] **SH-17** Un-ignore `docs/progress/log/` (the `[Ll]og/` rule in `.gitignore` also matched it, so no session log was ever committed)
  - Accept: `git check-ignore docs/progress/log/shared.md` prints nothing; logs are committed and pulled like the progress files.
  - Notes: done 2026-11-21 (found while closing M2). Commits `log/shared.md`; each owner commits their own log file.
    If `git pull` says an untracked `docs/progress/log/*.md` would be overwritten, move your local copy aside, pull, then merge your entries back.

- [x] **SH-18** Drop `MultipleActiveResultSets=true` from the **skybook** service connection string in `docker-compose.yml` (requested by SB-23)
  - Accept: the skybook container starts, `/health` is Healthy, a booking and a consumed message work, and EF no longer logs
    "Savepoints are disabled because Multiple Active Result Sets (MARS) is enabled".
  - Notes: added 2026-11-21 by SB-23. SkyBook never keeps two result sets open on one connection (all queries are buffered,
    no lazy loading), and MARS disables savepoints in explicit transactions. Already removed from SkyBook's
    `appsettings.Development.json` and tested. BagTrace's line is Hassan's call (BagTrace may still need it).
  - Done 2026-11-22 (branch `shared/sh-12-sh-18-compose-keys`): skybook line changed; container consumed a message with no savepoint warning.

- [x] **SH-19** SkyBook hand-over guide for BagTrace + RabbitMQ test scripts
  - Accept: one document that lets Hassan integrate and test BagTrace against SkyBook alone: what SkyBook sends and expects, how it reacts to each
    BagTrace message (ignore rules), the IC-1…IC-4 sequences, and scripts to publish / peek / replay the DLQ.
  - Notes: done 2026-11-22 by Adham. `docs/skybook-integration-guide.md` (linked from the README) + `tools/rabbit/{publish,peek,move_dlq}.py`
    (tested against SkyBook: publish, duplicate, unrouted key, DLQ replay keeps type/message_id). Section 8 explains the 19 messages in `bagtrace.inbox.dlq`.

- [x] **SH-20** Contract addition: passenger collection choice + delivery receipt (from the joint Codex review, 2026-12-02)
  - Accept: `CollectionMethod` enum + `CollectionMethodChosen` / `DeliveryReceiptConfirmed` / `DeliveryProblemReported` in Contracts
    (keys `lostreport.collection.chosen`, `lostreport.delivery.confirmed`, `lostreport.delivery.problem`; no binding change);
    catalogue rows 12–14, D-014…D-017, integration guide updated; both apps build. (Needed by SB-26/27, BT-20/21.)
  - Notes: done 2026-12-02 on `feature/general-project-fix` (with SB-25…27, BT-20/21; D-017). Purely additive; no binding changes.

## M3–M5 · Integration checkpoints (run together, full Docker stack)
- [ ] **IC-1** Lost report flow · deps: SB-06, SB-09, SB-11, SB-12, SB-13, BT-06, BT-07, BT-08, BT-09
  - Accept: a bag checked in on SkyBook appears in the BagTrace manifest; a lost report pops live on the BagTrace dashboard;
    a status change in BagTrace updates the SkyBook timeline live; stopping BagTrace queues the messages and restarting delivers them.
- [ ] **IC-2** Verification flow · deps: SB-14, BT-11, BT-12
  - Accept: staff send a question → the passenger sees it live and answers → staff see the answer and verify.
- [ ] **IC-3** Payment & delivery flow · deps: SB-15, SB-16, SB-17, BT-13, BT-14
  - Accept: quote → FakePay payment → BagTrace delivery → Delivered → Closed, and both UIs end in the same state.
- [ ] **IC-4** Failure demo · deps: IC-3
  - Accept: a poison message lands in the DLQ (visible in the RabbitMQ UI and Diagnostics); a handler failure shows Retried ×3 then DeadLettered.
- [x] **IC-5** Collection choice + receipt flow · deps: SH-20, SB-25, SB-26, SB-27, BT-20, BT-21
  - Accept: (1) pickup: choose pickup → staff mark ready → desk check → both apps Closed(PickedUp); (2) delivery: choose delivery
    with an address → BagTrace shows it next to the quote form → pay → dispatch → deliver → passenger confirms → both apps
    Closed(Delivered); (3) problem: passenger reports a problem → staff re-dispatch → deliver → confirm; (4) only a Manager/Admin
    can close a delivered case without confirmation, with a note; (5) cancel, declined card retry, live timeline and
    notifications still work, DLQs stay empty; (6) the recovered bag shows "View recovery details", no report button.
  - Notes: done 2026-12-02 on a fresh Docker stack (`docker compose -p brtest`, throwaway volumes): scripted HTTP run, 55/55 checks passed
    (all six points), all inboxes/retry/DLQ queues at 0, no app errors. Browser check: address toggle, client validation, live refresh keeps
    the chosen radio + typed address. Both new migrations then applied cleanly to the existing dev databases.

## M6 · Delivery
- [x] **SH-12** Persist data-protection keys in both apps (a shared volume or DB) so logins survive container rebuilds
  - Notes (2026-11-29). SkyBook's login survived a rebuild and recreation on 2026-11-22 using `skybook-keys` (D-013). BagTrace uses its own application name and `bagtrace-keys` volume. On `shared/bagtrace-docker-persistence`, the original Staff cookie opened the saved record after forced BagTrace container recreation, and the key ring hash matched before and after.
- [x] **SH-13** Architecture diagram (`docs/architecture.png` or mermaid in README)
  - Notes: done 2026-12-04. Two mermaid diagrams in `README.md` (architecture and recovery flow), rendered with mermaid 11 to check them.
- [x] **SH-14** Final documentation: features list, screenshots of both apps, setup steps, updated message catalogue
  - Notes: done 2026-12-04. Public README with features, screenshots (`docs/images/`) and setup steps tested on a fresh Docker stack.
    The catalogue's routing keys match the code, so it needed no change. Needs Hassan's review.
- [ ] **SH-15** Demo script (3–5 min) rehearsed: full round trip + offline app + DLQ, and each student can explain both apps
- [ ] **SH-16** (Optional bonus) xUnit tests: matching engine, idempotent consumer, outbox publisher
- [ ] **SH-21** `dotnet run` for BagTrace fails without an override: the SQL password in its `appsettings.Development.json` is empty (Hassan)
  - Accept: BagTrace starts with plain `dotnet run` against the Compose SQL Server, or Hassan confirms the override stays; README matches.
