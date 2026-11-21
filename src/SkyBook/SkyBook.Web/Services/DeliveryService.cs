using System.Text.RegularExpressions;
using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromBagTrace;
using SkyBook.Web.Helpers;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services;

public partial class DeliveryService(ILostBagReportRepository reports) : IDeliveryService
{
    /// <summary>Sanity limit for a quote (a typo like 2500 instead of 25.00 is refused instead of shown to the passenger).</summary>
    public const decimal MaxQuoteAmount = 1000m;

    public async Task<ReportMessageResult> ApplyQuoteAsync(DeliveryQuoteIssued message, CancellationToken ct = default)
    {
        var report = await reports.GetByIdAsync(message.ReportId, ct);
        if (report is null) return ReportMessageResult.Unknown();
        if (!LostReportRules.IsOpen(report.Status))
            return new ReportMessageResult(ReportMessageOutcome.ReportIsFinal, report.UserId, report.Status);

        // Validate what we will later charge: a bad quote is refused here instead of reaching the payment page.
        var currency = (message.Currency ?? "").Trim().ToUpperInvariant();
        if (message.QuoteId == Guid.Empty || message.Amount <= 0 || message.Amount > MaxQuoteAmount
            || decimal.Round(message.Amount, 2) != message.Amount || !CurrencyCode().IsMatch(currency))
            return new ReportMessageResult(ReportMessageOutcome.Invalid, report.UserId, report.Status,
                Detail: $"amount {message.Amount} {message.Currency}, quote {message.QuoteId}");

        if (await reports.QuoteExistsAsync(message.QuoteId, ct))
            return new ReportMessageResult(ReportMessageOutcome.AlreadyRecorded, report.UserId, report.Status);

        var now = DateTime.UtcNow;
        var issuedAt = TextClean.CapToNow(message.OccurredAtUtc, now);
        var quote = new DeliveryQuote
        {
            QuoteId = message.QuoteId,
            ReportId = report.Id,
            Amount = message.Amount,
            Currency = currency,
            EstimatedDeliveryUtc = message.EstimatedDeliveryUtc,
            ExpiresAtUtc = message.ExpiresAtUtc,
            IssuedAtUtc = issuedAt,
            MessageId = message.MessageId
        };
        reports.AddQuote(quote);

        var summary = $"{Money.Format(quote.Amount, quote.Currency)} · delivery by {quote.EstimatedDeliveryUtc:dd MMM yyyy HH:mm} UTC"
            + (quote.ExpiresAtUtc is { } exp ? $" · pay before {exp:dd MMM yyyy HH:mm} UTC" : "");
        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = report.Status,
            Kind = HistoryEntryKind.QuoteIssued,
            Note = summary,
            Source = HistorySource.BagTrace,
            ChangedAtUtc = issuedAt,
            MessageId = message.MessageId
        });
        report.UpdatedAtUtc = now;

        return new ReportMessageResult(ReportMessageOutcome.Applied, report.UserId, report.Status, report.CheckedBag?.TagNumber,
            issuedAt, report.Status, summary);
    }

    public async Task<ReportMessageResult> ApplyDeliveryStatusAsync(DeliveryStatusChanged message, CancellationToken ct = default)
    {
        var report = await reports.GetByIdAsync(message.ReportId, ct);
        if (report is null) return ReportMessageResult.Unknown();
        if (report.Status is LostReportStatus.Cancelled or LostReportStatus.Rejected)
            return new ReportMessageResult(ReportMessageOutcome.ReportIsFinal, report.UserId, report.Status);

        var now = DateTime.UtcNow;
        var occurredAt = TextClean.CapToNow(message.OccurredAtUtc, now);
        var courier = TextClean.CleanTo(message.CourierName, 100);
        var note = TextClean.CleanTo(message.Note, 500);
        reports.AddDeliveryUpdate(new DeliveryUpdate
        {
            ReportId = report.Id,
            DeliveryId = message.DeliveryId,
            Status = message.Status,
            CourierName = courier,
            Note = note,
            OccurredAtUtc = occurredAt,
            MessageId = message.MessageId
        });

        var summary = DeliveryDisplay.Label(message.Status)
            + (courier is null ? "" : $" · courier {courier}")
            + (note is null ? "" : $" · {note}");
        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = report.Status,
            Kind = HistoryEntryKind.DeliveryUpdate,
            Note = TextClean.Truncate(summary, 1000),
            ChangedBy = courier,
            Source = HistorySource.BagTrace,
            ChangedAtUtc = occurredAt,
            MessageId = message.MessageId
        });
        report.UpdatedAtUtc = now;

        return new ReportMessageResult(ReportMessageOutcome.Applied, report.UserId, report.Status, report.CheckedBag?.TagNumber,
            occurredAt, report.Status, summary);
    }

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CurrencyCode();
}
