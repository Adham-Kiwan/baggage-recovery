using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;
using SkyBook.Web.Validation;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>The latest delivery quote shown on the report page (SB-15).</summary>
public class QuoteViewModel
{
    public Guid QuoteId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "";
    public DateTime EstimatedDeliveryUtc { get; init; }
    public DateTime? ExpiresAtUtc { get; init; }
    public DateTime IssuedAtUtc { get; init; }

    /// <summary>Why it can't be paid now (null = payable).</summary>
    public string? BlockedReason { get; init; }
    public bool IsPayable => BlockedReason is null;
}

/// <summary>One courier update (SB-17).</summary>
public class DeliveryUpdateViewModel
{
    public BaggageRecovery.Contracts.DeliveryStatus Status { get; init; }
    public string? CourierName { get; init; }
    public string? Note { get; init; }
    public DateTime OccurredAtUtc { get; init; }
}

/// <summary>The successful FakePay payment shown on the report page once delivery is paid (SB-16).</summary>
public class PaymentSummaryViewModel
{
    public string TransactionId { get; init; } = "";
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "";
    public string? CardBrand { get; init; }
    public string? CardLast4 { get; init; }
    public DateTime? PaidAtUtc { get; init; }
    public string DeliveryAddress { get; init; } = "";
}

/// <summary>
/// SB-15/16: "Pay for home delivery" button on the report page. It only says WHICH quote is paid: the amount comes from
/// the stored quote and the address/phone from the passenger's collection choice (SB-26), so neither is posted here.
/// </summary>
public class DeliveryFormViewModel
{
    public Guid ReportId { get; set; }
    public Guid QuoteId { get; set; }
}

/// <summary>
/// SB-26 (D-014): after verification the passenger chooses free airport pickup or paid home delivery. The address and
/// phone are required only for home delivery, so staff can price the delivery from the real destination.
/// </summary>
public class ChooseCollectionViewModel
{
    public Guid ReportId { get; set; }

    [Required(ErrorMessage = "Choose how you want to get your bag back.")]
    [Display(Name = "How do you want to get your bag back?")]
    public CollectionMethod? Method { get; set; }

    [RequiredIf(nameof(Method), CollectionMethod.HomeDelivery, ErrorMessage = "Enter the delivery address.")]
    [StringLength(300, MinimumLength = 10, ErrorMessage = "The address must be between {2} and {1} characters.")]
    [Display(Name = "Delivery address (street, number, city, postcode, country)")]
    public string? DeliveryAddress { get; set; }

    [RequiredIf(nameof(Method), CollectionMethod.HomeDelivery, ErrorMessage = "Enter a phone number the courier can call.")]
    [Phone, StringLength(20, MinimumLength = 6, ErrorMessage = "The phone number must be between {2} and {1} characters.")]
    [RegularExpression(@"^\+?[0-9 ()-]{6,20}$", ErrorMessage = "Use digits, spaces, dashes and an optional leading +.")]
    [Display(Name = "Contact phone for the courier")]
    public string? ContactPhone { get; set; }
}

/// <summary>SB-27 (D-015): "I received my bag" (only the report id: the server checks the report is Delivered).</summary>
public class ConfirmReceiptViewModel
{
    public Guid ReportId { get; set; }
}

/// <summary>SB-27 (D-015): "Report a problem" with a bag marked delivered (not received, damaged, wrong bag…).</summary>
public class DeliveryProblemViewModel
{
    public Guid ReportId { get; set; }

    [Required(ErrorMessage = "Describe what went wrong.")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "Please use between {2} and {1} characters.")]
    [Display(Name = "What went wrong?")]
    public string? Description { get; set; }
}
