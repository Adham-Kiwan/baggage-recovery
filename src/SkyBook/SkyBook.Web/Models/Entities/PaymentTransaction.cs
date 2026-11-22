namespace SkyBook.Web.Models.Entities;

public enum PaymentStatus
{
    /// <summary>Created by SkyBook before the checkout page; the card hasn't been submitted yet.</summary>
    Pending,
    Succeeded,
    /// <summary>Declined, or refused because the quote/report was no longer payable. Final: a retry creates a NEW transaction.</summary>
    Failed
}

/// <summary>
/// SB-16: one FakePay payment attempt for a delivery quote. Created server-side (Pending) BEFORE the checkout page, with the
/// amount copied from the quote, so the browser can never choose the price. Only Pending transactions are processed, which
/// makes refresh / double submit harmless. Card data: ONLY the last 4 digits and a brand guess are stored; the full number
/// and the CVC are never written to the database or the logs.
/// </summary>
public class PaymentTransaction
{
    public int Id { get; set; }

    /// <summary>Public id, "FP_" + 24 random hex characters. Sent to BagTrace in DeliveryPaymentCompleted.</summary>
    public string TransactionId { get; set; } = "";

    public Guid ReportId { get; set; }
    public LostBagReport? Report { get; set; }

    public int DeliveryQuoteId { get; set; }
    public DeliveryQuote? Quote { get; set; }

    /// <summary>Who pays (= the report owner). Every lookup filters on it.</summary>
    public string UserId { get; set; } = "";

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public string DeliveryAddress { get; set; } = "";
    public string ContactPhone { get; set; } = "";

    public string? CardLast4 { get; set; }
    public string? CardBrand { get; set; }
    public string? FailureReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>Two simultaneous submits of the same transaction: the second SaveChanges fails instead of paying twice.</summary>
    public byte[] RowVersion { get; set; } = [];
}
