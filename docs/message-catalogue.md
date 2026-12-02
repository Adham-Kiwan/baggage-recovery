# Message Catalogue

All message classes live in `src/Shared/BaggageRecovery.Contracts`. Every message inherits `IntegrationEvent`:

| Field | Meaning |
|---|---|
| `MessageId` | Unique per message. Consumers store it in `InboxMessages` to ignore duplicates. |
| `CorrelationId` | Ties one business flow together (the lost report id; for pong it's the ping's id). |
| `OccurredAtUtc` | When the event happened. |
| `MessageType` | Class name, sent as the AMQP `type` property so the consumer knows what to deserialize. |

Payloads are JSON (enums as strings). Messages are published as **persistent**, with **publisher confirms** and `mandatory=true`.

## Topology

| Exchange | Type | Published by |
|---|---|---|
| `skybook.events` | topic | SkyBook |
| `bagtrace.events` | topic | BagTrace |
| `dlx` | direct | RabbitMQ (dead-lettering) |

| Queue | Consumed by | Bound to | Binding keys |
|---|---|---|---|
| `bagtrace.inbox` | BagTrace | `skybook.events` | `bag.#`, `lostreport.#`, `payment.#`, `diagnostics.#` |
| `skybook.inbox` | SkyBook | `bagtrace.events` | `lostreport.#`, `delivery.#`, `diagnostics.#` |
| `<inbox>.retry` | (none, TTL 10 s) | default exchange | expired messages go back to `<inbox>` |
| `<inbox>.dlq` | (humans, via Mgmt UI) | `dlx` | `<inbox>.dlq` |

## SkyBook → BagTrace (exchange `skybook.events`, queue `bagtrace.inbox`)

| # | Message | Routing key | When | Key fields |
|---|---|---|---|---|
| 1 | `BagCheckedIn` | `bag.checkedin` | Passenger checks in a bag | BagId, TagNumber, PassengerName, FlightNumber, Origin, Destination, DepartureUtc, BagType, Color, WeightKg |
| 2 | `LostBagReported` | `lostreport.created` | Passenger files a lost-bag report | ReportId, TagNumber, passenger contact, flight, BagType, Color, Brand, Description, LastSeenLocation |
| 3 | `LostBagReportUpdated` | `lostreport.updated` | Passenger edits the description | ReportId, BagType, Color, Brand, Description, LastSeenLocation |
| 4 | `VerificationAnswered` | `lostreport.verification.answered` | Passenger answers an ownership question | ReportId, VerificationId, Answer |
| 5 | `DeliveryPaymentCompleted` | `payment.completed` | FakePay payment succeeds | ReportId, QuoteId, TransactionId, Amount, Currency, DeliveryAddress, ContactPhone |
| 11 | `LostBagReportCancelled` | `lostreport.cancelled` | Passenger cancels their report (allowed before `Paid`) | ReportId, Reason (optional) |
| 12 | `CollectionMethodChosen` | `lostreport.collection.chosen` | After verification, the passenger chooses airport pickup or home delivery (once) | ReportId, Method (`AirportPickup`/`HomeDelivery`), DeliveryAddress + ContactPhone (required for `HomeDelivery`) |
| 13 | `DeliveryReceiptConfirmed` | `lostreport.delivery.confirmed` | The passenger confirms a `Delivered` bag arrived; BagTrace closes the case | ReportId |
| 14 | `DeliveryProblemReported` | `lostreport.delivery.problem` | The passenger reports a problem with a `Delivered` bag; the case stays open | ReportId, Description |

## BagTrace → SkyBook (exchange `bagtrace.events`, queue `skybook.inbox`)

| # | Message | Routing key | When | Key fields |
|---|---|---|---|---|
| 6 | `LostReportStatusChanged` | `lostreport.status.changed` | Staff change a case status | ReportId, NewStatus, Note, ChangedBy |
| 7 | `VerificationRequested` | `lostreport.verification.requested` | Staff found a potential match | ReportId, VerificationId, Question |
| 8 | `DeliveryQuoteIssued` | `delivery.quote.issued` | Passenger chose home delivery; price set from their address | ReportId, QuoteId, Amount, Currency, EstimatedDeliveryUtc, ExpiresAtUtc |
| 9 | `DeliveryStatusChanged` | `delivery.status.changed` | Courier dispatched / delivered | ReportId, DeliveryId, Status, CourierName, Note |
| 10 | `LostReportClosed` | `lostreport.closed` | Case finished | ReportId, Resolution, Note |

## Diagnostics (round-trip test)

| Message | Direction | Routing key |
|---|---|---|
| `PingRequested` | SkyBook → BagTrace | `diagnostics.ping` |
| `PongReplied` | BagTrace → SkyBook | `diagnostics.pong` |

## Reliability rules

1. **Outbox:** app code calls `IOutbox.Add(message)` and then `SaveChanges()`, so the business change and the message are committed together. `OutboxPublisherService` publishes unsent rows every 2 s, oldest first.
2. **Manual ack:** the consumer acks only after the handler and the inbox record are committed.
3. **Idempotency:** a `MessageId` already in `InboxMessages` is acked without running the handler again (logged as `Duplicate`).
4. **Retry:** if the handler throws, a copy goes to `<inbox>.retry` with `x-retry-count + 1` and the original is acked. After 10 s it returns to the inbox.
5. **Dead letter:** after 3 retries, or immediately for poison messages (unknown type or bad JSON), the consumer calls `nack(requeue:false)` and RabbitMQ moves the message to `<inbox>.dlq`.
6. **Audit:** every Published / PublishFailed / Consumed / Duplicate / Retried / DeadLettered event is written to `MessageLogs` (shown on `/Diagnostics`) and to Serilog.
