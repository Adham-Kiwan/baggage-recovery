using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;

namespace BagTrace.Web.Models.ViewModels;

public record RankedBag(Guid BagId, string Reference, int Score, string Reasons, bool ExactTag)
{
    public bool ConflictingTag { get; init; }
    public bool HasPhoto { get; init; }
    public string Attributes { get; init; } = "";
    public string Mismatches { get; init; } = "";
}
public record SelectedBag(Guid BagId, int Score, string Reasons);
public record VerificationRound(Guid Id, string Question, string? Answer, string Status, DateTime RequestedAtUtc, string? ReviewedBy);
public record QuoteDetails(Guid Id, decimal Amount, string Currency, DateTime EstimatedDeliveryUtc, DateTime? ExpiresAtUtc);
public record DeliveryDetails(string Status, decimal Fee, string Currency, string? CourierName, string Address, string Phone,
    string? TransactionId, DateTime? PaidAtUtc, DateTime EstimatedDeliveryUtc, DateTime? DeliveredAtUtc);
/// <summary>BT-20: the passenger's collection choice as staff see it (null = not chosen yet).</summary>
public record CollectionChoice(CollectionMethod Method, string? Address, string? Phone, DateTime? ChosenAtUtc);
/// <summary>BT-21: a problem the passenger reported with a delivered bag, still waiting for staff.</summary>
public record DeliveryProblem(string Description, DateTime? ReportedAtUtc);
public record CaseRecoveryDetails(SelectedBag? Selected, IReadOnlyList<RankedBag> Candidates,
    IReadOnlyList<VerificationRound> Rounds, IReadOnlyList<QuoteDetails> Quotes, DeliveryDetails? Delivery,
    bool CanSelect, bool CanQuote, CollectionChoice? Choice, bool CanPreparePickup, DeliveryProblem? Problem);

public sealed class MatchForm
{
    [Required] public Guid? BagId { get; set; }
    [Required] public bool? Accept { get; set; }
}

public sealed class VerificationQuestionForm
{
    [Required, StringLength(500, MinimumLength = 2)]
    public string Question { get; set; } = "";

    public Guid? PreviousRoundId { get; set; }
}

public sealed class VerificationReviewForm
{
    [Required] public Guid? RoundId { get; set; }
    [Required] public bool? Approve { get; set; }
}

public sealed class DeliveryQuoteForm
{
    [Required, Range(typeof(decimal), "0.01", "1000")]
    public decimal? Amount { get; set; }

    [Required, RegularExpression("^[A-Za-z]{3}$")]
    public string Currency { get; set; } = "";

    [Required, Display(Name = "Estimated delivery (UTC)")]
    public DateTime? EstimatedDeliveryUtc { get; set; }

    [Display(Name = "Quote expiry (UTC)")]
    public DateTime? ExpiresAtUtc { get; set; }
}

/// <summary>
/// Staff fulfilment steps. Closing a delivered case is not here: the passenger's receipt confirmation closes it, and only a
/// Manager/Admin can close it without confirmation (<see cref="CloseDeliveryForm"/>, BT-21).
/// </summary>
public enum FulfillmentAction { PreparePickup, ConfirmPickup, Dispatch, Deliver, Redispatch }

public sealed class FulfillmentForm
{
    [Required, EnumDataType(typeof(FulfillmentAction))]
    public FulfillmentAction? Operation { get; set; }

    [StringLength(200)]
    public string? CourierName { get; set; }
}

/// <summary>BT-21 (D-015): a Manager/Admin closes a delivered case without the passenger's confirmation, with a reason.</summary>
public sealed class CloseDeliveryForm
{
    [Required(ErrorMessage = "Explain why the case is closed without the passenger's confirmation.")]
    [StringLength(500, MinimumLength = 5)]
    [Display(Name = "Reason for closing without confirmation")]
    public string? Note { get; set; }
}
