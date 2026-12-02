# Decisions log

Short records of design decisions, newest at the bottom. Add one whenever a choice would be asked about
in the oral defense, or when a contract (message) changes. Format: context → decision → why.

## D-001 · .NET 10 LTS + ASP.NET Core MVC (not Blazor)
The brief requires an "ASP.NET Core MVC front end" and grades MVC. Blazor is component-based and its
SignalR circuit would blur the SignalR feature we must demonstrate. We stay on .NET 10 (LTS) even though .NET 11 exists.

## D-002 · SQL Server 2022 in Docker, one database per app
This is the course default with EF Core. One container hosts `SkyBookDb` and `BagTraceDb`, and each app only knows its own
connection string. It runs on Apple Silicon through Rosetta.

## D-003 · Raw RabbitMQ.Client 7 instead of MassTransit
Writing manual ack, retry, DLQ and idempotency ourselves makes every mechanism visible and explainable.
MassTransit v9 also requires a commercial license.

## D-004 · Two topic exchanges, one inbox queue per app
`skybook.events` and `bagtrace.events` (one per publisher) let each app own its outgoing events. Each consumer has a
single durable inbox queue bound with wildcard keys (`lostreport.#`, ...), so adding a message usually needs no new queue.
The full topology lives in `Contracts/Topology.cs` and both apps declare all of it, so start order doesn't matter.

## D-005 · Delayed retry through a TTL queue, then DLQ
On failure the consumer republishes to `<inbox>.retry` (TTL 10 s, which dead-letters back into the inbox) with
`x-retry-count + 1`, and acks the original. After 3 retries it calls `nack(requeue:false)`, so RabbitMQ's dead-letter exchange
moves the message to `<inbox>.dlq`. Poison messages (unknown type / bad JSON) skip retries. A plain `nack(requeue:true)` was
rejected because it causes a tight infinite redelivery loop.

## D-006 · Transactional Outbox + Inbox (idempotent consumer)
App code never publishes directly. It adds an `OutboxMessage` in the same `SaveChanges` as the business change, and a
BackgroundService publishes it with publisher confirms. Consumers store the `MessageId` in `InboxMessages` in the same
transaction as the handler's changes, so redeliveries are detected and acked without reprocessing.

## D-007 · Gemini (free tier) only extracts bag attributes from photos; matching is rule-based
AI output is non-deterministic and hard to defend, so it only pre-fills form fields that staff confirm.
The match score is plain weighted C# code that we can explain line by line.

## D-008 · FakePay dummy gateway inside SkyBook
The brief allows a dummy gateway. It simulates a hosted checkout with published-style test card numbers.
Only the last 4 digits and a generated transaction id are stored. The payment result reaches BagTrace as `DeliveryPaymentCompleted`.

## D-009 · HTTP only in development
HTTPS redirection was removed to keep Docker ports simple (5001/5002). This is acceptable for a local course demo;
in production you'd terminate TLS at a reverse proxy.

## D-010 · Progress tracked in repo files, one file per owner
Multiple Claude Code sessions on two laptops share state through `docs/progress/` and git. Each developer edits only their
own backlog and log files to avoid merge conflicts. Shared files change only via `SH` tasks and PRs.

## D-011 · Demo data: each app seeds its own DB, linked by business keys (SH-11)
`docs/demo-data.md` fixes the demo flights, accounts, tags and found bags. SkyBook seeds flights/passenger/bags and
publishes `BagCheckedIn` for each seeded bag through the outbox, so BagTrace's manifest is filled by the real message flow
instead of a duplicated seed. Seed tags use the reserved range `SB100000–SB199999`; generated tags use `SB200000–SB999999`.
Flight seeds are keyed by flight number (dates are relative to the first run), so restarts never duplicate them.

## D-012 · Passengers can cancel a lost report: new message `LostBagReportCancelled` (SH-10)
The original 10-message catalogue had no way for the passenger to withdraw a report (e.g. the bag turned up at home), so
BagTrace would keep searching for it. We add `LostBagReportCancelled { ReportId, Reason? }` with routing key
`lostreport.cancelled` (SkyBook → BagTrace). It's purely additive: the existing `lostreport.#` binding already routes it to
`bagtrace.inbox`, so no queue or binding changes. SkyBook allows cancelling while the status is **before `Paid`**
(after payment the courier flow has started, so the passenger must contact support instead). BagTrace marks its LostCase
`Cancelled` and should not send further status changes for it; if one crosses in flight, SkyBook ignores it (a cancelled
report is final in SkyBook).

## D-013 · Data-protection keys in a named Docker volume, one key ring per app (SH-12)
ASP.NET Core encrypts the login cookie and antiforgery tokens with data-protection keys. Inside a container they were kept in the container's
own file system, so every `docker compose up --build` created new keys and logged everyone out (and made open forms fail with 400). Each app now
saves its keys to the folder named by `DataProtection:KeysPath`; compose points it at a named volume (`skybook-keys`, later `bagtrace-keys`), which
survives rebuilds like `sqldata` does. Each app has its own key ring and `SetApplicationName`, because the apps must not be able to read each
other's cookies. Local `dotnet run` leaves the setting empty and keeps the default per-user key ring. A file volume was chosen over storing keys in
the database (extra package + migration) for simplicity; the keys are not encrypted at rest, which is fine for a local demo (production would
protect them with a certificate or a key vault). `docker compose down -v` deletes the volume, so it also logs everyone out.


## D-014 · The passenger chooses pickup or delivery, and gives the address before the quote (SH-20)
Before, BagTrace staff decided alone whether a verified bag was picked up or delivered, and the delivery address only reached
BagTrace with the payment, so staff priced a delivery without knowing where it was going (the passenger could be in another
city or country). Now, once the report is `Verified`, SkyBook asks the passenger to choose and publishes
`CollectionMethodChosen { ReportId, Method, DeliveryAddress?, ContactPhone? }` (key `lostreport.collection.chosen`, routed by the
existing `lostreport.#` binding). Staff can only prepare a pickup for an `AirportPickup` choice, and only quote a delivery for a
`HomeDelivery` choice, with the address shown next to the quote form. The business model is unchanged: pickup is free, home
delivery is paid through FakePay (requirement 13). The choice is a **message, not a new status**: the status stays `Verified`
until staff act, so no consumer had to learn a new enum value. It is made once (no race with staff acting on an old choice) and
is also accepted at `AwaitingPayment`, so reports quoted before this change can still finish. `DeliveryPaymentCompleted` keeps
its address/phone fields; SkyBook fills them from the stored choice.

## D-015 · The passenger confirms receipt of a delivery; a problem keeps the case open (SH-20)
Before, any staff member could mark a delivery delivered and close the case without hearing from the passenger. Now, at
`Delivered`, SkyBook offers "I received my bag" → `DeliveryReceiptConfirmed` (BagTrace closes the case with `LostReportClosed`,
resolution `Delivered`) or "Report a problem" → `DeliveryProblemReported { Description }` (case stays open; staff can
re-dispatch, which moves it back to `OutForDelivery`). If the passenger never answers, only a **Manager or Admin** can close the
case without confirmation, and must write a note (an authorized administrative resolution). Closure stays BagTrace's job, so the
passenger's click is a request and SkyBook still only becomes `Closed` when `LostReportClosed` arrives. Airport pickups need no
online confirmation: staff check ID and tag with the passenger standing at the desk.

## D-016 · A bag can only be reported again after a cancelled report (SB-25)
A checked bag belongs to one booking and flight, so once its case is `Closed` (recovered, or declared unrecoverable) or
`Rejected`, a new lost report for the same bag makes no sense. SkyBook now offers, per bag: "Report lost" (never reported),
"Track report" (open report), "View recovery details" (closed after delivery/pickup), "View report" (rejected/unrecoverable)
and "Report again" (only after a `Cancelled` report). The service enforces the same rule on create. No migration was needed:
the filtered unique index still guards double submits, and a closed report never reopens, so a service check is race-free.

## D-017 · One-time ownership exception: Adham's session implemented BT-20 and BT-21
The collection-choice and receipt-confirmation changes need both apps to change together (an old BagTrace would dead-letter the
new message types). With little time left, Hassan agreed that Adham's Claude session implements the BagTrace half on the same
branch (`feature/general-project-fix`), one commit per task, for Hassan to review in the PR. Hassan keeps ownership of BagTrace
and should be able to explain BT-20/BT-21 (see the defense notes in `docs/progress/log/bagtrace.md`).
