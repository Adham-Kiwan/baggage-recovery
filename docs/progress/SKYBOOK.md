# SkyBook backlog (`SB`)

Owner: Adham Kiwan. Only SkyBook sessions edit this file. Format: see `docs/progress/README.md`.

**Current milestone: M6 (Delivery)**

## M2 · Core CRUD
- [x] **SB-01** Domain model + repository/service skeleton · deps: none
  - Accept: entities `Flight`, `Booking`, `CheckedBag` in `Models/Entities` with enums/statuses; Fluent config
    (lengths, unique `TagNumber`, unique flight number + departure); `IFlightRepository`/`IBookingRepository` + services
    registered in DI; migration `AddFlightsAndBookings` applies cleanly.
  - Notes: done 2026-11-21. Flight (int), Booking (int, ref `SKB-XXXXXX`, filtered unique indexes on confirmed bookings), CheckedBag (Guid = `BagCheckedIn.BagId`); `IUnitOfWork` for one SaveChanges per use case; UTC value converter; migration applied.
- [x] **SB-02** Passenger profile at registration · deps: none
  - Accept: scaffold the Identity Register/Manage pages; FullName + PhoneNumber required at registration; new users get the
    `Passenger` role automatically; the navbar shows the FullName.
  - Notes: done 2026-11-21. Hand-scaffolded Register + Manage/Index; FullName goes into the cookie via `AppClaimsPrincipalFactory`; profile edit refreshes the navbar name.
- [x] **SB-03** SkyBook layout & landing page · deps: none
  - Accept: branded navbar/footer, a landing page with a flight search form (origin, destination, date), role-aware nav
    (Admin: Flights, Diagnostics; Passenger: My Trips, Lost Bags), responsive at phone width.
  - Notes: done 2026-11-21. `_FlightSearchForm` partial reused on the search page; "Lost Bags" is a placeholder page until SB-09/SB-11; Bootstrap Icons via CDN.
- [x] **SB-04** Admin flight management (CRUD) · deps: SB-01
  - Accept: `[Authorize(Roles="Admin")]` list/create/edit/delete with server + client validation (arrival after departure,
    capacity > 0, IATA codes 3 letters); a flight can't be deleted if it has bookings (friendly error).
  - Notes: done 2026-11-21. Custom `[DateAfter]`/`[NotEqualTo]` attributes with client adapters (`validation-adapters.js`); capacity can't drop below booked seats; duplicate number+departure rejected.
- [x] **SB-05** Flight search & booking · deps: SB-01, SB-03
  - Accept: search by route/date shows seats left; a Passenger books (capacity enforced, no double booking of the same flight);
    "My Trips" lists the user's bookings; cancel a booking before departure.
  - Notes: done 2026-11-21. Public search (future flights only); booking in a SERIALIZABLE transaction + filtered unique indexes; seats auto-assigned (1A, 1B…); cancel blocked once bags are checked in (keeps BagTrace's manifest truthful).
- [x] **SB-06** Bag check-in → `BagCheckedIn` · deps: SB-05
  - Accept: from a booking, add 1–3 bags (type, color, weight, description); a unique tag `SB` + 6 digits is generated;
    each bag publishes `BagCheckedIn` through the outbox (visible on Diagnostics as Published).
  - Notes: done 2026-11-21. Fixed colour list; tags random in SB200000–SB999999; bag row + outbox row in one SaveChanges. Verified Published on Diagnostics and waiting in `bagtrace.inbox`. BagTrace consumption not verified (BT-06 not done).
- [x] **SB-07** Seed demo data · deps: SB-01, SH-11
  - Accept: on startup (Development only) seed ~10 flights, a demo passenger with a booking and a checked bag,
    following `docs/demo-data.md`. Idempotent (no duplicates on restart).
  - Notes: done 2026-11-21. `Data/Seed/DemoDataSeeder.cs` per `docs/demo-data.md`; keys: flight number, email, booking ref, tag; seeded bags publish `BagCheckedIn`. Restart → no duplicates (verified).

## M3 · Lost-bag workflow
- [x] **SB-08** Lost bag report entity + status history · deps: SB-06
  - Accept: `LostBagReport` (+ `ReportStatusHistory`) entities and migration; status uses `LostReportStatus` from Contracts.
  - Notes: done 2026-11-21. Guid `LostBagReport.Id` = ReportId in messages; `UserId` on the report for ownership; filtered unique index = one open report per bag; `RowVersion`; `LastBagTraceStatusAtUtc` for stale detection; migrations `AddLostBagReports` + `AddHistoryEntryKind`.
- [x] **SB-09** Report a lost bag → `LostBagReported` / edit → `LostBagReportUpdated` · deps: SB-08
  - Accept: a passenger picks one of their checked bags, fills in description/brand/last seen/contact; one open report per bag;
    editing is allowed while the status is before `Verified`; each action publishes the right message.
  - Notes: done 2026-11-21. Choose-bag page + pre-filled form (also linked from each bag on the trip page, after departure); edit allowed in Submitted…AwaitingVerification (`LostReportRules`); both messages verified in `bagtrace.inbox`.
- [x] **SB-10** Cancel report → `LostBagReportCancelled` · deps: SB-09, SH-10
  - Accept: the passenger can cancel while the status is before `Paid`; status Cancelled; message published.
  - Notes: done 2026-11-21. Optional reason; allowed through AwaitingPayment, refused at Paid; `LostBagReportCancelled` verified in `bagtrace.inbox`; a cancelled report frees the bag for a new report.
- [x] **SB-11** Report tracking page (timeline) · deps: SB-08
  - Accept: "Lost Bags" list + detail page showing the status timeline (from history), current status badge, and next-step hint.
  - Notes: done 2026-11-21. Newest-first timeline from `ReportStatusHistory` (status changes + "Details updated" entries), badge + hint from `LostReportStatusDisplay`; checked at 375px.
- [x] **SB-12** Consume `LostReportStatusChanged` · deps: SB-08
  - Accept: the handler updates the status + adds history (ignores unknown report ids by logging a warning, without throwing forever);
    tested by publishing from the RabbitMQ UI.
  - Notes: done 2026-11-21. Unknown id / final report / stale (older OccurredAtUtc than last applied) / Submitted → logged + acked; duplicate → inbox; bad JSON → DLQ. All tested from the RabbitMQ API.
- [x] **SB-13** SignalR `PassengerHub` live updates · deps: SB-11, SB-12
  - Accept: a status change pushes a toast + refreshes the timeline without reload, only to the report owner (group per user id).
  - Notes: done 2026-11-21. Group `user:{NameIdentifier}` joined in `OnConnectedAsync`; pushes queued and sent by `AfterCommitInterceptor` on commit; SignalR JS 8.0.7 from cdnjs with SRI. Owner gets toast + live timeline; another passenger gets nothing (tested).

## M4 · Verification, payment, delivery
- [x] **SB-14** Verification: consume `VerificationRequested`, answer → `VerificationAnswered` · deps: SB-13
  - Accept: the question shows on the report page (live), the passenger answers once, the answer is published, the UI shows "answer sent".
  - Notes: done 2026-11-22. `VerificationRequest` rows (several rounds); only the newest unanswered question is answerable, once, 2–500 chars; `VerificationAnswered` in the same save; live via the re-fetched report fragment. Verified in `bagtrace.inbox`. Real BagTrace publisher not tested (IC-2).
- [x] **SB-15** Consume `DeliveryQuoteIssued` + choose delivery · deps: SB-13
  - Accept: the quote (amount, ETA, expiry) is shown with a "Pay for home delivery" button and a delivery address form.
  - Notes: done 2026-11-22. `DeliveryQuote` rows; latest (by BagTrace time) unexpired quote is payable in Verified/AwaitingPayment; address + phone form; pickup instructions at ReadyForPickup. Invalid quotes (amount ≤ 0, > 1000, bad currency) ignored.
- [x] **SB-16** FakePay dummy gateway → `DeliveryPaymentCompleted` · deps: SB-15
  - Accept: a hosted-checkout style page; test cards (4242… = success, 4000 0000 0000 0002 = declined); a `PaymentTransaction`
    stores status, amount, last4 and a generated transaction id; success publishes `DeliveryPaymentCompleted` and sets status Paid;
    a declined card shows an error and allows retry.
  - Notes: done 2026-11-22. FakePay checkout (own layout) → result → report. Pending tx created server-side with the quote's amount; only last4 + brand + `FP_` id stored. Idempotent (Pending-only + RowVersion + unique Succeeded/report index): 3 parallel submits → 1 payment. Paid + history + `DeliveryPaymentCompleted` in one save (verified in `bagtrace.inbox`).
- [x] **SB-17** Consume `DeliveryStatusChanged` + `LostReportClosed` · deps: SB-13
  - Accept: delivery progress and the final resolution appear on the timeline (live); a closed report is read-only.
  - Notes: done 2026-11-22. `DeliveryUpdate` rows + timeline; `LostReportClosed` → Closed + resolution, read-only (no forms). Live. Delivery facts still recorded on a Closed report (late retry), never on Cancelled/Rejected.
- [x] **SB-18** In-app notifications center · deps: SB-13
  - Accept: every consumed BagTrace message creates a `Notification` for the passenger; a navbar bell with an unread count (live via SignalR).
  - Notes: done 2026-11-22. `Notification` created by every applied BagTrace message in the handler's transaction; bell + notifications page update live after commit (count re-fetched from the DB); mark-read / open / mark-all-read; other users see nothing.

## M5 · Polish
- [x] **SB-19** Admin overview pages · deps: SB-09
  - Accept: Admin can view all bookings and lost reports (read-only, filters, paging).
  - Notes: done 2026-11-22. Admin → Bookings / Lost reports (read-only, GET filters in the query string, 20 per page, summary tiles) + read-only report detail (payments, questions, timeline). Separate `IAdminOverviewRepository` so passenger queries never lose their user filter. Paging tested with `Admin__PageSize=2`.
- [x] **SB-20** Validation & error-handling pass · deps: M4
  - Accept: every form has server + client validation; friendly 404/500 pages; no unhandled exceptions in the logs during a full demo run.
  - Notes: done 2026-11-22. Friendly 400/403/404/500 pages in every environment (`UseExceptionHandler` + `UseStatusCodePagesWithReExecute`), details only in the log + a support reference; all forms already had server + client validation (audited). Test run: no app errors in the log (only infrastructure outages).
- [x] **SB-21** UI/responsive polish · deps: M4
  - Accept: consistent cards/badges/icons; checked at 375px width; empty states on every list.
  - Notes: done 2026-11-22. All passenger + admin pages checked at 375px (no horizontal scroll) and 768px; navbar collapses below 992px with no wrapping labels; brand-coloured pager; live "Your action needed" pill on Lost Bags; empty states everywhere.
- [x] **SB-23** Review `MultipleActiveResultSets=true` in the SkyBook connection string · deps: none
  - Accept: EF logs "Savepoints are disabled because MARS is enabled" on every explicit transaction (booking, inbox consumer).
    Decide whether MARS is needed; if not, remove it from `appsettings.Development.json` (and ask for the compose change via an SH task).
  - Notes: done 2026-11-22. MARS not needed (all queries buffered, no lazy loading); removed from `appsettings.Development.json`, full M4 test ran without it. Compose change requested as **SH-18** in SHARED.md.
- [x] **SB-24** Re-show Edit/Cancel live when a report moves back to an editable status · deps: SB-13
  - Accept: if BagTrace moves a report from e.g. Verified back to Searching, the open report page shows the Edit/Cancel
    buttons again without reload (today the live update only removes buttons; a reload shows them). Found in M3.
  - Notes: done 2026-11-22. After any push the report page re-fetches `/LostBags/Live/{id}` (server-rendered fragment), so Edit/Cancel reappear when allowed; typed input is kept. Verified Verified → Searching live.

## M5b · Joint review follow-ups (Codex review on Hassan's laptop, 2026-12-02)
- [x] **SB-25** One lost-bag action per bag (D-016) · deps: none
  - Accept: trip page + choose-bag page show Report / Track report / View recovery details / View report / Report again (only after Cancelled);
    the server refuses a new report for a bag whose case is Closed or Rejected; ReadyForPickup cancel message no longer says "paid".
  - Notes: done 2026-12-02. `LostReportRules.MostRelevant/ReportStateOf/WhyCannotReport`, partial `_BagReportAction`; no migration (service check + existing filtered index). Verified in IC-5.
- [x] **SB-26** Passenger chooses airport pickup or home delivery (D-014) · deps: SH-20
  - Accept: at Verified (or AwaitingPayment without a choice) the report page asks once; delivery needs address + phone (server + client);
    publishes `CollectionMethodChosen`; the pay button no longer asks for the address (FakePay copies it); a pickup choice hides the quote.
  - Notes: done 2026-12-02. `ChooseCollectionAsync`, `_ReportCollection`, `RequiredIfAttribute` + `requiredif` adapter, live refresh keeps radio choices. Migration `AddCollectionChoice`. Verified in IC-5 + browser.
- [x] **SB-27** Passenger confirms receipt or reports a delivery problem (D-015) · deps: SB-26
  - Accept: at Delivered, "Yes, I received my bag" → `DeliveryReceiptConfirmed`; "Report a problem" (10–500 chars, one open at a time) →
    `DeliveryProblemReported`; the problem clears when BagTrace sends the next status; Closed arrives from BagTrace.
  - Notes: done 2026-12-02. `_ReportReceipt`, `ConfirmReceiptAsync`/`ReportDeliveryProblemAsync`. Migration `AddDeliveryReceipt`. Verified in IC-5.

## M6 · Delivery
- [x] **SB-22** SkyBook screenshots + feature list for the final docs (feeds SH-14)
  - Notes: done 2026-12-04. Three screenshots in `docs/images/skybook-*.png`; feature list in `README.md`.
