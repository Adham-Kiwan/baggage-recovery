namespace SkyBook.Web.Models.Entities;

/// <summary>
/// SB-15: a price for home delivery sent by BagTrace (<c>DeliveryQuoteIssued</c>). Every quote is kept (BagTrace may send a
/// new one, e.g. after the old one expired). Only the LATEST quote (by BagTrace's time) that hasn't expired can be paid,
/// and the amount charged always comes from this row, never from the browser.
/// </summary>
public class DeliveryQuote
{
    public int Id { get; set; }

    /// <summary>BagTrace's id for the quote; sent back in <c>DeliveryPaymentCompleted</c>. Unique.</summary>
    public Guid QuoteId { get; set; }

    public Guid ReportId { get; set; }
    public LostBagReport? Report { get; set; }

    public decimal Amount { get; set; }

    /// <summary>ISO 4217 code, e.g. EUR.</summary>
    public string Currency { get; set; } = "";

    public DateTime EstimatedDeliveryUtc { get; set; }

    /// <summary>After this moment the quote can't be paid. Null = valid until replaced by a newer quote.</summary>
    public DateTime? ExpiresAtUtc { get; set; }

    /// <summary>BagTrace's OccurredAtUtc (capped to now). "Latest quote" is decided on this, so a late, older message never wins.</summary>
    public DateTime IssuedAtUtc { get; set; }

    public Guid MessageId { get; set; }

    public bool IsExpired(DateTime nowUtc) => ExpiresAtUtc is { } expires && expires <= nowUtc;
}
