using BaggageRecovery.Contracts.Events.FromBagTrace;

namespace SkyBook.Web.Services;

/// <summary>
/// SB-15 / SB-17: BagTrace's delivery messages (quotes and courier progress). Called by message handlers only:
/// nothing here calls SaveChanges (the inbox consumer commits the changes with the inbox record).
/// </summary>
public interface IDeliveryService
{
    /// <summary>Stores a delivery quote + timeline row. Doesn't change the status (BagTrace sends AwaitingPayment itself).</summary>
    Task<ReportMessageResult> ApplyQuoteAsync(DeliveryQuoteIssued message, CancellationToken ct = default);
}
