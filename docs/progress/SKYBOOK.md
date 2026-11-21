# SkyBook backlog (`SB`)

Owner: Adham Kiwan. Only SkyBook sessions edit this file. Format: see `docs/progress/README.md`.

**Current milestone: M2 (Core CRUD)**

## M2 · Core CRUD
- [~] (2026-11-21) **SB-01** Domain model + repository/service skeleton · deps: none
  - Accept: entities `Flight`, `Booking`, `CheckedBag` in `Models/Entities` with enums/statuses; Fluent config
    (lengths, unique `TagNumber`, unique flight number + departure); `IFlightRepository`/`IBookingRepository` + services
    registered in DI; migration `AddFlightsAndBookings` applies cleanly.
- [~] (2026-11-21) **SB-02** Passenger profile at registration · deps: none
  - Accept: scaffold the Identity Register/Manage pages; FullName + PhoneNumber required at registration; new users get the
    `Passenger` role automatically; the navbar shows the FullName.
- [~] (2026-11-21) **SB-03** SkyBook layout & landing page · deps: none
  - Accept: branded navbar/footer, a landing page with a flight search form (origin, destination, date), role-aware nav
    (Admin: Flights, Diagnostics; Passenger: My Trips, Lost Bags), responsive at phone width.
- [~] (2026-11-21) **SB-04** Admin flight management (CRUD) · deps: SB-01
  - Accept: `[Authorize(Roles="Admin")]` list/create/edit/delete with server + client validation (arrival after departure,
    capacity > 0, IATA codes 3 letters); a flight can't be deleted if it has bookings (friendly error).
- [~] (2026-11-21) **SB-05** Flight search & booking · deps: SB-01, SB-03
  - Accept: search by route/date shows seats left; a Passenger books (capacity enforced, no double booking of the same flight);
    "My Trips" lists the user's bookings; cancel a booking before departure.
- [~] (2026-11-21) **SB-06** Bag check-in → `BagCheckedIn` · deps: SB-05
  - Accept: from a booking, add 1–3 bags (type, color, weight, description); a unique tag `SB` + 6 digits is generated;
    each bag publishes `BagCheckedIn` through the outbox (visible on Diagnostics as Published).
- [~] (2026-11-21) **SB-07** Seed demo data · deps: SB-01, SH-11
  - Accept: on startup (Development only) seed ~10 flights, a demo passenger with a booking and a checked bag,
    following `docs/demo-data.md`. Idempotent (no duplicates on restart).

## M3 · Lost-bag workflow
- [ ] **SB-08** Lost bag report entity + status history · deps: SB-06
  - Accept: `LostBagReport` (+ `ReportStatusHistory`) entities and migration; status uses `LostReportStatus` from Contracts.
- [ ] **SB-09** Report a lost bag → `LostBagReported` / edit → `LostBagReportUpdated` · deps: SB-08
  - Accept: a passenger picks one of their checked bags, fills in description/brand/last seen/contact; one open report per bag;
    editing is allowed while the status is before `Verified`; each action publishes the right message.
- [ ] **SB-10** Cancel report → `LostBagReportCancelled` · deps: SB-09, SH-10
  - Accept: the passenger can cancel while the status is before `Paid`; status Cancelled; message published.
- [ ] **SB-11** Report tracking page (timeline) · deps: SB-08
  - Accept: "Lost Bags" list + detail page showing the status timeline (from history), current status badge, and next-step hint.
- [ ] **SB-12** Consume `LostReportStatusChanged` · deps: SB-08
  - Accept: the handler updates the status + adds history (ignores unknown report ids by logging a warning, without throwing forever);
    tested by publishing from the RabbitMQ UI.
- [ ] **SB-13** SignalR `PassengerHub` live updates · deps: SB-11, SB-12
  - Accept: a status change pushes a toast + refreshes the timeline without reload, only to the report owner (group per user id).

## M4 · Verification, payment, delivery
- [ ] **SB-14** Verification: consume `VerificationRequested`, answer → `VerificationAnswered` · deps: SB-13
  - Accept: the question shows on the report page (live), the passenger answers once, the answer is published, the UI shows "answer sent".
- [ ] **SB-15** Consume `DeliveryQuoteIssued` + choose delivery · deps: SB-13
  - Accept: the quote (amount, ETA, expiry) is shown with a "Pay for home delivery" button and a delivery address form.
- [ ] **SB-16** FakePay dummy gateway → `DeliveryPaymentCompleted` · deps: SB-15
  - Accept: a hosted-checkout style page; test cards (4242… = success, 4000 0000 0000 0002 = declined); a `PaymentTransaction`
    stores status, amount, last4 and a generated transaction id; success publishes `DeliveryPaymentCompleted` and sets status Paid;
    a declined card shows an error and allows retry.
- [ ] **SB-17** Consume `DeliveryStatusChanged` + `LostReportClosed` · deps: SB-13
  - Accept: delivery progress and the final resolution appear on the timeline (live); a closed report is read-only.
- [ ] **SB-18** In-app notifications center · deps: SB-13
  - Accept: every consumed BagTrace message creates a `Notification` for the passenger; a navbar bell with an unread count (live via SignalR).

## M5 · Polish
- [ ] **SB-19** Admin overview pages · deps: SB-09
  - Accept: Admin can view all bookings and lost reports (read-only, filters, paging).
- [ ] **SB-20** Validation & error-handling pass · deps: M4
  - Accept: every form has server + client validation; friendly 404/500 pages; no unhandled exceptions in the logs during a full demo run.
- [ ] **SB-21** UI/responsive polish · deps: M4
  - Accept: consistent cards/badges/icons; checked at 375px width; empty states on every list.

## M6 · Delivery
- [ ] **SB-22** SkyBook screenshots + feature list for the final docs (feeds SH-14)
