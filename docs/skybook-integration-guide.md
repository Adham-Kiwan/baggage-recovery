# Integrating BagTrace with SkyBook

A hand-over guide for Hassan (BagTrace), written by Adham (SkyBook) once SkyBook's milestones M1–M5 were done.
It says exactly what SkyBook sends, what it expects back, how it reacts to every BagTrace message, and how to test
BagTrace against SkyBook **without Adham being around**.

The contract itself (class names, fields, routing keys) is in [`message-catalogue.md`](message-catalogue.md); this guide adds the
behaviour behind it. SkyBook's own design decisions and defense notes are in [`progress/log/skybook.md`](progress/log/skybook.md).

---

## 1. Run SkyBook

```bash
docker compose up --build -d sqlserver rabbitmq skybook     # SkyBook on http://localhost:5001
```

| What | Value (local test values from the seed / `.env.example`) |
|---|---|
| Passenger (demo) | `passenger@skybook.local` / `Passenger#2026` (Lina Haddad, booking `SKB-DEMO01` on SB101 BEY→LHR, bags `SB100001`, `SB100002`) |
| Admin | `admin@skybook.local` / `Admin#2026` |
| Health | http://localhost:5001/health |
| Admin pages | Flights, **Bookings**, **Lost reports** (read-only, every report with its timeline and payments), **Diagnostics** (message log) |
| RabbitMQ UI | http://localhost:15672 (`baggage` / `baggage_dev_pw`) |

To file a lost report as the passenger: **Lost Bags → Report a lost bag → pick SB100001 or SB100002 → Send report**.
A bag can have one open report at a time. Only a **cancelled** report frees it for a new one; once its case is `Closed` or
`Rejected` the bag shows "View recovery details" / "View report" instead (D-016). The report page updates live (SignalR):
keep it open while BagTrace sends messages.

New passenger accounts (Register) start with no trips. To report one of their bags, book a flight, check in a bag, and the
flight must have **departed** (an admin can move a flight's departure into the past under Flights → Edit).

---

## 2. Message rules both apps rely on

These come from the shared Messaging library, so BagTrace already follows them when it publishes through `IOutbox`.
They matter when you publish **by hand** (RabbitMQ UI or `tools/rabbit/publish.py`).

| Rule | Why it matters |
|---|---|
| AMQP property `type` = the class name (`LostReportStatusChanged`, …) | The consumer picks the handler by `type`. Unknown or missing → straight to `<inbox>.dlq`. |
| Body is camelCase JSON, enums as **strings** (`"newStatus":"Verified"`), Guids as strings, times in UTC with `Z` | `JsonSerializerDefaults.Web` + `JsonStringEnumConverter`. Property names are matched case-insensitively. |
| Body `messageId` = a new Guid per message (and the same value in the AMQP `message_id`) | **Duplicate detection uses the body's `messageId`.** If it's missing, every copy gets a random id and duplicates are NOT caught. |
| Body `occurredAtUtc` = when it happened, from the **publisher's** clock | SkyBook orders BagTrace's messages by this value (section 5). Missing → "now". |
| `required` fields missing or the wrong type (e.g. `"reportId":"oops"`) | Treated as invalid JSON → `<inbox>.dlq` immediately, no retries. |
| `correlationId` = the ReportId | Used on Diagnostics to follow one case; SkyBook sets it on everything it sends. |

---

## 3. What SkyBook sends (exchange `skybook.events` → queue `bagtrace.inbox`)

All of them carry `ReportId` (= SkyBook's `LostBagReport.Id`, a Guid SkyBook generates) except `BagCheckedIn`.
**Use that ReportId as the key of your LostCase**: every message back must carry the same value.

| Message | Routing key | When SkyBook sends it | What BagTrace should do |
|---|---|---|---|
| `BagCheckedIn` | `bag.checkedin` | A passenger checks in a bag (also once for each seeded bag) | Add to the expected-bags manifest (key: `BagId` / `TagNumber`). |
| `LostBagReported` | `lostreport.created` | Passenger files a report | Create the LostCase (status `Submitted`), then send `Received`. |
| `LostBagReportUpdated` | `lostreport.updated` | Passenger edits the details (only before `Verified`) | Update the case description/attributes (re-run matching). |
| `LostBagReportCancelled` | `lostreport.cancelled` | Passenger cancels (only before `Paid`) | Mark the case `Cancelled`; send nothing more for it. |
| `VerificationAnswered` | `lostreport.verification.answered` | Passenger answers your question (once per VerificationId) | Show the answer to staff; then verify or reject. |
| `CollectionMethodChosen` | `lostreport.collection.chosen` | After `Verified`, the passenger chooses `AirportPickup` or `HomeDelivery` (once; also accepted at `AwaitingPayment`). `deliveryAddress` + `contactPhone` are set for `HomeDelivery` | Store the choice. Pickup → staff mark it ready; delivery → staff quote for **that address** (D-014). |
| `DeliveryPaymentCompleted` | `payment.completed` | FakePay payment succeeded (exactly once per report). Address/phone = the ones from the choice | Create the Delivery (address, phone, fee); start the courier flow. |
| `DeliveryReceiptConfirmed` | `lostreport.delivery.confirmed` | At `Delivered`, the passenger confirms the bag arrived (once) | Close the case → `LostReportClosed(Delivered)` (D-015). |
| `DeliveryProblemReported` | `lostreport.delivery.problem` | At `Delivered`, the passenger reports a problem (`description`, one open problem at a time) | Keep the case open; re-dispatch (→ `OutForDelivery`) or a Manager/Admin closes it with a note. |

Real payloads captured from SkyBook (only the ids differ each time):

```json
// BagCheckedIn
{"bagId":"89742e2b-cb06-4678-9f3e-08c38f8c532c","tagNumber":"SB790765","passengerName":"Karim Nasser","flightNumber":"SB901",
 "origin":"BEY","destination":"CDG","departureUtc":"2026-11-23T08:38:00Z","bagType":"Duffel","color":"Blue","weightKg":18.5,
 "messageId":"cb21c521-…","correlationId":"89742e2b-…","occurredAtUtc":"2026-11-21T20:39:11.326764Z","messageType":"BagCheckedIn"}

// LostBagReported
{"reportId":"3d071d69-057b-4fbe-8f80-4934c36a2ad5","tagNumber":"SB100002","passengerName":"Lina Haddad",
 "passengerEmail":"passenger@skybook.local","passengerPhone":"+961 70 123 456","flightNumber":"SB101","origin":"BEY",
 "destination":"LHR","flightDateUtc":"2026-11-19T08:00:00Z","bagType":"Backpack","color":"Grey","brand":null,
 "description":"North Face backpack, laptop sleeve","lastSeenLocation":null, "messageId":"…","correlationId":"3d071d69-…",
 "occurredAtUtc":"2026-11-21T21:06:55.209199Z","messageType":"LostBagReported"}

// LostBagReportUpdated
{"reportId":"3016021b-61a2-41db-b2be-52b3eff08b9a","bagType":"Duffel","color":"Blue","brand":"Adidas",
 "description":"Blue duffel, white Adidas logo","lastSeenLocation":null, "messageId":"…","correlationId":"3016021b-…",
 "occurredAtUtc":"…","messageType":"LostBagReportUpdated"}

// LostBagReportCancelled
{"reportId":"1c5eec54-17ba-4daa-b1f3-3a0f590d3457","reason":"Found it in the hotel lobby", "messageId":"…", …}

// VerificationAnswered  (verificationId = the one YOU sent)
{"reportId":"3d071d69-057b-4fbe-8f80-4934c36a2ad5","verificationId":"11111111-1111-1111-1111-000000000001",
 "answer":"A red passport holder and a phone charger", "messageId":"…", …}

// DeliveryPaymentCompleted  (quoteId = the one YOU sent; amount/currency copied from that quote)
{"reportId":"3d071d69-057b-4fbe-8f80-4934c36a2ad5","quoteId":"22222222-2222-2222-2222-000000000001",
 "transactionId":"FP_7667AFA49E6EB66B40FC0BA6","amount":25.00,"currency":"EUR",
 "deliveryAddress":"12 Rue Clemenceau, Hamra, Beirut 1103","contactPhone":"+961 70 123 456", "messageId":"…", …}
```

Colours come from a fixed list (`Black, Grey, Silver, White, Blue, Navy, Red, Green, Yellow, Orange, Brown, Beige, Purple, Pink, Multicolour`,
from `BagCheckInViewModel.Colors`) so your matching can compare them exactly. `bagType` is the shared `BagType` enum.

---

## 4. What SkyBook does with BagTrace's messages (exchange `bagtrace.events` → queue `skybook.inbox`)

**BagTrace owns the report status.** Only `LostReportStatusChanged` moves it, plus two exceptions:
SkyBook sets `Paid` itself when FakePay succeeds, and `LostReportClosed` sets `Closed`. Questions, quotes and delivery updates only add data.
So send the status changes explicitly, as listed in section 6, and both apps will always show the same status.

Every applied message also creates an in-app **notification** for the passenger (navbar bell) and updates their open page live.
A message SkyBook ignores (see the "Ignored when" column) is still **acked** and logged as a warning `Ignored <Type> …: <reason>`;
it creates no notification and is not retried.

| Message | SkyBook stores / shows | Ignored when |
|---|---|---|
| `LostReportStatusChanged { ReportId, NewStatus, Note?, ChangedBy? }` | New status + timeline entry with your note and staff name. Edit/Cancel/Pay buttons follow the status. | Unknown ReportId; report already `Closed`/`Rejected`/`Cancelled`; `NewStatus = Submitted`; report **already paid** and the new status is a pre-payment one (`Received`…`AwaitingPayment`); **stale** (`occurredAtUtc` older than the last status change SkyBook applied). |
| `VerificationRequested { ReportId, VerificationId, Question }` | A question card the passenger answers **once** (2–500 chars). Several rounds allowed: each needs a **new VerificationId**. Only the newest question (by your `occurredAtUtc`) can be answered. | Unknown/final report; same VerificationId already stored; empty question. Question longer than 500 chars is cut. |
| `DeliveryQuoteIssued { ReportId, QuoteId, Amount, Currency, EstimatedDeliveryUtc, ExpiresAtUtc? }` | Quote card with "Pay for home delivery". Payable only if it is the **latest** quote (by `occurredAtUtc`), not expired, and the status is `Verified` or `AwaitingPayment`. `ExpiresAtUtc = null` → valid until replaced. | Unknown/final report; same QuoteId already stored; **amount ≤ 0, > 1000, or more than 2 decimals**; currency not 3 letters (lower case is fine, it's upper-cased). |
| `DeliveryStatusChanged { ReportId, DeliveryId, Status, CourierName?, Note? }` | Delivery card (latest update by `occurredAtUtc`) + timeline entry. Status `Scheduled`/`Dispatched`/`Delivered`/`Failed`. | Unknown report; report `Cancelled`/`Rejected`. (Accepted even on a `Closed` report: a late update is still history.) |
| `LostReportClosed { ReportId, Resolution, Note? }` | Status `Closed` + resolution card; the report becomes **read-only** (no edit, cancel, answer, pay). Resolution `Delivered`/`PickedUp`/`Unrecoverable`/`CancelledByPassenger`. | Unknown report; report `Cancelled`/`Rejected`; already closed with a resolution. |

What the passenger sees per status (so your staff know what to expect):

| Status | Passenger can… |
|---|---|
| `Submitted`, `Received`, `Searching`, `PotentialMatch`, `AwaitingVerification` | edit details, cancel |
| `Verified`, `AwaitingPayment` | cancel; choose pickup or home delivery (once, with the address for delivery); pay the latest valid quote **only after choosing home delivery** |
| `Paid`, `OutForDelivery` | nothing (delivery under way) |
| `Delivered` | confirm receipt, or report a problem (cleared when you send the next status, e.g. a re-dispatch) |
| `ReadyForPickup` | see pickup instructions (desk at the destination airport, bring ID + tag) |
| `Closed`, `Rejected`, `Cancelled` | nothing (read-only) |

A question can be answered in any open status, so send `AwaitingVerification` mostly for your own staff and for the passenger's hint text.

---

## 5. Order, duplicates and retries: what SkyBook guarantees

- **Duplicates:** the same `messageId` twice → the second is logged `Ignored duplicate` and skipped (Diagnostics shows `Duplicate`).
  The same question/quote under a new `messageId` → stored once (unique VerificationId / QuoteId).
- **Out of order:** RabbitMQ keeps order within a queue, but a retried message comes back ~10 s later. SkyBook keeps the `occurredAtUtc`
  of the last status it applied and **drops older status changes**. Questions, quotes and delivery updates are all stored, and "latest"
  always means the newest `occurredAtUtc`, so an older one arriving late never wins. Only BagTrace timestamps are compared with each
  other, so the two machines' clocks don't need to agree. A timestamp in the future is treated as "now".
  → **Stamp `occurredAtUtc` when the change happens in BagTrace** (the `IntegrationEvent` default does this) and never reuse an old value.
- **Failures:** if SkyBook can't process a message (database down, a concurrent update) it throws → retried 3× (10 s apart) → `skybook.inbox.dlq`.
  Expected "can't apply" cases (table in section 4) are acked instead, so they never reach the DLQ.
- **Payment:** `DeliveryPaymentCompleted` is sent **once per report** (FakePay is idempotent and the database allows one successful payment
  per report). Still make your handler idempotent (inbox + "Delivery already exists for this report").

---

## 6. Sequences SkyBook expects (integration checkpoints)

In every step "→ SkyBook" means BagTrace publishes it, "← SkyBook" means SkyBook publishes it. Each BagTrace message needs a new
`messageId` and a fresh `occurredAtUtc`.

**IC-1 · Lost report flow**
1. Passenger checks in a bag ← `BagCheckedIn` (manifest).
2. Passenger reports it ← `LostBagReported` → staff see it live on the dashboard.
3. → `LostReportStatusChanged(Received)`, later `(Searching)`, `(PotentialMatch)`. Each appears live on the passenger's timeline.
4. Passenger edits ← `LostBagReportUpdated` (only before `Verified`). Passenger cancels ← `LostBagReportCancelled` (then stop sending).
5. Stop BagTrace, file/edit a report, start BagTrace: the queued messages arrive (outbox + durable queue).

**IC-2 · Verification**
1. → `VerificationRequested { verificationId: <new>, question }` (+ `LostReportStatusChanged(AwaitingVerification)`).
2. Passenger answers ← `VerificationAnswered { verificationId, answer }`.
3. Correct → `LostReportStatusChanged(Verified)`.
   Wrong → `LostReportStatusChanged(Searching)` (the passenger's Edit/Cancel come back live) and later a **new** `VerificationRequested`
   with a **new** VerificationId.

**IC-3 · Payment and delivery**
0. → `LostReportStatusChanged(Verified)` ← `CollectionMethodChosen { method: "HomeDelivery", deliveryAddress, contactPhone }`
   (or `"AirportPickup"`, see below). Don't quote before the passenger chose home delivery.
1. → `DeliveryQuoteIssued { quoteId: <new>, amount: 25.00, currency: "EUR", estimatedDeliveryUtc, expiresAtUtc }`
   → `LostReportStatusChanged(AwaitingPayment)`.
2. Passenger pays with FakePay (test card `4242 4242 4242 4242`, any future expiry, any 3-digit CVC; `4000 0000 0000 0002` = declined)
   ← `DeliveryPaymentCompleted { quoteId, transactionId: "FP_…", amount, currency, deliveryAddress, contactPhone }`. SkyBook shows `Paid` itself;
   sending `LostReportStatusChanged(Paid)` as well is harmless.
3. → `LostReportStatusChanged(OutForDelivery)` + `DeliveryStatusChanged { deliveryId, status: "Dispatched", courierName }`.
4. → `DeliveryStatusChanged(Delivered)` + `LostReportStatusChanged(Delivered)`.
5. Passenger confirms ← `DeliveryReceiptConfirmed` → `LostReportClosed { resolution: "Delivered", note }` → both apps end `Closed`.
   - Problem instead ← `DeliveryProblemReported { description }` → re-dispatch: `DeliveryStatusChanged(Dispatched)` +
     `LostReportStatusChanged(OutForDelivery)`, then back to step 4. No answer at all: a Manager/Admin sends `LostReportClosed` with a note.
   - Quote expired (or had no expiry) before payment? Send a **new** `DeliveryQuoteIssued` (new QuoteId).
   - Pickup instead of delivery: `Verified` ← `CollectionMethodChosen(AirportPickup)` → `LostReportStatusChanged(ReadyForPickup)` →
     `LostReportClosed(PickedUp)` (staff check ID and tag at the desk; no online confirmation).
   - Can't be found: `LostReportStatusChanged(Rejected)` with a note, or `LostReportClosed(Unrecoverable)`.

**IC-4 · Failure demo:** publish a bad message (e.g. body `{"reportId": "oops"}`) → it lands in the DLQ, visible in the RabbitMQ UI and on Diagnostics.

**Don't send:** a status from before `Paid` once the passenger paid; anything after `Cancelled`; `Submitted` (SkyBook's own first state).
SkyBook ignores them (logged), but your case and SkyBook's report would then disagree.

---

## 7. Testing BagTrace against SkyBook, without Adham

Scripts in [`tools/rabbit/`](../tools/rabbit) (Python 3, no packages needed; they use the RabbitMQ management API):

```bash
# Pretend to be SkyBook → tests BagTrace's consumers
python3 tools/rabbit/publish.py skybook.events LostBagReportCancelled lostreport.cancelled '{"reportId":"<report id>","reason":"test"}'

# Pretend to be BagTrace → see how SkyBook reacts (keep the report page open)
python3 tools/rabbit/publish.py bagtrace.events LostReportStatusChanged lostreport.status.changed '{"reportId":"<report id>","newStatus":"Received","changedBy":"Sam"}'

# Same message twice (duplicate test): pass the same --message-id
python3 tools/rabbit/publish.py bagtrace.events LostReportStatusChanged lostreport.status.changed '{"reportId":"<id>","newStatus":"Searching"}' --message-id 7d0c1e8a-0000-4000-8000-000000000001

# What is waiting in a queue (messages stay there)
python3 tools/rabbit/peek.py bagtrace.inbox
python3 tools/rabbit/peek.py bagtrace.inbox.dlq 50
```

The easiest end-to-end check is to run **both** apps (`docker compose up --build -d`), act as the passenger in SkyBook and as staff in
BagTrace. To find a ReportId: SkyBook admin → Lost reports → open a report (the id is in the URL), or the passenger's report page URL.
SkyBook's **Diagnostics** page lists every message it published/consumed (Published, Consumed, Duplicate, DeadLettered), and its admin
**Lost reports** page shows each report's timeline exactly as BagTrace's messages changed it.

---

## 8. Messages waiting for you right now

During SkyBook's M2–M4 tests BagTrace was stopped, and on 2026-11-22 a Docker restart started an old BagTrace image (Ping handler only)
that dead-lettered everything waiting. So `bagtrace.inbox.dlq` holds **18 real SkyBook messages** (6 `BagCheckedIn`, 6 `LostBagReported`,
2 `LostBagReportUpdated`, 1 `LostBagReportCancelled`, 2 `VerificationAnswered`, 1 `DeliveryPaymentCompleted`) plus **1 `TotallyUnknownEvent`**
(the SH-07 poison test; leave it there or purge it).

Once your handlers exist (BT-06…BT-14), replay them in their original order:

```bash
python3 tools/rabbit/move_dlq.py bagtrace.inbox.dlq bagtrace.inbox --dry-run --skip TotallyUnknownEvent   # check first
python3 tools/rabbit/move_dlq.py bagtrace.inbox.dlq bagtrace.inbox --skip TotallyUnknownEvent
```

They keep their `type` and `message_id`, so anything already processed is skipped as a duplicate. Note that several of these reports are
already Closed in SkyBook (their status changes were published by hand during the tests), so their LostCases won't match SkyBook's state.
For a clean demo it's simpler to reset everything instead: `docker compose down -v` (deletes both databases, the queues and the saved
login keys), then `docker compose up --build -d`. SkyBook re-seeds and re-publishes the demo bags.

(The RabbitMQ UI's "Move messages" button needs the shovel plugin, which isn't enabled in our container; that's why the script exists.
Earlier SkyBook logs mention the button: use the script instead.)

---

## 9. Troubleshooting

| Symptom | Likely cause |
|---|---|
| SkyBook log: `Dead-lettered … No handler registered for message type` | `type` property misspelled or missing (it must be the class name). |
| SkyBook log: `Dead-lettered … Invalid JSON` | Wrong field type (Guid/enum/date) or a missing required field. |
| SkyBook log: `Ignored LostReportStatusChanged … stale` | `occurredAtUtc` older than a status you sent before (reused an old timestamp?). |
| SkyBook log: `Ignored … unknown report` | ReportId isn't SkyBook's (each app has its own database; use the id from `LostBagReported`). |
| SkyBook log: `Ignored … already recorded` | Same VerificationId / QuoteId sent again; send a new id for a new round/quote. |
| SkyBook log: `Ignored … would go back before Paid` | Pre-payment status sent after the passenger paid. |
| Passenger can't pay | Quote expired, not the latest, or the status isn't `Verified`/`AwaitingPayment` (the reason is shown on the quote card). |
| `publish.py` prints `NOT ROUTED` | Routing key doesn't match a binding (see `Topology.cs` / the catalogue). |
| Logged out after a rebuild | Fixed for SkyBook by SH-12 (keys in a volume); BagTrace needs the same change (snippet in `progress/SHARED.md`, SH-12). |

Logs: `docker logs baggage-recovery-skybook-1` (or `src/SkyBook/SkyBook.Web/logs/` when run locally). Search for `Ignored`, `Dead-lettered`, the ReportId or the messageId.
