using System.Security.Cryptography;
using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging;
using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Helpers;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services.Payments;

public class PaymentService(
    ILostBagReportRepository reports,
    IPaymentRepository payments,
    IFakePayGateway gateway,
    IUnitOfWork unitOfWork,
    IOutbox outbox,
    ILogger<PaymentService> logger) : IPaymentService
{
    // ------------------------------------------------------------------ 1. report page → Pending transaction

    public async Task<ServiceResult<string>> StartAsync(DeliveryFormViewModel form, string userId, CancellationToken ct = default)
    {
        var report = await reports.GetForUserAsync(form.ReportId, userId, ct);
        var quote = report?.Quotes.FirstOrDefault(q => q.QuoteId == form.QuoteId);
        if (report is null || quote is null) return ServiceResult<string>.NotFound();

        var reason = WhyCannotPay(report, quote);
        if (reason is not null) return ServiceResult<string>.Fail(reason);
        // WhyCannotPay requires a HomeDelivery choice, which always stores the address (SB-26).
        if (string.IsNullOrWhiteSpace(report.DeliveryAddress))
            return ServiceResult<string>.Fail("Choose home delivery and give your address before paying.");

        // Pressing "Pay" again (back button, second tab) reuses the open attempt for this quote.
        var tx = await payments.FindPendingAsync(quote.Id, userId, ct);
        if (tx is null)
        {
            tx = new PaymentTransaction
            {
                TransactionId = NewTransactionId(),
                ReportId = report.Id,
                DeliveryQuoteId = quote.Id,
                UserId = userId,
                // The price is copied from the quote BagTrace sent. The form has no amount field at all.
                Amount = quote.Amount,
                Currency = quote.Currency,
                Status = PaymentStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            };
            payments.Add(tx);
        }
        // Where to deliver comes from the passenger's collection choice: the same address BagTrace priced the quote for.
        tx.DeliveryAddress = report.DeliveryAddress;
        tx.ContactPhone = report.ContactPhone;

        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Payment {TransactionId} started for report {ReportId}: {Amount} {Currency}",
            tx.TransactionId, report.Id, tx.Amount, tx.Currency);
        return ServiceResult<string>.Ok(tx.TransactionId);
    }

    // ------------------------------------------------------------------ 2. FakePay checkout page

    public async Task<ServiceResult<FakePayCheckoutViewModel>> GetCheckoutAsync(string transactionId, string userId, CancellationToken ct = default)
    {
        var tx = await payments.GetForUserAsync(transactionId, userId, ct);
        if (tx is null) return ServiceResult<FakePayCheckoutViewModel>.NotFound();
        var report = tx.Report!;

        return ServiceResult<FakePayCheckoutViewModel>.Ok(new FakePayCheckoutViewModel
        {
            TransactionId = tx.TransactionId,
            ReportId = report.Id,
            TagNumber = report.CheckedBag?.TagNumber ?? "",
            Amount = tx.Amount,
            Currency = tx.Currency,
            DeliveryAddress = tx.DeliveryAddress,
            BlockedReason = tx.Status != PaymentStatus.Pending
                ? "This payment was already processed."
                : WhyCannotPay(report, tx.Quote!)
        });
    }

    // ------------------------------------------------------------------ 3. card submitted

    public async Task<ServiceResult> PayAsync(string transactionId, FakePayCardFormViewModel card, string userId, CancellationToken ct = default)
    {
        var tx = await payments.GetForUserAsync(transactionId, userId, ct);
        if (tx is null) return ServiceResult.NotFound();

        // Idempotency, layer 1: only a Pending transaction is ever charged. A refresh or a second click after the first
        // one finished lands here and simply shows the existing result.
        if (tx.Status != PaymentStatus.Pending)
        {
            logger.LogInformation("Payment {TransactionId} already {Status}; not processed again", tx.TransactionId, tx.Status);
            return ServiceResult.Ok();
        }

        var report = tx.Report!;
        var now = DateTime.UtcNow;

        // Re-check at the last moment: the quote may have expired or been replaced, or the report cancelled/paid meanwhile.
        var reason = WhyCannotPay(report, tx.Quote!);
        if (reason is not null)
        {
            tx.Status = PaymentStatus.Failed;
            tx.FailureReason = TextClean.Truncate(reason, 200);
            tx.CompletedAtUtc = now;
            return await SaveAsync(tx, "refused", ct);
        }

        var result = gateway.Charge(card.CardNumber!, card.Expiry!, card.Cvc!, tx.Amount, tx.Currency);
        // From here on only the display-safe parts of the card exist in our data: last 4 digits + brand.
        tx.CardLast4 = result.Last4;
        tx.CardBrand = result.Brand;
        tx.CompletedAtUtc = now;

        if (!result.Approved)
        {
            tx.Status = PaymentStatus.Failed;
            tx.FailureReason = TextClean.Truncate(result.DeclineReason, 200);
            return await SaveAsync(tx, "declined", ct);
        }

        // Success: transaction + report status + timeline + outbox message, all in the ONE SaveChanges below.
        tx.Status = PaymentStatus.Succeeded;
        report.Status = LostReportStatus.Paid;
        report.PaidAtUtc = now;
        report.DeliveryAddress = tx.DeliveryAddress;
        report.UpdatedAtUtc = now; // bumps the report's RowVersion: two transactions for one report can't both succeed

        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = LostReportStatus.Paid,
            Note = $"You paid {Money.Format(tx.Amount, tx.Currency)} with {tx.CardBrand} ending {tx.CardLast4} ({tx.TransactionId}). Delivery to: {tx.DeliveryAddress}",
            ChangedBy = report.User?.FullName,
            Source = HistorySource.Passenger,
            ChangedAtUtc = now
        });

        outbox.Add(new DeliveryPaymentCompleted
        {
            CorrelationId = report.Id,
            ReportId = report.Id,
            QuoteId = tx.Quote!.QuoteId,
            TransactionId = tx.TransactionId,
            Amount = tx.Amount,
            Currency = tx.Currency,
            DeliveryAddress = tx.DeliveryAddress,
            ContactPhone = tx.ContactPhone
        });

        return await SaveAsync(tx, "succeeded", ct);
    }

    // ------------------------------------------------------------------ 4. result page + retry

    public async Task<ServiceResult<FakePayResultViewModel>> GetResultAsync(string transactionId, string userId, CancellationToken ct = default)
    {
        var tx = await payments.GetForUserAsync(transactionId, userId, ct);
        if (tx is null) return ServiceResult<FakePayResultViewModel>.NotFound();

        return ServiceResult<FakePayResultViewModel>.Ok(new FakePayResultViewModel
        {
            TransactionId = tx.TransactionId,
            ReportId = tx.ReportId,
            TagNumber = tx.Report!.CheckedBag?.TagNumber ?? "",
            Status = tx.Status,
            Amount = tx.Amount,
            Currency = tx.Currency,
            CardBrand = tx.CardBrand,
            CardLast4 = tx.CardLast4,
            FailureReason = tx.FailureReason,
            CompletedAtUtc = tx.CompletedAtUtc,
            DeliveryAddress = tx.DeliveryAddress,
            CanRetry = tx.Status == PaymentStatus.Failed && WhyCannotPay(tx.Report, tx.Quote!) is null
        });
    }

    public async Task<ServiceResult<string>> RetryAsync(string transactionId, string userId, CancellationToken ct = default)
    {
        var failed = await payments.GetForUserAsync(transactionId, userId, ct);
        if (failed is null) return ServiceResult<string>.NotFound();
        if (failed.Status == PaymentStatus.Pending) return ServiceResult<string>.Ok(failed.TransactionId);
        if (failed.Status == PaymentStatus.Succeeded) return ServiceResult<string>.Fail("This payment already succeeded.");

        return await StartAsync(new DeliveryFormViewModel
        {
            ReportId = failed.ReportId,
            QuoteId = failed.Quote!.QuoteId
        }, userId, ct);
    }

    // ------------------------------------------------------------------ helpers

    private static string? WhyCannotPay(LostBagReport report, DeliveryQuote quote) =>
        LostReportRules.WhyCannotPay(report.Status, report.PaidAtUtc is not null, report.CollectionMethod, quote, report.Quotes, DateTime.UtcNow);

    /// <summary>
    /// Idempotency, layers 2 and 3: if two submits of the same transaction race, the RowVersion makes the second
    /// SaveChanges fail; if two different transactions of one report both succeed, the filtered unique index
    /// (one Succeeded per report) rejects the second. Either way nothing is saved for the loser, and the passenger is
    /// shown the transaction's current state (the winner's result).
    /// </summary>
    private async Task<ServiceResult> SaveAsync(PaymentTransaction tx, string outcome, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            logger.LogInformation("Payment {TransactionId} {Outcome}: {Amount} {Currency}, card {Brand} ending {Last4}",
                tx.TransactionId, outcome, tx.Amount, tx.Currency, tx.CardBrand, tx.CardLast4);
        }
        catch (DbUpdateException ex) // includes DbUpdateConcurrencyException
        {
            logger.LogWarning(ex, "Payment {TransactionId} lost a race with another submit; nothing saved", tx.TransactionId);
        }
        return ServiceResult.Ok();
    }

    /// <summary>"FP_" + 24 hex characters from a cryptographic random generator (not guessable, not sequential).</summary>
    private static string NewTransactionId() => "FP_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
}
