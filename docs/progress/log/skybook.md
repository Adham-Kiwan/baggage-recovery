# SkyBook session log (newest first)

## 2026-12-04 · SB-22 SkyBook screenshots + feature list · done
- **Changed:** `docs/images/skybook-{home,tracking,payment}.png`, feature list in `README.md`. No app code changed.
- **How to test:** open `README.md` on GitHub and check that the images load.
- **Defense notes:** see SH-13/SH-14 in `log/shared.md` (same branch).
- **Next / open issues:** no SkyBook tasks left; remaining work is in `SHARED.md`.

## 2026-12-02 · Joint review follow-ups (SH-20, SB-25, SB-26, SB-27) · done
- **Branch:** `feature/general-project-fix` (one commit per task; BT-20/21 on the same branch, see D-017).
- **Why:** Codex reviewed both apps on Hassan's laptop. We implemented 1, 2, 4, 5, 6 and skipped 3 (free standard / paid express delivery):
  pickup stays free, home delivery stays paid through FakePay.
- **Changed:**
  - SH-20: `Contracts/Enums.cs` (`CollectionMethod`), `Events/FromSkyBook/SkyBookEvents.cs` (`CollectionMethodChosen`, `DeliveryReceiptConfirmed`,
    `DeliveryProblemReported`), catalogue rows 12–14, D-014…D-017, integration guide (sections 1, 3, 4, IC-3).
  - SB-25: `LostReportRules` (`MostRelevant`, `ReportStateOf`, new `WhyCannotReport`, ReadyForPickup cancel wording), repository
    `GetReportSummariesForBagsAsync` (replaces `GetBagIdsWithOpenReportAsync`), `BagReportState`/`BagReportActionViewModel`,
    `Views/Shared/_BagReportAction.cshtml` used by `Trips/Details` and `LostBags/ChooseBag`.
  - SB-26: `LostBagReport.CollectionMethod/CollectionChosenAtUtc` (migration `AddCollectionChoice`), `ChooseCollectionAsync` + POST
    `LostBags/ChooseCollection`, `_ReportCollection.cshtml`, `Validation/RequiredIfAttribute.cs` + `requiredif` adapter, `site.js` address
    toggle, `passenger-live.js` keeps radio choices on live refresh, pay form without address (`PaymentService` copies it from the report),
    choice-aware hints / "action needed" pill, admin report shows the choice.
  - SB-27: `ReceiptConfirmedAtUtc`, `DeliveryProblemReportedAtUtc`, `DeliveryProblemDescription` (migration `AddDeliveryReceipt`),
    `ConfirmReceiptAsync`/`ReportDeliveryProblemAsync` + POSTs, `_ReportReceipt.cshtml`, open problem cleared in `ApplyStatusChangeAsync`.
- **How to test (full stack):** report SB100001 → BagTrace match/ask → answer → verify → the report page asks "How do you want to get your bag
  back?". Pickup: BagTrace shows the choice, only "Mark ready for airport pickup" → confirm at desk → Closed(PickedUp) → the trip page shows
  "View recovery details". Delivery: give an address → BagTrace shows it above the quote form → quote → pay (address not asked again) →
  dispatch → deliver → "Did you receive your bag?" → confirm (case closes) or report a problem (staff re-dispatch).

### Verification (2026-12-02, fresh `docker compose -p brtest` stack, scripted HTTP + headless browser)
| Task | Criterion | Result |
|---|---|---|
| SB-25 | Report / Track / Report again (after cancel) / View recovery details; direct GET for a recovered bag refused | ✅ |
| SB-26 | Choice card at Verified; delivery without address refused (server and client); second choice refused; quote card shows "Deliver to", no address input; FakePay carries the chosen address to BagTrace; pickup choice → no quote | ✅ |
| SB-26 | Live refresh (real SignalR push) keeps the selected radio, the typed address and the visible fields | ✅ |
| SB-27 | Receipt card at Delivered; short problem refused; problem → second problem refused; re-dispatch clears it; confirm → Closed(Delivered); manager close note shown | ✅ |
| All | 55/55 scripted checks, DLQs empty, no app errors; migrations applied to the existing dev DB | ✅ |

### Defense notes
- **Why the choice is a message, not a new status:** the status stays `Verified` until staff act, so no enum value was added that the other
  app would have to learn; `CollectionMethodChosen` is purely additive and rides the existing `lostreport.#` binding.
- **Why the address comes before the quote:** staff price the delivery and estimate the arrival for the real destination; FakePay then copies
  that same address, so `DeliveryPaymentCompleted` didn't change.
- **Why SkyBook doesn't close the report itself on "I received it":** BagTrace owns closing a case (it frees the found bag); the passenger's
  click is a request, and SkyBook becomes `Closed` only when `LostReportClosed` arrives, so both apps can't disagree.
- **Why SB-25 needs no migration:** the rule "no new report after Closed/Rejected" is checked in the service; a closed report never reopens,
  and the existing filtered unique index still blocks two open reports from a double click.

## 2026-11-22 · M5 Polish (SB-19, SB-20, SB-21) · done
- **Branch:** `feature/skybook-m5`.
- **Changed:**
  - SB-19: `Controllers/AdminController.cs` (Bookings, Reports, Report), `Repositories/{I,}AdminOverviewRepository.cs`, `Services/{I,}AdminOverviewService.cs`,
    `Models/ViewModels/{AdminViewModels,PagerViewModel}.cs`, `Views/Admin/{Bookings,Reports,Report}.cshtml`, `Views/Shared/_Pager.cshtml`,
    `Views/Shared/_ReportTimeline.cshtml` (timeline extracted from the passenger page, shared with admin), admin nav links. Config `Admin:PageSize` (default 20).
  - SB-20: `Models/ErrorViewModel.cs`, `Views/Shared/Error.cshtml`, `HomeController.Error/StatusCodePage`, `Program.cs` (exception handler + status code pages
    in every environment; `Errors:ShowDeveloperPage` = true shows stack traces when debugging).
  - SB-21: "Your action needed" pill on Lost Bags (+ `needsAction` in the push, toggled live), navbar `expand-lg` + no-wrap labels, brand pager CSS.
- **How to test:**
  1. Log in as `admin@skybook.local` → Bookings / Lost reports: search (reference, tag, flight, name, email), status, "Open only", paging (run with env
     `Admin__PageSize=2` to see several pages with the demo data), open a report → payments, questions, timeline, no forms.
  2. Any URL that doesn't exist, another passenger's report id, a bad id → "Page not found" (status 404). POST without the antiforgery token → "This form has expired" (400).
     Stop SQL Server and open a page → "Something went wrong" (500) with a reference, no stack trace; the exception is in the log.
  3. Phone width (375px): every page, no sideways scrolling. Lost Bags: a report waiting for an answer/payment/pickup shows "Your action needed" (updates live).

### Verification (2026-11-22, local run with `Admin__PageSize=2`, then the rebuilt Docker container; BagTrace stopped)
| Task | Criterion | How verified | Result |
|---|---|---|---|
| SB-19 | Admin sees all bookings and reports | Bookings: 6 rows over 3 pages; Reports: 6 rows over 3 pages, tiles Open 2 / Waiting 2 / Finished 4 | ✅ |
| SB-19 | Filters | Reports: `openOnly` → 2, `status=Closed` → 3, tag `SB790765` → 1 (other passenger), email + status + page combined; Bookings: Cancelled → 1, "Lina" → 2; no match → empty state | ✅ |
| SB-19 | Paging keeps filters | Page links carry `q`/`status`/`openOnly`; `page=99` → last page; `page=-3` → page 1; disabled arrows aren't links (fixed) | ✅ |
| SB-19 | Read-only, admin only | Report detail: both FakePay attempts (last4 only), questions, timeline, 0 forms; passenger → `/Admin/*` = Access denied; unknown id → 404 | ✅ |
| SB-20 | Server + client validation on every form | Audit: every data-entry view loads `_ValidationScriptsPartial`; GET filters re-checked on the server (bad enum/length → unfiltered list) | ✅ |
| SB-20 | Friendly 404/500 | `/no/such/page`, bad id, other passenger's report → "Page not found" (404); missing token → "This form has expired" (400); SQL Server stopped → "Something went wrong" (500), reference shown, 0 stack-trace leaks | ✅ |
| SB-20 | No unhandled exceptions in a demo run | Today's log: errors only during the overnight Docker restart and my deliberate SQL outage; none from the app itself | ✅ |
| SB-21 | 375px, consistent UI | 13 passenger + 7 admin pages: no element wider than the viewport; tablet (768px): hamburger; desktop: nav on one row; brand-coloured pager | ✅ |
| SB-21 | Empty states | Lost Bags, Trips, Search, Notifications, Flights, Diagnostics, Admin lists (incl. "no match") | ✅ |
| SB-21 | Action pill live | Verified → pill hidden, AwaitingPayment → pill shown, without reload | ✅ |
| All | Docker | `docker compose up --build -d skybook` → `/health` Healthy, 404 page served | ✅ |

**Not verified:** nothing pending inside SkyBook. The integration checkpoints still need BagTrace (see M4 entry).

**Bugs found and fixed:** pager "previous" on page 1 linked to `page=0`, which failed validation and dropped the filters (now clamped, arrows disabled as text);
a page number past the end showed an empty table (now the last page); the admin navbar wrapped onto two lines between 768 and 992px (now collapses).

### Decisions
- Admin pages are **read-only**: statuses come from BagTrace, payments from FakePay; an admin changing a report would make the two apps disagree.
- Admin queries live in their **own repository** (`IAdminOverviewRepository`): every passenger repository method filters by user id, and the "all users"
  queries don't exist there, so a passenger page can't accidentally call one.
- Filters are a **GET form** (query string): bookmarkable, back button works, no antiforgery needed (nothing changes).
- Error pages in **every environment** (the Docker demo runs as Development): stack traces only in the log; `Errors:ShowDeveloperPage` opts in for debugging.
- The navbar collapses below **992px** (`lg`) instead of 768px: 6 admin links + the user name don't fit in between.

### Defense notes
- **SB-19:** Controller → `AdminOverviewService` → `AdminOverviewRepository` (AsNoTracking, `Skip/Take`, `CountAsync` for the total). The search is
  `Contains` → SQL `LIKE` with a parameter, so the text can't inject SQL. The page number is clamped instead of validated, so a bad link never drops the filters.
- **SB-20:** `UseExceptionHandler("/Home/Error")` catches any unhandled exception, logs it and re-executes a friendly page; `UseStatusCodePagesWithReExecute`
  does the same for empty 404/403/400 responses, keeping the real status code. The user sees a request id that matches the log line, never the exception.
- **SB-20:** a 404 for another passenger's report is deliberate (not 403): it doesn't reveal that the id exists.
- **SB-21:** "Your action needed" uses the same helper (`LostReportStatusDisplay`) on the server and in the push payload, so the live update and a reload agree.

### Next / open issues
- Next SkyBook work (agreed order): **SH-18 + SH-12** (one shared PR: compose MARS line + persisted data-protection keys), then a **handover guide for Hassan**,
  then **SB-22** (screenshots + feature list) last.
- IC-1…IC-4 need Hassan's BagTrace work.

## 2026-11-22 · M4 Verification, payment, delivery (SB-14 … SB-18, SB-24, SB-23) · done
- **Branch:** `feature/skybook-m4` (one commit per task, then test fixes).
- **Changed:**
  - Entities + migrations: `VerificationRequest` (`AddVerificationRequests`, also widens `HistoryEntryKind` to 32), `DeliveryQuote` (`AddDeliveryQuotes`),
    `PaymentTransaction` + `LostBagReport.PaidAtUtc/DeliveryAddress` (`AddPaymentTransactions`), `DeliveryUpdate` + `Resolution/ResolutionNote/ClosedAtUtc`
    (`AddDeliveryUpdatesAndResolution`), `Notification` (`AddNotifications`). New timeline kinds: VerificationRequested/Answered, QuoteIssued, DeliveryUpdate.
  - Services: `VerificationService`, `DeliveryService`, `Payments/{PaymentService,FakePayGateway,CardNumber}`, `NotificationService`; `LostReportRules` gained
    answer/pay rules (`AnswerableQuestion`, `LatestQuote`, `WhyCannotPay`, `PaidStatuses`, `IsBeforePayment`); `StatusChangeResult` → `ReportMessageResult`
    (used by all 5 BagTrace handlers); `Helpers/{TextClean,Money,TimelineDisplay,DeliveryDisplay}`.
  - Repositories: `LostBagReportRepository` (report + its children, split query), `PaymentRepository`, `NotificationRepository`.
  - Messaging: handlers `VerificationRequested`, `DeliveryQuoteIssued`, `DeliveryStatusChanged`, `LostReportClosed` (+ shared `ReportMessageLog`);
    publishes `VerificationAnswered`, `DeliveryPaymentCompleted`.
  - Real-time: one push event `reportUpdated` (`PassengerAlert` → stored notification + push after commit); `passenger-live.js` now re-fetches the
    report fragment (`LostBags/Live/{id}`), the notifications list and the bell count after each push / reconnect, keeping typed input.
  - UI: `LostBags/{_ReportLive,_ReportVerification,_ReportDelivery}`, `FakePayController` + `Views/FakePay/{Checkout,Result}` + `_FakePayLayout`,
    `NotificationsController` + views, `NotificationBell` view component, `Validation/CardValidationAttributes.cs` + client adapters, `site.js` (submit once).
  - Config: `MultipleActiveResultSets` removed from `appsettings.Development.json` (SB-23); **SH-18** added to `SHARED.md` for the compose line.
- **How to test** (BagTrace stopped; publish to exchange `bagtrace.events` with properties `type`=class name, `message_id`=new GUID, JSON body):
  1. `docker compose up -d sqlserver rabbitmq` → `dotnet run --project src/SkyBook/SkyBook.Web`; log in as `passenger@skybook.local`; report SB100001 or SB100002 lost; keep its page open.
  2. `lostreport.status.changed` Received/Searching/PotentialMatch → `lostreport.verification.requested` `{"reportId":…,"verificationId":"<guid>","question":"…"}`
     → answer on the page → `VerificationAnswered` in `bagtrace.inbox`.
  3. Status Verified → `delivery.quote.issued` `{"reportId":…,"quoteId":"<guid>","amount":25.00,"currency":"EUR","estimatedDeliveryUtc":"…Z","expiresAtUtc":"…Z"}`
     → enter address → FakePay: `4000 0000 0000 0002` (declined, "Try another card") then `4242 4242 4242 4242` (any future MM/YY, any 3-digit CVC)
     → Paid + `DeliveryPaymentCompleted` in `bagtrace.inbox`.
  4. Status OutForDelivery + `delivery.status.changed` `{"reportId":…,"deliveryId":"<guid>","status":"Dispatched","courierName":"…"}` → Delivered
     → `lostreport.closed` `{"reportId":…,"resolution":"Delivered"}` → read-only. Bell counts up live; Notifications page: open / mark read / mark all.

### Verification (milestone test, 2026-11-21/22; local run, then the rebuilt Docker container; BagTrace stopped)
| Task | Criterion | How verified | Result |
|---|---|---|---|
| SB-14 | Question shows live | `VerificationRequested` published with the page open (no-reload marker kept) → question card + toast + timeline row | ✅ |
| SB-14 | Answer once, validated, published | Empty answer → client error, no POST; 1-char POST → "between 2 and 500"; real answer → "Answer sent"; `VerificationAnswered` (ReportId, VerificationId, Answer) read from `bagtrace.inbox` | ✅ |
| SB-14 | Answering twice / an old question refused | Re-POST round 1 → "You have already answered this question."; POST a late, older question → "replaced by a newer one" (both visible after a fix) | ✅ |
| SB-14 | Several rounds | Rejected answer → Searching → new VerificationId shown; out-of-order older question stored but not answerable | ✅ |
| SB-15 | Quote with amount/ETA/expiry + address form | Quote card live; address/phone invalid → client errors and server errors (`between 10 and 300`, `between 6 and 20`) | ✅ |
| SB-15 | Only the latest unexpired quote payable | Already-expired quote → reason shown, no form; direct POST → refused | ✅ |
| SB-15 | Pickup instead of quote | Verified → ReadyForPickup → pickup card (LHR desk, ID + tag); Closed(PickedUp) | ✅ |
| SB-16 | Hosted checkout, amount from the quote | Extra `DeliveryForm.Amount=1.00` posted → checkout still 25.00 EUR | ✅ |
| SB-16 | Test cards + Luhn/expiry/CVC (client + server) | Bad Luhn / 01/20 / 2-digit CVC → 3 client errors; same POSTed → 3 server errors, number + CVC blanked in the response; 0002 → "declined", retry creates a new `FP_` tx; 4242 → success | ✅ |
| SB-16 | No card data stored or logged | DB search (outbox, history, payments) and app + container logs for the test numbers → 0 hits; table has only `CardLast4`/`CardBrand` | ✅ |
| SB-16 | Idempotent | Resubmitting a Failed tx → stays Failed ("not processed again"); 3 parallel success POSTs → 1 Succeeded, 1 Paid history row, 1 `DeliveryPaymentCompleted`, 2 "lost a race" warnings | ✅ |
| SB-16 | Quote expires during checkout | 40 s quote, card submitted after 45 s → "This quote expired…", tx Failed, no retry offered | ✅ |
| SB-16 | Paid in one save + message | Report Paid + `PaidAtUtc` + history + outbox row; payload (QuoteId, `FP_…`, 25.00 EUR, address, phone) read from `bagtrace.inbox` | ✅ |
| SB-16 | Paid stays paid | Late `AwaitingPayment` / `Searching` after payment → ignored with a warning, no notification | ✅ |
| SB-17 | Delivery progress on the timeline, live | Dispatched (courier, note) and Delivered → delivery card + timeline + toast | ✅ |
| SB-17 | Closed → resolution, read-only | `LostReportClosed(Delivered)` → resolution card, 0 forms on the page; second close → "already recorded"; late question/status → ignored | ✅ |
| SB-18 | Notification per applied message, bell live | Bell counted 1→33 live; notifications page list updated live; ignored messages created none | ✅ |
| SB-18 | Mark read / open / mark all | 33→32 (mark read), open → report + 31, mark all → "Marked 31…", badge hidden | ✅ |
| SB-18 | Only my notifications | Second passenger: bell 0, empty page; `MarkRead/32` → 404; push for Lina's report → 0 toasts (log: pushed to Lina's id only) | ✅ |
| SB-24 | Edit/Cancel reappear live | Verified (Edit gone) → Searching → Edit + Cancel back without reload; typed answer survived a push | ✅ |
| SB-23 | MARS not needed | Whole test without MARS: no "open DataReader" errors | ✅ |
| All | Handler robustness | Unknown ReportId → "unknown report", Consumed; duplicate `message_id` → Duplicate (1 history row); bad JSON → `skybook.inbox.dlq`; quote amount 0 → "invalid payload" | ✅ |
| All | Ownership | Second passenger: Details/Live/Edit, FakePay Checkout/Result/Retry, Answer, PayDelivery, card POST → all 404 | ✅ |
| All | 375px | Report (open + closed), FakePay checkout/result, notifications, lost bags: `scrollWidth == 375`; phone menu bell (after fix) | ✅ |
| All | Docker | `docker compose up --build -d skybook sqlserver rabbitmq` → `/health` Healthy, login, report page, bell 2→3 + toast + timeline live | ✅ |

**Not verified (and why):**
- **Real BagTrace publishers / IC-2 and IC-3**: BT-11…BT-14 don't exist yet; all BagTrace messages were published by hand through the RabbitMQ management HTTP API.
- `skybook.inbox.dlq` holds 2 poison messages from the invalid-JSON tests (M3 + M4), safe to purge.
- **BagTrace's queue:** on 2026-11-22 the whole compose stack restarted by itself (Docker restart), including the old BagTrace image, which has only a Ping handler.
  It dead-lettered the **19 SkyBook messages waiting in `bagtrace.inbox`** (M3 + M4 tests) into `bagtrace.inbox.dlq`. I stopped the BagTrace container. Nothing is lost:
  Hassan can move them back (RabbitMQ UI → `bagtrace.inbox.dlq` → Move messages) once BT-07…BT-14 handle them, or reset with `docker compose down -v`.
- A throwaway passenger `m4-owner-test@skybook.test` was registered for the ownership test (random password, not recorded; delete or ignore it).

**Bugs found and fixed during the test:** (1) a rule refusal on answer/pay (already answered, quote expired…) wasn't visible because the form it belonged to
was hidden → now a page message (PRG); (2) question/quote cards were below the details card (far down on a phone) → moved to the top; (3) a closed report
logged "already paid" instead of "already Closed" → checks reordered; (4) the bell badge floated at the far right in the phone menu → positioned on the icon;
(5) a closed report still said "Answer sent, the team will review it" → hidden on final reports.

### Decisions (the open questions of M4)
- **Who moves the status:** only `LostReportStatusChanged`, plus SkyBook's own `Paid` (payment is SkyBook's fact) and `LostReportClosed` → Closed. Questions,
  quotes and delivery updates only add data. So BagTrace and SkyBook always show the same status (needed for IC-3), and the M3 stale rule stays one rule.
  The question form is driven by "is there an unanswered newest question", the pay form by `WhyCannotPay`, not by the status alone.
- **"Latest" = newest BagTrace `OccurredAtUtc`** (capped to now) for questions, quotes and delivery updates: a late older message is stored but never wins.
- **Paid stays paid:** after `PaidAtUtc` is set, a status from before Paid is ignored (NotAllowed).
- **Payable statuses:** Verified or AwaitingPayment (works even if BagTrace sends the quote before AwaitingPayment). A quote without `ExpiresAtUtc` is valid until replaced.
- **Quote sanity:** amount > 0, ≤ 1000, 2 decimals, 3-letter currency (uppercased); otherwise ignored (no retry could fix it).
- **Delivery updates on a Closed report are still recorded** (they can arrive after the close via a retry), never on Cancelled/Rejected.
- **Closing has no stale check** (it's the last word) and moves `LastBagTraceStatusAtUtc` forward.
- **Answer:** 2–500 chars, only while the report is open. **Address:** 10–300 chars; phone same rule as the report.
- **Retry after decline** creates a NEW transaction (a Failed one is final); pressing Pay twice reuses the open Pending one.
- **Rule refusals redirect** to the report with a message; field errors re-render the form (server-side validation messages next to the field).
- **SB-23:** MARS removed (nothing reads two result sets at once; it disabled savepoints). Compose change is SH-18 (shared file).

### Defense notes
- **SB-14 (verification)**
  - Each question is its own row keyed by BagTrace's VerificationId (unique index), so several rounds are kept and a re-sent question is stored once.
  - "Answerable" = newest question by BagTrace's time AND unanswered AND report open (`LostReportRules.AnswerableQuestion`); the page and the service use the same rule, and the service re-checks on POST.
  - Answer + timeline row + `VerificationAnswered` outbox row = one SaveChanges (transactional outbox); touching the report bumps its RowVersion, so two tabs can't both answer.
- **SB-15 (quote)**
  - The quote is validated when it arrives (amount, currency) so a bad price never reaches the payment page; an invalid one is logged and acked, not retried.
  - Payable only for the latest quote, unexpired, in Verified/AwaitingPayment, not already paid; one function (`WhyCannotPay`) gives the reason everywhere.
- **SB-16 (FakePay, the one to know well)**
  - Flow: the report page posts only the address → SkyBook creates a **Pending `PaymentTransaction` with the amount copied from the quote** → redirect to the
    FakePay-branded checkout → card POST → result page (Post/Redirect/Get) → back to the report. The browser never sends a price, so it can't change it.
  - **Card data is never stored:** the number and CVC live only in the request, are passed to `FakePayGateway.Charge` and dropped; we keep last 4 + brand.
    They're not logged, and on a validation error they're blanked before the page is re-rendered. Why: storing card data would put us under PCI-DSS; real
    gateways tokenize so the merchant never holds it.
  - **Idempotency in 3 layers:** (1) only a Pending transaction is ever charged (refresh/double click → shows the existing result); (2) RowVersion on the
    transaction and the report: two simultaneous submits → the second SaveChanges fails, nothing saved; (3) filtered unique index "one Succeeded payment per
    report" in the DB. Tested: 3 parallel submits → 1 payment, 1 message. In a real gateway our `FP_` id would be the idempotency key sent to the provider.
  - On success, transaction Succeeded + report Paid + history + `DeliveryPaymentCompleted` are **one SaveChanges**; a decline saves a Failed transaction and "Try another card" starts a new one.
- **SB-17 (delivery + close)**
  - Delivery updates are a list; the current one is the newest by BagTrace time, so order of arrival doesn't matter.
  - `LostReportClosed` sets Closed + resolution; Closed is a final status, so every rule (edit, cancel, answer, pay) now says no and the page shows no forms.
- **SB-18 + live updates (how a change reaches the browser only after commit)**
  - Handler runs inside the inbox consumer's transaction → service changes data → `NotificationService.Notify` adds the Notification row (same transaction)
    and queues the push in the scoped `AfterCommitInterceptor` → library saves + commits → interceptor sends `reportUpdated` to group `user:{id}` → the browser
    re-fetches the bell count and the page fragment from the server. On rollback the queued push is dropped, so the browser never sees uncommitted data.
  - The bell number comes from a DB query, not from the push, so it can't drift; after a reconnect the page catches up the same way.
- **Handlers robust to out-of-order / bad messages**
  - Duplicates: the library's inbox (MessageId) acks without re-running. Same question/quote under a new MessageId: unique VerificationId/QuoteId check.
  - Unknown report, final report, stale, "would go back before Paid", invalid payload → `ReportMessageResult` outcome, logged as "Ignored …", **acked** (a retry
    can't fix them). Only real failures (DB down, concurrency) throw → retry → DLQ.
  - Stale rule: only BagTrace timestamps are compared with each other; future timestamps are capped to now.
- **SB-24**
  - The page doesn't decide anything itself: after a push it asks the server for the HTML fragment, so the same Razor + rules render a live update and a reload.
    Typed text is kept by re-filling forms whose action + hidden ids didn't change.
- **SB-23**
  - MARS lets one connection read several result sets at once; we never do (everything is `ToListAsync`, no lazy loading), and MARS disables savepoints in explicit transactions.

### Next / open issues
- **For Hassan (IC-2 / IC-3), what BT-11…BT-14 must send** (to `bagtrace.events`, `type` = class name, unique `MessageId`, `OccurredAtUtc` from BagTrace's clock):
  - Verification: `VerificationRequested { ReportId, VerificationId (new per round), Question ≤ 500 }` + preferably `LostReportStatusChanged(AwaitingVerification)`.
    SkyBook replies `VerificationAnswered { ReportId, VerificationId, Answer }`. Then `Verified`, or e.g. `Searching` to reject (and a new VerificationId later).
  - Payment: `LostReportStatusChanged(Verified)` → `DeliveryQuoteIssued { ReportId, QuoteId, Amount (0 < x ≤ 1000, 2 decimals), Currency (3 letters),
    EstimatedDeliveryUtc, ExpiresAtUtc? }` → `AwaitingPayment`. SkyBook replies `DeliveryPaymentCompleted { ReportId, QuoteId, TransactionId "FP_…", Amount, Currency, DeliveryAddress, ContactPhone }`
    and shows Paid itself. A new quote (new QuoteId) replaces an expired one.
  - Delivery: `OutForDelivery` + `DeliveryStatusChanged { ReportId, DeliveryId, Status Scheduled|Dispatched|Delivered|Failed, CourierName?, Note? }` → `Delivered`
    → `LostReportClosed { ReportId, Resolution Delivered|PickedUp|Unrecoverable, Note? }`. Pickup: `Verified → ReadyForPickup → LostReportClosed(PickedUp)`.
  - Don't send a status from before Paid after the payment (ignored), or anything after Cancelled (ignored).
- Merge order: this PR is SkyBook-only; **SH-18** (compose MARS line) needs a `shared/*` PR reviewed by Hassan.
- 19 messages in `bagtrace.inbox.dlq` (see above) — tell Hassan.
- Next SkyBook tasks: SB-19 (admin overview), SB-20, SB-21 (M5).

## 2026-11-21 · M3 Lost-bag workflow (SB-08 … SB-13, + SH-10) · done
- **Branch:** `feature/skybook-m3` (SH-10 is also on its own `shared/sh-10-lostbagreportcancelled` branch / PR #3, merged into this one).
- **Changed:**
  - Domain + data: `Models/Entities/{LostBagReport,ReportStatusHistory}.cs`, `Data/Configurations/{LostBagReport,ReportStatusHistory}Configuration.cs`,
    migrations `AddLostBagReports` + `AddHistoryEntryKind`, `Data/AfterCommitInterceptor.cs` (SB-13).
  - Layers: `Repositories/LostBagReportRepository`, `Services/LostBagReportService`, `Services/LostReportRules.cs` (pure status rules),
    `Services/StatusChangeResult.cs`, `Services/Realtime/PassengerNotifier.cs`, `ServiceResult.NotFound()` (→ 404).
  - Messaging: `Messaging/Handlers/LostReportStatusChangedHandler.cs`; publishes `LostBagReported`, `LostBagReportUpdated`, `LostBagReportCancelled`.
  - Real-time: `Hubs/PassengerHub.cs` (mapped at `/hubs/passenger`), `wwwroot/js/passenger-live.js`, toast container + SignalR 8.0.7 (cdnjs, SRI) in `_Layout` for passengers.
  - UI: `LostBagsController` (replaces the M2 placeholder), views `LostBags/{Index,ChooseBag,Create,Edit,Details,_BagDetailsFields,_BagInfo,_ReportStatusBadge}`,
    `Helpers/LostReportStatusDisplay.cs` (label/badge/icon/hint), "Report this bag lost" link per bag on the trip page, timeline CSS.
  - `.claude/launch.json` committed (preview config for the SkyBook dev server).
- **How to test:**
  1. `docker compose up -d sqlserver rabbitmq` (keep BagTrace **stopped**: it has no handlers for these messages yet) → `dotnet run --project src/SkyBook/SkyBook.Web`.
  2. Log in as `passenger@skybook.local` → Lost Bags → Report a lost bag → SB100001 → send. RabbitMQ UI → Queues → `bagtrace.inbox` → Get messages:
     `LostBagReported`. Edit → `LostBagReportUpdated`. Report SB100002 then Cancel (with a reason) → `LostBagReportCancelled`.
  3. Keep the SB100001 report page open. RabbitMQ UI → Exchanges → `bagtrace.events` → Publish message: routing key `lostreport.status.changed`,
     properties `type=LostReportStatusChanged`, `message_id=<new GUID>`, payload
     `{"reportId":"<id from the URL>","newStatus":"Searching","note":"Checking LHR","changedBy":"Sam","occurredAtUtc":"<now, UTC ISO>"}`.
     → toast + badge + hint + timeline update without reload. Publish `Verified` → Edit disappears; `Paid` → Cancel disappears.
  4. Same `message_id` again → Diagnostics shows `Duplicate`. Unknown `reportId` → warning in the log, Consumed. Payload `{bad json` → `skybook.inbox.dlq`.
     An `occurredAtUtc` older than the last applied change → "Ignored stale" warning, no change.
  5. A new passenger needs a **departed** flight with a bag: admin creates a flight, passenger books + checks in a bag, then move the flight's
     departure into the past (admin Edit, or SQL). Ownership: `/LostBags/Details/<another user's report id>` → 404.

### Verification (milestone test, 2026-11-21, local run + Docker; BagTrace stopped)
| Task | Criterion | How verified | Result |
|---|---|---|---|
| SB-08 | Entities + migration, status = `LostReportStatus` | Migrations applied on startup (`__EFMigrationsHistory`); statuses stored as strings; reports/history visible in UI | ✅ |
| SB-08 | One open report per bag (DB safety net) | Filtered unique index in migration; 3 parallel POSTs for SB100002 → exactly 1 report, 2 friendly errors | ✅ |
| SB-09 | Pick one of my checked bags, form with description/brand/last seen/contact | Choose-bag page (SB100001/2), pre-filled form (type, colour, description, profile phone); trip-page link | ✅ |
| SB-09 | Bag must have departed | New passenger's bag before departure: "You can report a bag lost once its flight has departed"; no trip-page link | ✅ |
| SB-09 | Client + server validation | Short description / bad phone / 52-char brand → client errors, no POST; same data POSTed directly → server errors; colour "Plaid" → "Choose a colour from the list"; POST without antiforgery token → 400 | ✅ |
| SB-09 | One open report per bag | Chooser shows the reason; direct GET and direct POST refused with the same message | ✅ |
| SB-09 | `LostBagReported` published | Payload read from `bagtrace.inbox` (ReportId, tag, passenger, flight, `Z` dates, enums as strings); Diagnostics: Published | ✅ |
| SB-09 | Edit before Verified → `LostBagReportUpdated` | Edit in UI (Submitted and Potential match); payload read from `bagtrace.inbox`; "Details updated" timeline entry | ✅ |
| SB-09 | Edit refused from Verified | After `Verified`: Edit button removed live; GET `/Edit` → redirect + message; direct POST → "Staff have already verified your bag…" | ✅ |
| SB-10 | Cancel before Paid → Cancelled + `LostBagReportCancelled` | Cancelled SB100002 with reason in UI; payload (ReportId, Reason) read from `bagtrace.inbox`; bag can be reported again | ✅ |
| SB-10 | Cancel refused after Paid | After `Paid`: Cancel removed live + lock note; direct POST → "Delivery has already been paid for…" | ✅ |
| SB-11 | Lost Bags list + detail with timeline, badge, next-step hint | List (2 reports, newest first, empty state seen earlier); detail page with 8-entry timeline; hint changes per status | ✅ |
| SB-11 | Only my reports | Second passenger: list shows only their report; Details/Edit/Cancel/Create with the other user's ids → 404 | ✅ |
| SB-11 | Responsive | 375px: list, chooser, create, edit, details, trip page; `scrollWidth == 375` (no horizontal scroll) | ✅ |
| SB-12 | Updates status + history | `Received`, `Searching`, `Verified`, `AwaitingPayment`, `Paid`, `OutForDelivery`, `Delivered` published by hand → status + rows | ✅ |
| SB-12 | Unknown ReportId doesn't loop | Random ReportId → `[WRN] Ignored status change … for unknown report`, Diagnostics `Consumed`, DLQ unchanged | ✅ |
| SB-12 | Duplicate MessageId | Same `message_id` twice → Diagnostics `Duplicate`, page unchanged | ✅ |
| SB-12 | Invalid JSON | `{"reportId": "oops", …` → Diagnostics `DeadLettered`, message in `skybook.inbox.dlq` | ✅ |
| SB-12 | Stale / out-of-order | `Searching` (now) then `Rejected` with `occurredAtUtc` 5 min older → "Ignored stale", status stays Searching | ✅ |
| SB-12 | Final report | Status change for the cancelled report → "it is already Cancelled", ignored | ✅ |
| SB-13 | Toast + timeline + badge without reload | Report page open: marker variable survived 7 pushes (no reload); toast, badge, hint, new timeline entry; list page badge updates live | ✅ |
| SB-13 | Only the owner receives it | Second passenger's page open: push for Lina's report → 0 toasts (log: pushed to Lina's user id); push for own report → 1 toast | ✅ |
| SB-13 | Hub protected | Admin: `POST /hubs/passenger/negotiate` → 403; no SignalR script on admin pages | ✅ |
| SB-13 | Staff text can't inject HTML | Note `Searching CDG storage <b>now</b>` shows literally in toast and timeline (built with `textContent`) | ✅ |
| All | Admin role | Admin → `/LostBags` = AccessDenied; Diagnostics lists Published/Consumed/Duplicate/DeadLettered rows | ✅ |
| All | `docker compose up --build -d skybook sqlserver rabbitmq` | `/health` Healthy (db + rabbitmq), demo passenger login, report page renders, SignalR negotiate 200, live `Delivered` push in the container | ✅ |

**Not verified (and why):**
- **Real BagTrace consumers / IC-1**: BagTrace has no handlers for `LostBagReported`/`Updated`/`Cancelled` (BT-06…BT-09 not done), so BagTrace stayed stopped and
  the 7 messages from this test (3× `LostBagReported`, 2× `LostBagReportUpdated`, 1× `LostBagReportCancelled`, 1× `BagCheckedIn`) are **waiting in `bagtrace.inbox`**.
  If BagTrace is started before BT-07, it will dead-letter them (unknown type). `LostReportStatusChanged` was published by hand, not by BagTrace.
- **After-commit rollback path** (handler throws → queued push dropped): verified by code review and by the log order on success
  (applied → pushed → consumed/ack), not by forcing a DB failure at runtime.
- Status changes were published through the RabbitMQ **management HTTP API** (the same endpoint as the UI's *Publish message* form), not by clicking the UI.
- The new passenger's flight was moved into the past with SQL (test setup only; an admin can do the same through Flights → Edit).

**Bugs found and fixed during the test:** (1) a "details updated" timeline entry showed the status label ("Submitted") twice → new
`HistoryEntryKind` column (migration `AddHistoryEntryKind`), shown as "Details updated"; (2) the choose-bag page said "Departed" for future flights → "Departs".

### Defense notes
- **SB-08**
  - `LostBagReport.Id` is a Guid generated by SkyBook and is the `ReportId` in every message in both directions: the two apps name the same case
    without sharing a database (same idea as `CheckedBag.Id` = `BagId`).
  - "One open report per bag" is enforced twice: the service checks first (friendly message), and a **filtered unique index**
    (`Status` not Closed/Rejected/Cancelled) stops a race (double click, two tabs). A cancelled report doesn't block a new one.
  - `ReportStatusHistory` is append-only (an audit trail). The timeline is just a query on it, so it never disagrees with what happened.
  - `RowVersion` = optimistic concurrency: if a status message and a passenger edit hit the same report at once, the second save fails instead
    of silently overwriting (passenger gets "please try again"; the handler throws and the library retries).
- **SB-09 / SB-10 (status rules)**
  - All rules live in `LostReportRules` (pure, explicit sets): **edit** while Submitted/Received/Searching/PotentialMatch/AwaitingVerification
    (before staff verify ownership, the description is still useful for matching); **cancel** additionally at Verified/AwaitingPayment (anything
    before Paid: after payment the courier is involved); **final** = Closed/Rejected/Cancelled. Explicit sets, not `status < Verified`, because the
    enum order has side exits (ReadyForPickup comes after Paid but isn't paid).
  - The page uses the same rules to hide buttons, but the service re-checks on every POST, because the status can change between page load
    and click (tested by POSTing directly after Verified/Paid).
  - Each action = business change + history row + outbox message in **one SaveChanges** (transactional outbox), so BagTrace can never get
    a message for a change that wasn't saved, or miss one that was.
  - Ownership: every method takes the user id and filters on it. Another user's report or bag id → `ServiceResult.NotFound()` → **404, not 403**,
    so you can't even learn that the id exists.
- **SB-11**
  - `LostReportStatusDisplay` (label, badge colour, icon, next-step hint) is used by both the Razor views and the SignalR payload, so a live update
    looks exactly like a reload.
  - Newest entry first, because "what's the latest news?" is the passenger's question; live entries are prepended the same way.
- **SB-12 (idempotent and robust consumer)**
  - Duplicates are handled by the library's inbox (`InboxMessages` row in the same transaction as the handler's changes), so a redelivered
    message is acked without running the handler again.
  - The handler only **throws for failures a retry can fix** (DB down, concurrency conflict). Unknown report, final report, stale message and a
    forbidden status (`Submitted`) complete normally with a warning: retrying them 3× and dead-lettering would only add noise.
  - Out-of-order rule: RabbitMQ keeps order within a queue, but retries come back ~10 s later, so an older change can arrive after a newer one.
    We store BagTrace's `OccurredAtUtc` of the last applied change and drop anything older. We compare **only BagTrace timestamps with each other**,
    so clock differences between the two apps can't cause false "stale" results. Future timestamps are capped to "now".
  - No transition table on SkyBook's side: BagTrace owns the workflow (e.g. PotentialMatch → Searching when a match is wrong is legitimate);
    SkyBook only protects its own invariants (final stays final, Submitted is ours, no going back in time).
- **SB-13 (SignalR flow)**
  - Flow: BagTrace message → inbox consumer opens a transaction → handler updates the report and **queues** a push (`IPassengerNotifier`) →
    library saves + commits → EF raises `TransactionCommitted` → our scoped `AfterCommitInterceptor` sends the queued push through
    `IHubContext<PassengerHub>` to group `user:{ownerId}` → `passenger-live.js` shows a toast and updates badge/hint/timeline/buttons.
  - **Why after commit:** pushing inside the handler could show a status that is then rolled back (handler fails → retry), or show it twice.
    The interceptor drops queued pushes on rollback. Trade-off (accepted): the push itself is best-effort; if it fails or no tab is open,
    the database is still right and the page shows it on the next load.
  - **Groups:** in `OnConnectedAsync` the connection joins `user:{Context.UserIdentifier}`, i.e. the NameIdentifier claim from the auth cookie.
    The browser never says which group it wants, so a passenger can't subscribe to someone else's updates. The hub is `[Authorize(Roles="Passenger")]`
    and has no client-callable methods (server → browser only).
  - Client: SignalR JS 8.0.7 from cdnjs pinned with an SRI hash (the browser refuses a modified file), `withAutomaticReconnect()`, and DOM built with
    `textContent` so a staff note can't inject HTML.

### Design decisions
- A bag can be reported only **after its flight has departed** (before that it's still at check-in).
- The contact phone is captured at report time and isn't editable afterwards (`LostBagReportUpdated` has no phone field).
- Editing with no actual change saves nothing and publishes nothing (no empty update for BagTrace).
- SH-10 added `LostBagReportCancelled` (D-012).

### Next / open issues
- **IC-1 becomes runnable once Hassan finishes BT-06 … BT-09** (BagTrace consumers for `BagCheckedIn`, `LostBagReported`/`Updated`/`Cancelled`,
  and publishing `LostReportStatusChanged`). Merge **PR #3 (SH-10) first**, then this M3 PR.
- Tell Hassan: 7 messages from this test are waiting in `bagtrace.inbox`, plus the 6 older `BagCheckedIn` in `bagtrace.inbox.dlq` (from M2).
  Either let BT-07 consume them or reset with `docker compose down -v`. `skybook.inbox.dlq` holds 1 poison message from the invalid-JSON test (safe to purge).
- New task **SB-24**: the live update removes Edit/Cancel but doesn't re-add them if BagTrace moves a report back to an editable status (a reload does).
- **SB-23** (MARS savepoint warning) still open: the warning shows on every consumed message.
- Next SkyBook task: **SB-14** (verification question/answer).

## 2026-11-21 · M2 Core CRUD (SB-01 … SB-07, + SH-11) · done
- **Branch:** `feature/skybook-m2` (SH-11 also on its own `shared/sh-11-demo-data` branch/PR, merged into this one).
- **Changed:**
  - Domain + data: `Models/Entities/{Flight,Booking,BookingStatus,CheckedBag}.cs`, `Data/Configurations/*` (Fluent config,
    `UtcDateTimeConverter`), `Data/IUnitOfWork.cs`, migration `AddFlightsAndBookings`, `Data/Seed/DemoDataSeeder.cs`, `DbInitializer`.
  - Layers: `Repositories/{Flight,Booking}Repository`, `Services/{Flight,Booking}Service`, `Services/BookingRules.cs`, `ServiceResult`.
  - Identity: `Areas/Identity/Pages/Account/Register` + `Manage/Index` (FullName + phone), `Services/Identity/AppClaimsPrincipalFactory`.
  - UI: new `_Layout` (brand, role-aware nav, footer), landing page, `SearchController`, `TripsController` (My Trips, details,
    book, cancel, bag check-in), `FlightsController` (admin CRUD), placeholder `LostBagsController`.
  - Validation: `Validation/{DateAfter,NotEqualTo}Attribute.cs` + `wwwroot/js/validation-adapters.js`.
  - Config: `Seed:DemoPassengerEmail/Password` (local test values in `appsettings.Development.json`).
- **How to test:**
  1. `docker compose up -d sqlserver rabbitmq` → `dotnet run --project src/SkyBook/SkyBook.Web` (seed runs on startup).
  2. Anonymous: search `/Search?Origin=BEY` (SB109 has only 4 seats). Register a new account → navbar shows your name, nav shows My Trips/Lost Bags.
  3. Book a flight → trip page → check in 1–3 bags → tag `SB` + 6 digits; try a 4th → refused; Cancel is now hidden (bags).
  4. Log in as `admin@skybook.local` → Flights (create/edit/delete, try invalid input) → Diagnostics shows `BagCheckedIn` Published.
  5. RabbitMQ UI → Queues → `bagtrace.inbox` (stop BagTrace first) shows the `BagCheckedIn` messages.
  6. Demo passenger: `passenger@skybook.local` (password in `appsettings.Development.json`) → My Trips → `SKB-DEMO01` with tags SB100001/2.

### Verification (milestone test, 2026-11-21, local run + Docker)
| Task | Criterion | How verified | Result |
|---|---|---|---|
| SB-01 | Entities + enums in `Models/Entities` | Code review | ✅ |
| SB-01 | Fluent config: lengths, unique TagNumber, unique number+departure | Migration file (unique + filtered indexes, check constraints); duplicate create rejected in UI | ✅ |
| SB-01 | Repos + services registered in DI | App runs; all pages resolve services | ✅ |
| SB-01 | `AddFlightsAndBookings` applies cleanly | `dotnet ef database update` + app startup + fresh container start | ✅ |
| SB-02 | Register page with FullName + Phone required | Invalid submit: client errors, **no POST sent** (network log); valid submit creates account | ✅ |
| SB-02 | New users get `Passenger` automatically | SQL: AspNetUserRoles shows both new accounts as Passenger | ✅ |
| SB-02 | Navbar shows FullName | Navbar after register; Manage → change name → navbar updates immediately | ✅ |
| SB-03 | Branded navbar/footer, landing search form | Screenshots desktop + 375px | ✅ |
| SB-03 | Role-aware nav | Anonymous: Search only · Passenger: My Trips, Lost Bags · Admin: Flights, Diagnostics; Passenger → `/Flights`, `/Diagnostics` = AccessDenied | ✅ |
| SB-03 | Responsive at phone width | 375px: landing, nav (hamburger), search, My Trips, trip details, admin Flights/Edit; no page-level horizontal scroll | ✅ (after fix) |
| SB-04 | Admin-only CRUD | List/create/edit/delete in the UI as admin; passenger gets AccessDenied | ✅ |
| SB-04 | Client validation (arrival > departure, capacity > 0, IATA, origin ≠ destination, flight no.) | jQuery Validate error list in the browser shows all 4 custom/regex/range errors | ✅ |
| SB-04 | Server validation | Same invalid POST sent with client validation bypassed → same 4 errors; POST without antiforgery token → 400 | ✅ |
| SB-04 | Can't delete a flight with bookings | Delete SB109 → "can't be deleted because it has bookings"; delete empty SB201 → deleted | ✅ |
| SB-05 | Search by route/date with seats left | `Origin=BEY` → 4 flights; `BEY→FRA` + date → 1; invalid codes → field errors | ✅ |
| SB-05 | Capacity enforced | SB109 filled → "Full", Book disabled; direct POST → "Sorry, flight SB109 is full." | ✅ |
| SB-05 | No double booking | Search shows "Booked"; direct POST → "You already have a booking on flight SB109." | ✅ |
| SB-05 | My Trips lists only my bookings | My Trips (upcoming/past split); other user's booking id → 404 | ✅ |
| SB-05 | Cancel before departure | Cancel → Cancelled; cancel again / flown flight / booking with bags → friendly refusal; re-book after cancel works | ✅ |
| SB-06 | Add 1–3 bags (type, colour, weight, description) | 3 bags added (UI + POST); 4th → "at most 3 bags"; weight 50 / colour "Plaid" → errors (client + server) | ✅ |
| SB-06 | Unique tag `SB` + 6 digits | Tags SB251346, SB954712, SB984452; unique index in DB | ✅ |
| SB-06 | `BagCheckedIn` via outbox, Published on Diagnostics | Diagnostics: Published `bag.checkedin`; MessageLogs = 5 Published; payload inspected in `bagtrace.inbox` (UTC `Z` dates) | ✅ |
| SB-07 | ~10 flights, demo passenger, booking, bag per `docs/demo-data.md` | Seed log + login as demo passenger → SKB-DEMO01 on SB101 with SB100001/SB100002 | ✅ |
| SB-07 | Development only, idempotent | Seeder gated by `IsDevelopment()`; restart → still 10 flights, 2 seed bags, 1 demo booking, 2 outbox rows | ✅ |
| All | `docker compose up --build -d` smoke test | `/health` Healthy (db + rabbitmq), landing/search 200, demo passenger login → trip page | ✅ |

**Not verified:** BagTrace consuming `BagCheckedIn` (BT-06 isn't built yet). The current BagTrace container dead-lettered the 5 messages
("No handler registered"), which is the expected poison-message behavior.

**Bugs found and fixed during the test:** (1) a rule error on bag check-in was invisible when the form was hidden (summary moved
outside the form); (2) the HTML `min` attribute overrode the `[Range]` message; (3) the admin flights table widened the page at 375px.

### Defense notes
- **SB-01**
  - Layers: Controller → Service (rules) → Repository (EF queries) → DbContext. `IUnitOfWork.SaveChangesAsync` commits the business
    rows and the outbox rows together, so services never touch the DbContext directly.
  - Business rules are enforced twice: in the service (friendly message) and in the DB (unique/filtered indexes, check constraints)
    as a safety net against races. The filtered index `[Status]='Confirmed'` lets a passenger re-book after cancelling.
  - `CheckedBag.Id` is a Guid we generate, and it's the same value as `BagCheckedIn.BagId`, so both apps can name the same bag without sharing a DB.
  - A value converter marks DateTimes read from SQL as UTC, so messages serialize with `Z`.
- **SB-02**
  - Identity UI pages are overridden by putting a page at the same path in `Areas/Identity`. Register adds the `Passenger` role, so admins only come from the seeder.
  - FullName lives in the auth cookie as a claim (custom `UserClaimsPrincipalFactory`), so there's no DB query per page.
    After a profile edit, `RefreshSignInAsync` re-issues the cookie.
- **SB-03**
  - Role-aware nav is only cosmetic. Real protection is `[Authorize(Roles=…)]` on the controllers (passenger → `/Flights` = AccessDenied).
  - The search uses GET, so results can be bookmarked. One partial (`_FlightSearchForm`) is reused on the landing and search pages.
- **SB-04**
  - Custom validation attributes implement `IClientModelValidator`: the server emits `data-val-*` attributes, and a small JS adapter
    registers the same rule with jQuery Validate. One rule, two enforcement points.
  - Client validation is for UX and is bypassable; the server re-checks everything (verified by POSTing invalid data directly). POSTs require the antiforgery token.
  - Delete is refused when bookings exist (history must be kept); the FK is also `Restrict`.
- **SB-05**
  - Capacity check + insert run in a **SERIALIZABLE** transaction: SQL Server's range locks stop two passengers from both taking
    the last seat. The loser gets a friendly "try again" (deadlock 1205 / unique index caught).
  - Ownership: every service method takes `userId` and the query filters on it, so another user's booking id gives a 404, not a 403 leak.
  - `BookingRules` is pure, shared by the page (which buttons to show) and the service (enforcement), so they can't disagree.
- **SB-06**
  - Transactional outbox: `outbox.Add(BagCheckedIn)` + `SaveChanges` stores the bag and the message atomically; the background
    publisher sends it with confirms. If RabbitMQ is down, the message simply waits.
  - Colours come from a fixed list because BagTrace's matching compares them: free text would break matching.
  - Tags are random (not guessable), with uniqueness checked plus a unique index; 100000–199999 is reserved for seed data.
- **SB-07**
  - The seeder is idempotent by business key (flight number, email, booking ref, tag), not by "is the table empty", so partial seeds heal themselves.
  - Seeded bags publish `BagCheckedIn` like real check-ins: each app owns only its DB, and BagTrace learns about the demo bags through the real message flow.

### Design decisions (for the next SH PR / DECISIONS.md)
- Times are entered, stored and shown in **UTC** (labelled in the UI), matching the contract's `DepartureUtc`.
- A booking **can't be cancelled once bags are checked in**, so BagTrace's manifest never contains bags of cancelled trips
  (there is no "bag removed" message in the contract).
- Seats are auto-assigned (first free seat, rows of A–F); no seat picker.
- SH-11 (demo data) became D-011 in `docs/DECISIONS.md`.

### Next / open issues
- **IC-1 is not runnable yet** (needs SB-09/11/12/13 + BT-06…09). Next SkyBook task: **SB-08**.
- The 5 `BagCheckedIn` messages from this test (incl. the seeded SB100001/2) are in `bagtrace.inbox.dlq`, because BagTrace has no handler yet.
  Once BT-06 is done, move them back to `bagtrace.inbox` (RabbitMQ UI → `bagtrace.inbox.dlq` → *Move messages*), or reset the volumes
  (`docker compose down -v`) so the seeder republishes. Tell Hassan.
- New task **SB-23**: EF warns "savepoints disabled because MARS is enabled" on explicit transactions. Harmless, but review MARS.
- `.claude/launch.json` (local preview config) is not committed.

