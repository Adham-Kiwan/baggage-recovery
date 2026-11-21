using System.ComponentModel.DataAnnotations;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Validation;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>
/// The card form on the FakePay checkout page (SB-16). These values exist only for the duration of the POST:
/// they are passed to the gateway and then dropped (never stored, never logged, never echoed back into the page).
/// </summary>
public class FakePayCardFormViewModel
{
    [Required(ErrorMessage = "Enter the card number.")]
    [LuhnCardNumber]
    [Display(Name = "Card number")]
    public string? CardNumber { get; set; }

    [Required(ErrorMessage = "Enter the expiry date.")]
    [CardExpiry]
    [Display(Name = "Expiry (MM/YY)")]
    public string? Expiry { get; set; }

    [Required(ErrorMessage = "Enter the 3-digit security code.")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "The security code is the 3 digits on the back of the card.")]
    [Display(Name = "CVC")]
    public string? Cvc { get; set; }
}

/// <summary>The FakePay hosted checkout page: what is being paid (from the server-side transaction) + the card form.</summary>
public class FakePayCheckoutViewModel
{
    public string TransactionId { get; init; } = "";
    public Guid ReportId { get; init; }
    public string TagNumber { get; init; } = "";
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "";
    public string DeliveryAddress { get; init; } = "";

    /// <summary>Why this payment can't go ahead any more (quote expired/replaced, already paid…). Null = show the form.</summary>
    public string? BlockedReason { get; init; }

    public FakePayCardFormViewModel Card { get; set; } = new();
}

/// <summary>The page after a payment attempt (success or failure), with the way back to the report.</summary>
public class FakePayResultViewModel
{
    public string TransactionId { get; init; } = "";
    public Guid ReportId { get; init; }
    public string TagNumber { get; init; } = "";
    public PaymentStatus Status { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "";
    public string? CardBrand { get; init; }
    public string? CardLast4 { get; init; }
    public string? FailureReason { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
    public string DeliveryAddress { get; init; } = "";

    /// <summary>A failed attempt whose quote is still payable: offer "try another card".</summary>
    public bool CanRetry { get; init; }
}
