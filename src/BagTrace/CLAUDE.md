# BagTrace (airport staff app): scope for Claude sessions

Owner: **Hassan Kleit** (only Hassan's sessions edit this app; Adham's sessions may only read it). Progress: `docs/progress/BAGTRACE.md`. Log: `docs/progress/log/bagtrace.md`.
Task IDs: `BT-xx`. Branches: `feature/bagtrace-<id>-<slug>`.

## What BagTrace does
Staff receive lost-bag reports, register recovered bags (Gemini analyses the photo), review rule-based
match suggestions, verify ownership with the passenger, issue delivery quotes, manage deliveries, and
view reports (Chart.js dashboards, PDF/Excel export).

## Messages
**Publishes** (exchange `bagtrace.events`, via `IOutbox`):
`LostReportStatusChanged`, `VerificationRequested`, `DeliveryQuoteIssued`, `DeliveryStatusChanged`,
`LostReportClosed` (+ `PongReplied`).

**Consumes** (queue `bagtrace.inbox`, handlers in `BagTrace.Web/Messaging/Handlers/`):
`BagCheckedIn`, `LostBagReported`, `LostBagReportUpdated`, `VerificationAnswered`, `DeliveryPaymentCompleted`
(+ `PingRequested`).

## Rules
- Edit only `src/BagTrace/**` and the BagTrace progress/log files. `src/Shared/**` is read-only unless the task is an `SH-xx` task.
- There is no public registration: staff accounts are created by an Admin.
- Gemini is called only through `IBagImageAnalyzer`. If `Gemini:ApiKey` is empty, the app must still work
  (staff fill in the attributes manually).
- Match scoring is deterministic C# code (explainable). AI only extracts attributes from photos.
- Real-time alerts go through `Hubs/StaffHub`.
