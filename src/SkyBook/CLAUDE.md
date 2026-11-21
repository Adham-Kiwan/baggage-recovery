# SkyBook (passenger app): scope for Claude sessions

Owner: **Adham Kiwan** (only Adham's sessions edit this app; Hassan's sessions may only read it). Progress: `docs/progress/SKYBOOK.md`. Log: `docs/progress/log/skybook.md`.
Task IDs: `SB-xx`. Branches: `feature/skybook-<id>-<slug>`.

## What SkyBook does
Admins manage flights. Passengers register, book flights, check in bags, report lost bags, follow
recovery live, answer ownership-verification questions, and pay (FakePay dummy gateway) for home delivery.

## Messages
**Publishes** (exchange `skybook.events`, via `IOutbox`):
`BagCheckedIn`, `LostBagReported`, `LostBagReportUpdated`, `VerificationAnswered`, `DeliveryPaymentCompleted`
(+ `PingRequested` from Diagnostics).

**Consumes** (queue `skybook.inbox`, handlers in `SkyBook.Web/Messaging/Handlers/`):
`LostReportStatusChanged`, `VerificationRequested`, `DeliveryQuoteIssued`, `DeliveryStatusChanged`,
`LostReportClosed` (+ `PongReplied`).

## Rules
- Edit only `src/SkyBook/**` and the SkyBook progress/log files. `src/Shared/**` is read-only unless the task is an `SH-xx` task.
- The passenger may only see their own bookings and reports. Always filter by the current user id in services.
- Real-time updates go through `Hubs/PassengerHub`, with one SignalR group per user id.
- FakePay must never store full card numbers. Store only the last 4 digits and a generated transaction id.
