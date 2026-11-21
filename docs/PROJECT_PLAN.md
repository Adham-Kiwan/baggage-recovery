# Kickoff Plan — Airport Lost Baggage & Recovery (SkyBook + BagTrace)

## Context
Advanced Programming (.NET) course project, 2026-2027. The brief asks for two separate ASP.NET Core MVC apps, each with its own database, that talk **only through RabbitMQ**, plus a shared contracts library. The accepted topic is:
- **SkyBook** (passenger/client app). Owner: **Adham Kiwan**.
- **BagTrace** (airport staff/admin and reporting app). Owner: **Hassan Kleit**.

This plan locks the tech stack, the domain, the message catalogue and the repo layout, so the two of you can build in parallel without stepping on each other. The grade leans heavily on the oral defense, so where there was a choice, the plan picks the explicit, explainable option over "magic".

## Locked decisions
| Area | Choice | Why |
|---|---|---|
| Runtime | **.NET 10 (LTS)**, ASP.NET Core MVC + Razor views | Already installed (SDK 10.0.101). The brief requires MVC. |
| UI | **Bootstrap 5** + jQuery unobtrusive validation; separate theme per app | MVC-native; client-side validation comes free. Blazor rejected because the brief grades MVC. |
| DB | **SQL Server 2022 in Docker**, one container, two DBs: `SkyBookDb`, `BagTraceDb` | Course default; EF Core 10 code-first migrations. On Apple Silicon, turn on "Use Rosetta" in Docker Desktop. |
| ORM / Auth | EF Core 10 + **ASP.NET Core Identity** (separate per app) | SkyBook roles: `Admin`, `Passenger`. BagTrace roles: `Admin`, `Manager`, `Staff`. |
| Messaging | **RabbitMQ 4 (management image)** + raw **RabbitMQ.Client 7** (async API) | You write manual ack, retry, DLQ and idempotency by hand, which is easy to defend. |
| Reliability bonus | **Outbox pattern** + **idempotent consumers** | Covers the "crash after save" gap and duplicate deliveries. |
| Real-time | **SignalR** (built in) | Staff dashboard sees new lost reports live; passengers see status changes live. |
| AI | **Google Gemini (free tier), `gemini-2.5-flash` vision**, REST via a typed `HttpClient` | BagTrace: found-bag photo → structured attributes (JSON schema output). |
| Reports | **Chart.js 4**, **QuestPDF** (Community license), **ClosedXML** (Excel) | Covers the PDF/Excel export requirement. |
| Payment | **Dummy gateway "FakePay"** inside SkyBook (hosted-checkout simulation, test cards only) | Requirement 13: the result goes to BagTrace as a message. |
| Logging | **Serilog** (console + rolling file) + a `MessageLogs` table in each DB | "Log published, consumed and failed messages." |
| Ops bonus | **Docker Compose** for everything, **health checks** (`/health`: SQL + RabbitMQ), RabbitMQ Mgmt UI at :15672 | One command runs the whole system on both laptops. |
| Repo | **One GitHub monorepo**, one `.sln` | The brief wants one solution. |
| Tests | Not committed for now (optional later: xUnit for matching and idempotency) | |

## Repository layout
```
BaggageRecovery/
├─ BaggageRecovery.sln
├─ docker-compose.yml          # sqlserver, rabbitmq, skybook, bagtrace
├─ .env.example                # SA_PASSWORD, RABBITMQ_USER/PASS, GEMINI_API_KEY (real .env is gitignored)
├─ docs/                       # architecture diagram, message-catalogue.md, screenshots
├─ src/
│  ├─ Shared/
│  │  ├─ BaggageRecovery.Contracts/   # message POCOs + enums + routing-key constants ONLY
│  │  └─ BaggageRecovery.Messaging/   # RabbitMQ connection, topology setup, publisher (confirms),
│  │                                  # ConsumerBase<T> (BackgroundService), retry/DLQ, Outbox + Inbox entities & processor
│  ├─ SkyBook/SkyBook.Web/            # Adham
│  └─ BagTrace/BagTrace.Web/          # Hassan Kleit
```
Inside each Web project, the layers are folders, and every service and repository sits behind an interface:
`Controllers/ Models/(Entities, ViewModels) Data/(DbContext, Migrations, Seed) Repositories/ Services/ Messaging/(Consumers, Handlers) Hubs/ Views/ wwwroot/`.

Ports: SkyBook `:5001`, BagTrace `:5002`, RabbitMQ `:5672` / `:15672`, SQL `:1433`.

## Domain model (draft)
**SkyBook DB:** `ApplicationUser`, `Flight` (number, origin, destination, dep/arr times, capacity), `Booking` (user, flight, seat, status), `CheckedBag` (booking, **TagNumber**, weight, color, type, description), `LostBagReport` (checked bag, description, last seen, contact/delivery address, **Status**, timestamps), `ReportStatusHistory`, `VerificationRequest` (question, answer), `DeliveryQuote`, `PaymentTransaction`, plus `OutboxMessage`, `InboxMessage` (processed message ids) and `MessageLog`.

**BagTrace DB:** `StaffUser`, `LostCase` (mirror of a report received via message, keyed by `ReportId`), `ExpectedBag` (manifest received from `BagCheckedIn`), `FoundBag` (photo path, AI attributes, location found, found at, tag if readable), `MatchCandidate` (case, found bag, score, reasons, decision), `Verification`, `Delivery` (address, courier, fee, status), plus Outbox, Inbox and MessageLog.

**Shared lost-report status enum (in Contracts):**
`Submitted → Received → Searching → PotentialMatch → AwaitingVerification → Verified → AwaitingPayment → Paid → OutForDelivery → Delivered → Closed`, with side exits `ReadyForPickup` and `Rejected/Cancelled`.

**Matching (BagTrace, rule-based so it stays explainable):** a tag-number match scores 100%. Otherwise it is a weighted score: flight/route 30, color 20, bag type 20, brand 15, date window 15. Gemini only fills in the attributes; the scoring itself is deterministic code.

## Message catalogue (10 types, both directions)
Every message carries a base `IntegrationEvent` with `MessageId (Guid)`, `CorrelationId (ReportId)`, `OccurredAtUtc` and `MessageType`. Messages are serialized as JSON (System.Text.Json), and the type name travels in the `type` header.

**Exchange `skybook.events` (topic, durable)** → queue **`bagtrace.inbox`**, bound with `bag.#`, `lostreport.#`, `payment.#`
| Message | Routing key | Purpose |
|---|---|---|
| `BagCheckedIn` | `bag.checkedin` | Builds the BagTrace manifest, so a found tag can be traced to a passenger. |
| `LostBagReported` | `lostreport.created` | Opens a LostCase. A SignalR alert goes to staff. |
| `LostBagReportUpdated` | `lostreport.updated` | Passenger adds or edits the description. |
| `VerificationAnswered` | `lostreport.verification.answered` | Passenger's answer to the ownership question. |
| `DeliveryPaymentCompleted` | `payment.completed` | Requirement 13. Includes amount and transaction id (`payment.failed` is optional). |

**Exchange `bagtrace.events` (topic, durable)** → queue **`skybook.inbox`**, bound with `lostreport.#`, `delivery.#`
| Message | Routing key | Purpose |
|---|---|---|
| `LostReportStatusChanged` | `lostreport.status.changed` | Drives the passenger tracking timeline and a SignalR toast. |
| `VerificationRequested` | `lostreport.verification.requested` | Staff asks something like "What's inside the front pocket?" |
| `DeliveryQuoteIssued` | `delivery.quote.issued` | Fee and ETA, which unlock "Pay for home delivery". |
| `DeliveryStatusChanged` | `delivery.status.changed` | Dispatched / delivered, with courier info. |
| `LostReportClosed` | `lostreport.closed` | Final resolution (delivered, picked up, or unrecoverable). |

**Reliability topology (built by `BaggageRecovery.Messaging` on startup):**
- Each inbox queue is durable, with `x-dead-letter-exchange = dlx`. Each one gets a `<queue>.retry` queue (TTL 10s, which dead-letters back to the main queue) and a `<queue>.dlq`.
- Consumers use `autoAck=false`. On failure the message is republished to retry with `x-retry-count + 1`; after 3 attempts it goes to the DLQ and gets a `MessageLog` row.
- **Idempotency:** the handler inserts `InboxMessage(MessageId)` in the same DB transaction as its domain change, so a duplicate becomes a no-op ack.
- **Outbox:** a service writes the entity and an `OutboxMessage` in one `SaveChanges`. `OutboxPublisherService` (BackgroundService) polls every 2s, publishes with **publisher confirms**, and marks the row sent.
- RabbitMQ credentials live in configuration/env only (never hard-coded).

## End-to-end story (also the demo script)
1. A SkyBook Admin creates flights. A passenger registers, books a flight and checks in 1–2 bags (a tag is generated) → `BagCheckedIn`.
2. The passenger reports a lost bag from "My Trips" → `LostBagReported`. The BagTrace dashboard pops it live (SignalR). BagTrace replies `Received`/`Searching` and the passenger's timeline updates live.
3. Staff register a found bag and upload a photo. **Gemini** fills color, type, brand and marks; staff confirm. The matching engine ranks open cases.
4. Staff open the top match → `VerificationRequested`. The passenger answers in SkyBook → `VerificationAnswered`. Staff verify → `Verified` + `DeliveryQuoteIssued`.
5. The passenger pays through FakePay → `DeliveryPaymentCompleted`. BagTrace creates the Delivery → `OutForDelivery` → `Delivered` → `LostReportClosed`.
6. **Offline demo:** `docker compose stop bagtrace`, file a report, show the message waiting in `bagtrace.inbox` in the Mgmt UI, start it again, and it is processed. Also show a poison message landing in the DLQ.
7. BagTrace reports: cases per day, status breakdown, average recovery time, match rate, delivery revenue, top flights/routes, with export to PDF and Excel.

## Feature ownership
**Adham Kiwan — SkyBook:** Identity (Passenger/Admin), Flight CRUD (admin), booking flow, bag check-in, lost report create/edit/cancel, tracking timeline + SignalR `PassengerHub` (user-scoped groups), verification answer page, FakePay checkout + `PaymentTransaction`, consumers for the 5 BagTrace→SkyBook messages, passenger notifications.

**Hassan Kleit — BagTrace:** Identity (Admin/Manager/Staff), staff user management, LostCase list/detail, FoundBag CRUD + photo upload + `GeminiBagAnalyzer : IBagImageAnalyzer`, matching engine, verification workflow, delivery management, `StaffHub` live dashboard, Chart.js reports + QuestPDF/ClosedXML export, consumers for the 5 SkyBook→BagTrace messages.

**Shared (pair on it in week 1, then change only via a PR you both review):** Contracts, the Messaging library, docker-compose, `.env.example`, `docs/message-catalogue.md`, architecture diagram.

## Milestones
1. **Foundation (together):** create the repo and `.sln`; write docker-compose (sqlserver, rabbitmq) and `.env.example`; scaffold both MVC apps with Identity + EF; write Contracts (all 10 messages) and the Messaging lib (topology, publisher, ConsumerBase, Outbox, Inbox). **Exit test:** a ping message makes a round trip SkyBook → BagTrace → SkyBook through the outbox.
2. **Core CRUD (parallel):** SkyBook flights/bookings/bags; BagTrace found bags/cases/staff. Seed data in both.
3. **Lost-bag workflow (parallel, integrate often):** messages 1–4 and 6–7 wired end to end; SignalR on both sides.
4. **Advanced:** Gemini vision + matching (Hassan); FakePay + delivery flow (Adham); messages 5, 8–10.
5. **Reporting & polish:** dashboard, exports, validation everywhere, error pages, health checks, logging review, responsive UI pass.
6. **Delivery:** Dockerfiles for both apps in compose, docs (features, diagram, message catalogue, screenshots), rehearse the 3–5 min demo. Each of you should be able to explain the *other* app's message handling too.

## Git conventions
- `main` is protected. Branches are `feature/skybook-*`, `feature/bagtrace-*`, `shared/*`, merged via PR.
- Any change under `src/Shared/` needs the other person's review, because it is the contract between you.
- Never commit `.env`, API keys or `appsettings.*.Local.json`. Use `dotnet user-secrets` or `.env`.

## Verification (how we'll know the kickoff worked)
- `docker compose up --build` on both laptops brings up 4 healthy containers. `/health` on both apps returns Healthy.
- RabbitMQ Mgmt UI shows the 2 exchanges, `dlx`, and the inbox, retry and DLQ queues for each app.
- Round-trip check: a lost report filed in SkyBook appears live on the BagTrace dashboard, and a status change in BagTrace appears live in SkyBook.
- Offline check: stop one app, send messages, restart it, and nothing is lost. Duplicate check: republishing the same `MessageId` changes nothing.
