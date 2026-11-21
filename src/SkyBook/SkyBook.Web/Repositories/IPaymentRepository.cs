using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

/// <summary>EF queries for FakePay transactions. Every lookup includes the user id (ownership).</summary>
public interface IPaymentRepository
{
    /// <summary>The transaction only if it belongs to <paramref name="userId"/>, with its quote and report (+ the report's quotes, bag, user). Tracked.</summary>
    Task<PaymentTransaction?> GetForUserAsync(string transactionId, string userId, CancellationToken ct = default);

    /// <summary>An unfinished (Pending) transaction for this quote, so pressing "Pay" twice reuses it instead of piling up rows.</summary>
    Task<PaymentTransaction?> FindPendingAsync(int deliveryQuoteId, string userId, CancellationToken ct = default);

    void Add(PaymentTransaction transaction);
}
