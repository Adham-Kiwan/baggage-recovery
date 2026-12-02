using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;

namespace BagTrace.Web.Services;

public sealed partial class CaseRecoveryService
{
    public Task<CaseStatusResult> QuoteAsync(Guid id, DeliveryQuoteForm form, string actor, CancellationToken ct) =>
        ChangeAsync(id, async (item, now) =>
        {
            if (form.Amount is not { } amount || amount is <= 0 or > 1000 || decimal.Round(amount, 2) != amount ||
                !ValidCurrency(form.Currency) || form.EstimatedDeliveryUtc is not { } estimate || estimate <= now ||
                form.ExpiresAtUtc is { } expiry && (expiry <= now || expiry >= estimate))
                return false;
            var latest = (await recovery.QuotesAsync(item.Id, ct)).FirstOrDefault();
            if (!CanQuote(item, latest, now) || !await HasVerifiedBagAsync(item, ct))
                return false;

            var quote = new DeliveryQuote
            {
                Id = Guid.NewGuid(), LostCaseId = item.Id, Amount = amount, Currency = form.Currency.ToUpperInvariant(),
                IssuedAtUtc = now, EstimatedDeliveryUtc = DateTime.SpecifyKind(estimate, DateTimeKind.Utc),
                ExpiresAtUtc = form.ExpiresAtUtc is { } value ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : null
            };
            recovery.Add(quote);
            outbox.Add(new DeliveryQuoteIssued
            {
                ReportId = id, CorrelationId = id, QuoteId = quote.Id, Amount = amount, Currency = quote.Currency,
                EstimatedDeliveryUtc = quote.EstimatedDeliveryUtc, ExpiresAtUtc = quote.ExpiresAtUtc, OccurredAtUtc = now
            });
            SetStatus(item, LostReportStatus.AwaitingPayment, now, actor, "Delivery quote issued");
            return true;
        }, ct);

    public async Task PayAsync(DeliveryPaymentCompleted message, CancellationToken ct)
    {
        if (message.ReportId == Guid.Empty || message.QuoteId == Guid.Empty ||
            !ValidText(message.TransactionId, 128) || !ValidText(message.DeliveryAddress, 500) ||
            !ValidText(message.ContactPhone, 50) || !ValidCurrency(message.Currency))
            return;

        var item = await cases.FindForUpdateAsync(message.ReportId, ct);
        if (item is null || item.Status is not (LostReportStatus.Verified or LostReportStatus.AwaitingPayment) ||
            item.CollectionMethod != CollectionMethod.HomeDelivery || await recovery.DeliveryAsync(item.Id, ct) is not null)
        {
            logger.LogWarning("Payment event {MessageId} ignored: report {ReportId} is not awaiting a home-delivery payment",
                message.MessageId, message.ReportId);
            return;
        }

        var quotes = await recovery.QuotesAsync(item.Id, ct);
        var quote = quotes.FirstOrDefault(x => x.Id == message.QuoteId);
        // Evaluate the quote in force when FakePay completed, even if its event arrived after expiry or renewal.
        if (quote is null || quotes.FirstOrDefault(x => x.IssuedAtUtc <= message.OccurredAtUtc)?.Id != quote.Id ||
            quote.ExpiresAtUtc <= message.OccurredAtUtc || quote.Amount != message.Amount ||
            !string.Equals(quote.Currency, message.Currency, StringComparison.OrdinalIgnoreCase) ||
            !await HasVerifiedBagAsync(item, ct) || await recovery.PaymentExistsAsync(message.TransactionId, ct))
        {
            logger.LogWarning("Payment event {MessageId} did not match an applicable quote for report {ReportId}",
                message.MessageId, message.ReportId);
            return;
        }

        var now = DateTime.UtcNow;
        var delivery = new Delivery
        {
            Id = Guid.NewGuid(), LostCaseId = item.Id, QuoteId = quote.Id, TransactionId = message.TransactionId,
            Address = message.DeliveryAddress.Trim(), ContactPhone = message.ContactPhone.Trim(),
            Fee = quote.Amount, Currency = quote.Currency, EstimatedDeliveryUtc = quote.EstimatedDeliveryUtc,
            QuoteExpiresAtUtc = quote.ExpiresAtUtc, PaidAtUtc = message.OccurredAtUtc, Status = DeliveryStatus.Scheduled
        };
        recovery.Add(delivery);
        // SkyBook owns Paid. A scheduled update adds tracking without duplicating its payment timeline.
        CaseService.RecordTransition(item, null, LostReportStatus.Paid, now, "SkyBook FakePay", "Delivery payment received");
        PublishDelivery(item, delivery, now);
        updates.ChangedAfterCommit();
    }

    public Task<CaseStatusResult> FulfillAsync(Guid id, FulfillmentForm form, string actor, CancellationToken ct) =>
        ChangeAsync(id, async (item, now) =>
        {
            if (!await HasVerifiedBagAsync(item, ct))
                return false;
            var delivery = await recovery.DeliveryAsync(item.Id, ct);
            switch (form.Operation)
            {
                // BT-20: only when the passenger chose airport pickup (D-014).
                case FulfillmentAction.PreparePickup when CanPreparePickup(item) && delivery is null:
                    SetStatus(item, LostReportStatus.ReadyForPickup, now, actor, "Verified bag ready at the airport desk");
                    return true;
                case FulfillmentAction.ConfirmPickup when item.Status == LostReportStatus.ReadyForPickup && delivery is null:
                    return await CloseAsync(item, ReportResolution.PickedUp, now, actor, "Airport collection confirmed", ct);
                case FulfillmentAction.Dispatch when item.Status == LostReportStatus.Paid &&
                    delivery is { Status: DeliveryStatus.Scheduled, PaidAtUtc: not null } && ValidText(form.CourierName, 200):
                    delivery.CourierName = form.CourierName!.Trim();
                    delivery.Status = DeliveryStatus.Dispatched;
                    PublishDelivery(item, delivery, now);
                    SetStatus(item, LostReportStatus.OutForDelivery, now, actor);
                    return true;
                case FulfillmentAction.Deliver when item.Status == LostReportStatus.OutForDelivery &&
                    delivery is { Status: DeliveryStatus.Dispatched, PaidAtUtc: not null }:
                    delivery.Status = DeliveryStatus.Delivered;
                    delivery.DeliveredAtUtc = now;
                    PublishDelivery(item, delivery, now);
                    SetStatus(item, LostReportStatus.Delivered, now, actor);
                    return true;
                // BT-21: the passenger reported a problem with the delivered bag; the courier goes again.
                case FulfillmentAction.Redispatch when item.Status == LostReportStatus.Delivered &&
                    item.DeliveryProblem is not null && delivery is { Status: DeliveryStatus.Delivered, PaidAtUtc: not null }:
                    if (!string.IsNullOrWhiteSpace(form.CourierName))
                    {
                        if (!ValidText(form.CourierName, 200)) return false;
                        delivery.CourierName = form.CourierName.Trim();
                    }
                    delivery.Status = DeliveryStatus.Dispatched;
                    delivery.DeliveredAtUtc = null;
                    item.DeliveryProblem = null;
                    item.DeliveryProblemReportedAtUtc = null;
                    PublishDelivery(item, delivery, now);
                    SetStatus(item, LostReportStatus.OutForDelivery, now, actor, "Re-dispatched after the passenger reported a problem");
                    return true;
                default:
                    return false;
            }
        }, ct);

    private async Task<bool> HasVerifiedBagAsync(LostCase item, CancellationToken ct)
    {
        var active = await ActiveMatchAsync(item, ct);
        var latest = (await recovery.RoundsAsync(item.Id, ct)).FirstOrDefault();
        return active is not null && latest is { Status: VerificationStatus.Verified } && latest.MatchCandidateId == active.Id;
    }

    private async Task<bool> CloseAsync(LostCase item, ReportResolution resolution, DateTime now, string actor,
        string note, CancellationToken ct)
    {
        var match = await ActiveMatchAsync(item, ct);
        if (match is null || await recovery.LockBagAsync(match.FoundBagId, ct) is not { Status: FoundBagStatus.Matched } bag)
            return false;

        bag.Status = FoundBagStatus.Returned;
        item.Resolution = resolution;
        item.ClosedAtUtc = now;
        // The closure event sets SkyBook to Closed and records the resolution.
        CaseService.RecordTransition(item, null, LostReportStatus.Closed, now, actor, note);
        outbox.Add(new LostReportClosed
        {
            ReportId = item.ReportId, CorrelationId = item.ReportId, Resolution = resolution, Note = note, OccurredAtUtc = now
        });
        return true;
    }

    private void PublishDelivery(LostCase item, Delivery delivery, DateTime now) =>
        outbox.Add(new DeliveryStatusChanged
        {
            ReportId = item.ReportId, CorrelationId = item.ReportId, DeliveryId = delivery.Id,
            Status = delivery.Status, CourierName = delivery.CourierName, OccurredAtUtc = now
        });

    // ------------------------------------------------------------------ BT-21: receipt confirmation (D-015)

    /// <summary>Manager/Admin only (enforced by the controller): close a delivered case without the passenger's confirmation.</summary>
    public Task<CaseStatusResult> CloseDeliveryAsync(Guid id, CloseDeliveryForm form, string actor, CancellationToken ct) =>
        ChangeAsync(id, async (item, now) =>
        {
            var note = form.Note?.Trim();
            if (note is not { Length: >= 5 and <= 500 } || item.Status != LostReportStatus.Delivered ||
                !await HasVerifiedBagAsync(item, ct) ||
                await recovery.DeliveryAsync(item.Id, ct) is not { Status: DeliveryStatus.Delivered, PaidAtUtc: not null })
                return false;
            item.DeliveryProblem = null;
            item.DeliveryProblemReportedAtUtc = null;
            return await CloseAsync(item, ReportResolution.Delivered, now, actor,
                $"Closed without passenger confirmation: {note}", ct);
        }, ct);

    /// <summary>Inbox handler: the passenger confirmed the delivered bag arrived, so the case is closed (LostReportClosed).</summary>
    public async Task ConfirmReceiptAsync(DeliveryReceiptConfirmed message, CancellationToken ct)
    {
        var item = message.ReportId == Guid.Empty ? null : await cases.FindForUpdateAsync(message.ReportId, ct);
        if (item is not { Status: LostReportStatus.Delivered } ||
            await recovery.DeliveryAsync(item.Id, ct) is not { Status: DeliveryStatus.Delivered } ||
            !await HasVerifiedBagAsync(item, ct))
        {
            logger.LogWarning("Receipt confirmation {MessageId} ignored: report {ReportId} is not delivered ({Status})",
                message.MessageId, message.ReportId, item?.Status);
            return;
        }

        var now = DateTime.UtcNow;
        item.ReceiptConfirmedAtUtc = message.OccurredAtUtc;
        item.DeliveryProblem = null;
        item.DeliveryProblemReportedAtUtc = null;
        if (!await CloseAsync(item, ReportResolution.Delivered, now, "SkyBook passenger", "Passenger confirmed receipt", ct))
        {
            logger.LogWarning("Receipt confirmation {MessageId}: report {ReportId} could not be closed (found bag not matched)",
                message.MessageId, message.ReportId);
            return;
        }
        updates.ChangedAfterCommit();
    }

    /// <summary>Inbox handler: the passenger reported a problem with the delivered bag. The case stays Delivered and open.</summary>
    public async Task ReportProblemAsync(DeliveryProblemReported message, CancellationToken ct)
    {
        var description = message.Description?.Trim();
        if (message.ReportId == Guid.Empty || description is not { Length: >= 1 })
            return;
        var item = await cases.FindForUpdateAsync(message.ReportId, ct);
        if (item is not { Status: LostReportStatus.Delivered })
        {
            logger.LogWarning("Delivery problem {MessageId} ignored: report {ReportId} is not delivered ({Status})",
                message.MessageId, message.ReportId, item?.Status);
            return;
        }

        var now = DateTime.UtcNow;
        item.DeliveryProblem = description.Length > 500 ? description[..500] : description;
        item.DeliveryProblemReportedAtUtc = message.OccurredAtUtc;
        CaseService.RecordTransition(item, null, item.Status, now, "SkyBook passenger",
            $"Passenger reported a delivery problem: {item.DeliveryProblem}");
        updates.ChangedAfterCommit();
    }

    // ------------------------------------------------------------------ BT-20: the passenger's collection choice

    /// <summary>
    /// Called by the inbox handler (no SaveChanges: the consumer commits with the inbox row). Accepted once, while the case
    /// is Verified (or AwaitingPayment for a case quoted before choices existed). Anything else is logged and ignored,
    /// because retrying could never make it valid.
    /// </summary>
    public async Task ChooseCollectionAsync(CollectionMethodChosen message, CancellationToken ct)
    {
        var delivery = message.Method == CollectionMethod.HomeDelivery;
        var address = message.DeliveryAddress?.Trim();
        var phone = message.ContactPhone?.Trim();
        if (message.ReportId == Guid.Empty || !Enum.IsDefined(message.Method) ||
            delivery && (address is not { Length: >= 10 and <= 300 } || !ValidText(phone, 50)))
        {
            logger.LogWarning("Collection choice {MessageId} for report {ReportId} is invalid", message.MessageId, message.ReportId);
            return;
        }

        var item = await cases.FindForUpdateAsync(message.ReportId, ct);
        if (item is null || item.CollectionMethod is not null ||
            item.Status is not (LostReportStatus.Verified or LostReportStatus.AwaitingPayment))
        {
            logger.LogWarning("Collection choice {MessageId} ignored: report {ReportId} is missing, already chose, or is {Status}",
                message.MessageId, message.ReportId, item?.Status);
            return;
        }

        var now = DateTime.UtcNow;
        item.CollectionMethod = message.Method;
        item.CollectionChosenAtUtc = message.OccurredAtUtc;
        item.DeliveryAddress = delivery ? address : null;
        item.DeliveryContactPhone = delivery ? phone : null;
        // Same status, new history row (no outbox: SkyBook already knows, it sent the choice).
        CaseService.RecordTransition(item, null, item.Status, now, "SkyBook passenger",
            delivery ? $"Passenger chose home delivery to: {address} (phone {phone})" : "Passenger chose airport pickup");
        updates.ChangedAfterCommit();
    }

    private static bool CanPreparePickup(LostCase item) =>
        item.CollectionMethod == CollectionMethod.AirportPickup &&
        item.Status is LostReportStatus.Verified or LostReportStatus.AwaitingPayment;

    /// <summary>
    /// A quote needs a home-delivery choice (so the address is known) and no quote still in force. A quote without expiry
    /// is "valid until replaced", so staff may replace it (before, such a case could never be re-quoted).
    /// </summary>
    private static bool CanQuote(LostCase item, DeliveryQuote? latest, DateTime now) =>
        item.CollectionMethod == CollectionMethod.HomeDelivery &&
        item.Status is LostReportStatus.Verified or LostReportStatus.AwaitingPayment &&
        (latest is null || latest.ExpiresAtUtc is null || latest.ExpiresAtUtc <= now);

    private static bool ValidCurrency(string? currency) => currency is { Length: 3 } && currency.All(char.IsAsciiLetter);
    private static bool ValidText(string? value, int max) => value is not null && value.Length <= max && value.Trim().Length > 0;
}
