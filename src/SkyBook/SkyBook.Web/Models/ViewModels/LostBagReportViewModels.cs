using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>
/// The bag details the passenger can give (and later correct). Shared by the "report" and "edit" forms, so both
/// validate the same way. Type and colour use the same fixed lists as check-in, because BagTrace's matching compares them.
/// </summary>
public abstract class LostBagDetailsFormViewModel
{
    [Required(ErrorMessage = "Choose the bag type.")]
    [Display(Name = "Bag type")]
    public BagType? BagType { get; set; }

    [Required(ErrorMessage = "Choose the main colour.")]
    [StringLength(30)]
    [Display(Name = "Main colour")]
    public string? Color { get; set; }

    [StringLength(50, ErrorMessage = "Brand can be at most 50 characters.")]
    [Display(Name = "Brand (optional)")]
    public string? Brand { get; set; }

    [Required(ErrorMessage = "Describe the bag so staff can recognise it.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 1000 characters.")]
    [Display(Name = "Description (marks, stickers, contents…)")]
    public string? Description { get; set; }

    [StringLength(100, ErrorMessage = "Last seen location can be at most 100 characters.")]
    [Display(Name = "Where did you last see it? (optional)")]
    public string? LastSeenLocation { get; set; }

    // ---- Read-only info shown above the form (not posted; filled by the service) ----
    public string TagNumber { get; set; } = "";
    public string FlightLabel { get; set; } = "";
}

/// <summary>"Report a lost bag" form (SB-09). Publishes LostBagReported.</summary>
public class ReportLostBagViewModel : LostBagDetailsFormViewModel
{
    [Required]
    public Guid? CheckedBagId { get; set; }

    [Required(ErrorMessage = "Enter a phone number we can reach you on.")]
    [Phone, StringLength(20, MinimumLength = 6)]
    [RegularExpression(@"^\+?[0-9 ()-]{6,20}$", ErrorMessage = "Use digits, spaces, dashes and an optional leading +.")]
    [Display(Name = "Contact phone")]
    public string? ContactPhone { get; set; }
}

/// <summary>"Edit report" form (SB-09). Publishes LostBagReportUpdated. Allowed while the status is before Verified.</summary>
public class EditLostBagReportViewModel : LostBagDetailsFormViewModel
{
    public Guid ReportId { get; set; }
}

/// <summary>One of the passenger's checked bags on the "which bag did you lose?" page.</summary>
public class ReportableBagViewModel
{
    public Guid BagId { get; init; }
    public string TagNumber { get; init; } = "";
    public BagType BagType { get; init; }
    public string Color { get; init; } = "";
    public string? Description { get; init; }
    public string FlightNumber { get; init; } = "";
    public string Route { get; init; } = "";
    public DateTime DepartureUtc { get; init; }

    /// <summary>SB-25: Report / Track / View recovery / Report again, or why the bag can't be reported now.</summary>
    public BagReportActionViewModel ReportAction { get; init; } = new();
}

/// <summary>One row of "Lost Bags" (SB-11).</summary>
public class LostBagReportSummaryViewModel
{
    public Guid ReportId { get; init; }
    public string TagNumber { get; init; } = "";
    public BagType BagType { get; init; }
    public string Color { get; init; } = "";
    public string FlightNumber { get; init; } = "";
    public string Route { get; init; } = "";
    public LostReportStatus Status { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }

    /// <summary>SB-26: the passenger has something to do (answer, choose, pay, collect, confirm): the red pill in lists.</summary>
    public bool NeedsPassengerAction { get; init; }
}

/// <summary>One timeline entry on the report page.</summary>
public class ReportTimelineEntryViewModel
{
    public LostReportStatus Status { get; init; }
    public string? Note { get; init; }
    public string? ChangedBy { get; init; }
    public HistorySource Source { get; init; }
    public HistoryEntryKind Kind { get; init; }
    public DateTime ChangedAtUtc { get; init; }

    public bool IsDetailsUpdate => Kind == HistoryEntryKind.DetailsUpdated;
}

/// <summary>The report tracking page (SB-11): details, current status, next-step hint and timeline.</summary>
public class LostBagReportDetailsViewModel : LostBagReportSummaryViewModel
{
    public string? Brand { get; init; }
    public string Description { get; init; } = "";
    public string? LastSeenLocation { get; init; }
    public string ContactPhone { get; init; } = "";
    public string ContactEmail { get; init; } = "";
    public DateTime FlightDepartureUtc { get; init; }
    public DateTime? CancelledAtUtc { get; init; }
    public List<ReportTimelineEntryViewModel> Timeline { get; init; } = [];

    public bool CanEdit { get; init; }
    public bool CanCancel { get; init; }

    /// <summary>Closed/Rejected/Cancelled: the page is read-only (no edit, cancel, answer or pay).</summary>
    public bool IsFinal { get; init; }

    /// <summary>The (empty) cancel form shown on the page.</summary>
    public CancelLostBagReportViewModel Cancel { get; set; } = new();

    // ---- SB-14: verification ----

    /// <summary>All ownership questions, newest first.</summary>
    public List<VerificationViewModel> Verifications { get; init; } = [];

    /// <summary>The question the passenger can answer now (null = nothing to answer).</summary>
    public VerificationViewModel? CurrentQuestion => Verifications.FirstOrDefault(v => v.IsAnswerable);

    /// <summary>The answer form (keeps the posted text + errors when the server rejects it).</summary>
    public AnswerVerificationViewModel AnswerForm { get; set; } = new();

    // ---- SB-15: delivery quote / pickup ----

    /// <summary>Destination airport of the flight (where a bag ready for pickup waits).</summary>
    public string DestinationAirport { get; init; } = "";

    /// <summary>The latest quote, if any (with whether/why it can't be paid).</summary>
    public QuoteViewModel? LatestQuote { get; init; }

    /// <summary>"Pay for home delivery" form (only report + quote id: the address comes from the collection choice).</summary>
    public DeliveryFormViewModel DeliveryForm { get; set; } = new();

    // ---- SB-26: collection choice (D-014) ----

    /// <summary>What the passenger chose (null = not chosen yet).</summary>
    public CollectionMethod? CollectionMethod { get; init; }
    public DateTime? CollectionChosenAtUtc { get; init; }
    /// <summary>Where the courier brings the bag (set with a HomeDelivery choice).</summary>
    public string? DeliveryAddress { get; init; }

    /// <summary>The "pickup or delivery?" form is offered (Verified/AwaitingPayment and nothing chosen yet).</summary>
    public bool CanChooseCollection { get; init; }
    public ChooseCollectionViewModel CollectionForm { get; set; } = new();

    /// <summary>Show "You chose…" while staff act on the choice (before pickup is ready or delivery is paid).</summary>
    public bool ShowCollectionSummary => CollectionMethod is not null && !IsFinal && !IsPaid
        && Status is LostReportStatus.Verified or LostReportStatus.AwaitingPayment;

    // ---- SB-27: receipt confirmation (D-015) ----

    public DateTime? ReceiptConfirmedAtUtc { get; init; }
    /// <summary>The open delivery problem (null when none, or once BagTrace acted on it).</summary>
    public DateTime? DeliveryProblemReportedAtUtc { get; init; }
    public string? DeliveryProblemDescription { get; init; }
    public bool CanConfirmReceipt { get; init; }
    public bool CanReportDeliveryProblem { get; init; }
    public DeliveryProblemViewModel ProblemForm { get; set; } = new();

    /// <summary>Show the "Did you receive your bag?" card (Delivered, report still open).</summary>
    public bool ShowReceiptCard => Status == LostReportStatus.Delivered && !IsFinal;

    public string NextStepHint => Helpers.LostReportStatusDisplay.NextStepHint(Status, CollectionMethod,
        ReceiptConfirmedAtUtc is not null, DeliveryProblemReportedAtUtc is not null);

    /// <summary>Delivery has been paid (SkyBook's own fact; then the payment summary replaces the quote).</summary>
    public bool IsPaid { get; init; }

    /// <summary>SB-16: the successful payment (null until paid).</summary>
    public PaymentSummaryViewModel? Payment { get; init; }

    // ---- SB-17: delivery progress + final resolution ----

    /// <summary>The newest courier update (by BagTrace time), or null.</summary>
    public DeliveryUpdateViewModel? LatestDelivery { get; init; }

    public BaggageRecovery.Contracts.ReportResolution? Resolution { get; init; }
    public string? ResolutionNote { get; init; }
    public DateTime? ClosedAtUtc { get; init; }

    public bool ShowPickupInstructions => Status == BaggageRecovery.Contracts.LostReportStatus.ReadyForPickup;

    /// <summary>
    /// Show the quote card: there is a quote, it isn't paid, the bag isn't waiting for pickup, the report is open, and the
    /// passenger didn't choose airport pickup (SB-26).
    /// </summary>
    public bool ShowQuote => LatestQuote is not null && !IsPaid && !ShowPickupInstructions && !IsFinal
        && CollectionMethod != BaggageRecovery.Contracts.CollectionMethod.AirportPickup;
}

/// <summary>Cancel form (SB-10). Publishes LostBagReportCancelled. Allowed while the status is before Paid.</summary>
public class CancelLostBagReportViewModel
{
    public Guid ReportId { get; set; }

    [StringLength(300, ErrorMessage = "Reason can be at most 300 characters.")]
    [Display(Name = "Reason (optional)")]
    public string? Reason { get; set; }
}
