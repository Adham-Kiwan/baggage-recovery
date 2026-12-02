using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;

namespace BagTrace.Web.Models.ViewModels;

public record RankedBag(Guid BagId, string Reference, int Score, string Reasons, bool ExactTag);
public record SelectedBag(Guid BagId, int Score, string Reasons);
public record VerificationRound(Guid Id, string Question, string? Answer, string Status, DateTime RequestedAtUtc, string? ReviewedBy);
public record QuoteDetails(Guid Id, decimal Amount, string Currency, DateTime EstimatedDeliveryUtc, DateTime? ExpiresAtUtc);
public record DeliveryDetails(string Status, decimal Fee, string Currency, string? CourierName, string Address, string Phone);
/// <summary>BT-20: the passenger's collection choice as staff see it (null = not chosen yet).</summary>
public record CollectionChoice(CollectionMethod Method, string? Address, string? Phone, DateTime? ChosenAtUtc);
public record CaseRecoveryDetails(SelectedBag? Selected, IReadOnlyList<RankedBag> Candidates,
    IReadOnlyList<VerificationRound> Rounds, IReadOnlyList<QuoteDetails> Quotes, DeliveryDetails? Delivery,
    bool CanSelect, bool CanQuote, CollectionChoice? Choice, bool CanPreparePickup);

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

public enum FulfillmentAction { PreparePickup, ConfirmPickup, Dispatch, Deliver, CloseDelivery }

public sealed class FulfillmentForm
{
    [Required, EnumDataType(typeof(FulfillmentAction))]
    public FulfillmentAction? Operation { get; set; }

    [StringLength(200)]
    public string? CourierName { get; set; }
}
