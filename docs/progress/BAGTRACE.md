# BagTrace backlog (`BT`)

Owner: Hassan Kleit. Only BagTrace sessions edit this file. Format: see `docs/progress/README.md`.

**Current milestone: M6 BagTrace handover complete**

## M2 · Core CRUD
- [x] **BT-01** Domain model + repository/service skeleton · deps: none
  - Accept: entities `LostCase` (+ `CaseStatusHistory`), `ExpectedBag`, `FoundBag`, `MatchCandidate`, `Verification`,
    `Delivery` in `Models/Entities`; Fluent config (`LostCase.ReportId` unique, `ExpectedBag.TagNumber` unique);
    repositories + services registered in DI; migration `AddBaggageDomain` applies cleanly.
  - Notes (2026-11-29): Fresh SQL Server database and M1 upgrade passed. Verified domain tables and unique indexes, and preserved the M1 account and messaging history.
- [x] **BT-02** BagTrace layout & dashboard shell · deps: none
  - Accept: dark ops theme, sidebar/topbar nav by role (Staff: Cases, Found Bags; Manager: + Reports; Admin: + Staff, Diagnostics),
    a dashboard page with KPI cards (placeholders for now), responsive.
  - Notes (2026-11-29): Role navigation and direct route authorization passed. Chrome verified the dark dashboard, mobile menu and desktop sidebar at 375px and 1440px.
- [x] **BT-03** Staff accounts management · deps: none
  - Accept: public registration disabled (Register page removed or redirected); Admin creates/edits/deactivates staff users
    and assigns Admin/Manager/Staff roles; FullName shown in the navbar.
  - Notes (2026-11-29): Exercised Admin account administration, denied direct registration GET/POST, and verified that role changes and deactivation revoke existing sessions.
- [x] **BT-04** Found bag registry (CRUD + photo upload) · deps: BT-01
  - Accept: Staff register a found bag (location found, found at, type, color, brand, tag if readable, marks, photo ≤ 5 MB,
    jpg/png only); stored on a Docker volume (`/app/uploads`); list with filters (status, date, type); edit/delete.
  - Notes (2026-11-29). Local acceptance passed for CRUD, UTC date/type/status filters, JPG and PNG, rejection checks, access control, cleanup and photo persistence after process restart. In isolated Compose, Staff registered a found bag with a PNG on the `/app/uploads` named volume. After recreating only BagTrace, the original session retrieved the same record and byte-identical photo.
- [x] **BT-05** Seed demo data · deps: BT-01, SH-11
  - Accept: Development-only, idempotent seed of demo staff (one per role) and a few found bags following `docs/demo-data.md`.
  - Notes (2026-11-29): Two Development starts kept one account per demo role and one row for each of FB-001 through FB-003. Production seeded only the configured bootstrap Admin. Expected bags, cases and messaging tables stayed empty on the fresh test database.

## M3 · Lost-bag workflow
- [x] **BT-06** Consume `BagCheckedIn` → expected-bag manifest · deps: BT-01
  - Accept: the handler upserts `ExpectedBag` by TagNumber; a manifest page with search by tag/flight; tested via the RabbitMQ UI.
  - Notes (2026-11-29). Real SkyBook check-ins and a RabbitMQ browser Publish message fixture appeared in the manifest. Verified tag/flight search, unchanged BagId, transport and business duplicates, and stale check-in protection.
- [x] **BT-07** Consume `LostBagReported` / `LostBagReportUpdated` / `LostBagReportCancelled` · deps: BT-01, SH-10
  - Accept: creates/updates `LostCase` (idempotent by ReportId); on creation automatically publishes
    `LostReportStatusChanged(Received)`; cancel closes the case.
  - Notes (2026-11-29). Verified real creation, edit, cancellation and offline delivery. Simulated early edits and withdrawals, stale events and a report arriving before its manifest. A withdrawal already known at creation suppresses Received.
- [x] **BT-08** Case list & detail + status changes → `LostReportStatusChanged` · deps: BT-07
  - Accept: filterable case list (status, flight, date); detail page with passenger/bag info, history, and allowed status transitions
    (Searching, PotentialMatch, ReadyForPickup, Rejected); each change publishes the message with ChangedBy.
  - Notes (2026-11-29). Verified filters, details, history, authorization, and Searching, PotentialMatch and Rejected round trips. M4 verified ReadyForPickup after explicit ownership confirmation, with ChangedBy in history and SkyBook synchronization.
- [x] **BT-09** SignalR `StaffHub` live dashboard · deps: BT-07, BT-02
  - Accept: a new lost report shows a live toast + increments the KPI card + prepends to the case list without reload.
  - Notes (2026-11-29). Chrome observed the toast, KPI and first row update in the same document. Later status changes also refreshed live. A forced SQL rollback produced no StaffHub update.

## M4 · AI, matching, verification, delivery
- [x] **BT-10** Gemini photo analysis (`IBagImageAnalyzer`) · deps: BT-04
  - Accept: `gemini-3.5-flash-lite` via typed `HttpClient`, structured JSON output (type, color, brand, marks, confidence);
    "Analyze photo" pre-fills the found-bag form for staff to confirm; key from `Gemini:ApiKey`; graceful message when the key
    is missing or the API fails; calls are logged.
  - Notes (2026-11-29). One genuine fictional-photo analysis returned structured suggestions. Missing-key and controlled provider failures preserved manual entry.
- [x] **BT-11** Matching engine + suggestions UI · deps: BT-04, BT-07
  - Accept: `IMatchingService` scores found bags vs open cases (tag match = 100; else flight/route 30, color 20, type 20,
    brand 15, date window 15) with readable reasons; the case page shows the top candidates; staff can accept/reject a candidate
    (accept → PotentialMatch status).
  - Notes (2026-11-29). Exact, weighted, absent-field, zero-score and concurrent reservation checks passed. The unnamed date window defaults to seven UTC calendar days and is configurable.
- [x] **BT-12** Verification workflow · deps: BT-11
  - Accept: staff write a question → `VerificationRequested`; consume `VerificationAnswered` (shows live); staff mark the answer
    verified (→ Verified) or failed (→ back to Searching).
  - Notes (2026-11-29). IC-2 passed in both apps with live Chrome updates, superseded-round and duplicate-answer handling, and a failed round followed by a successful new round.
- [x] **BT-13** Delivery quote or pickup · deps: BT-12
  - Accept: for a Verified case staff choose either ReadyForPickup (status message) or issue a quote (amount, ETA, expiry)
    → `DeliveryQuoteIssued` + status AwaitingPayment.
  - Notes (2026-11-29). Quote limits and competing actions verified. Airport pickup synchronized and closed without payment.
- [x] **BT-14** Consume `DeliveryPaymentCompleted` + delivery management · deps: BT-13
  - Accept: payment creates a `Delivery` (status Scheduled) and sets the case to Paid; staff assign a courier and move it through
    Dispatched → Delivered, each publishing `DeliveryStatusChanged`; Delivered allows "Close case" → `LostReportClosed`.
    Payments are recorded for revenue reports.
  - Notes (2026-11-29). IC-3 passed with real FakePay, invalid payments and replays, dispatch, delivery, closure and atomic rollback checks. IC-4 remains for final integration.

## M4b · Joint review follow-ups (2026-12-02)
> **Ownership exception (D-017):** with Hassan's agreement, Adham's Claude session implemented BT-20 and BT-21 on
> `feature/general-project-fix` because both apps had to change together. Hassan reviews the PR and keeps ownership of BagTrace.
- [x] **BT-20** Consume `CollectionMethodChosen`; pickup/quote follow the passenger's choice (D-014) · deps: SH-20
  - Accept: the choice (and delivery address/phone) is stored once at Verified/AwaitingPayment and shown on the case page; "Mark ready for
    airport pickup" only for AirportPickup; the quote form only for HomeDelivery, with the address above it; payment only for HomeDelivery;
    a quote without expiry can be replaced.
  - Notes: done 2026-12-02. `CaseRecoveryService.ChooseCollectionAsync`, `CanPreparePickup`, `CanQuote(item, …)`. Migration `AddCollectionChoice`. Verified in IC-5.
- [x] **BT-21** Receipt confirmation, re-dispatch, manager-only close (D-015) · deps: BT-20
  - Accept: `DeliveryReceiptConfirmed` closes a Delivered case (`LostReportClosed(Delivered)`); `DeliveryProblemReported` shows on the case
    page and enables "Re-dispatch" (→ OutForDelivery); staff can no longer close a delivered case; Manager/Admin can, with a mandatory reason.
  - Notes: done 2026-12-02. `ConfirmReceiptAsync`, `ReportProblemAsync`, `CloseDeliveryAsync` + `[Authorize(Roles = "Admin,Manager")]`; `FulfillmentAction.CloseDelivery` removed. Migration `AddDeliveryReceipt`. Verified in IC-5.

## M5 · Reporting & polish
- [x] **BT-15** Reports dashboard (Chart.js) · deps: BT-14
  - Accept: cases per day, status breakdown, average recovery time, match rate, delivery revenue, top flights/routes;
    date-range filter; Manager/Admin only.
  - Notes (2026-11-29). Verified inclusive UTC dates, case and recovery calculations, distinct currency totals, actual charts, empty states and role checks.
- [x] **BT-16** Export PDF (QuestPDF) & Excel (ClosedXML) · deps: BT-15
  - Accept: export the cases summary + revenue report to both formats with the same filters.
  - Notes (2026-11-29). Parsed actual PDF and XLSX downloads, same-filter currency totals, literal spreadsheet labels and role checks.
- [x] **BT-17** Validation & error-handling pass · deps: M4
  - Accept: every form has server + client validation; friendly error pages; no unhandled exceptions in a full demo run.
  - Notes (2026-11-29). Verified focused BagTrace demo, validation, friendly errors, matching concurrency, transactional rollback and post-commit refresh. IC-4 passed in isolation.
- [x] **BT-18** UI/responsive polish · deps: M4
  - Accept: consistent tables/badges/icons; checked at 375px; empty states.
  - Notes (2026-11-29). Verified 375 px operation pages, semantic badges, readable fields, case history, payment display and empty reports.

## M6 · Delivery
- [x] **BT-19** BagTrace screenshots + feature list for the final docs (feeds SH-14)
  - Notes (2026-11-29). Handover and four fictional-data screenshots are under src/BagTrace.
