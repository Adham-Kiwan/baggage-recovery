using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BagTrace.Web.Models.ViewModels;

public sealed class CaseSearch
{
    public LostReportStatus? Status { get; set; }

    [StringLength(16), Display(Name = "Flight number")]
    public string? Flight { get; set; }

    [Display(Name = "Case opened (UTC)")]
    public DateOnly? Date { get; set; }

    [BindNever]
    public IReadOnlyList<CaseSummary> Cases { get; set; } = [];
}

public record CaseSummary(Guid ReportId, string TagNumber, string PassengerName, string FlightNumber,
    string Origin, string Destination, LostReportStatus Status, DateTime CreatedAtUtc);

public record CaseHistoryEntry(LostReportStatus Status, DateTime ChangedAtUtc, string? ChangedBy, string? Note);

public record CaseDetails(CaseSummary Summary, string PassengerEmail, string? PassengerPhone, DateTime FlightDateUtc,
    BagType BagType, string? Color, string? Brand, string Description, string? LastSeenLocation,
    DateTime? ClosedAtUtc, bool OnManifest, IReadOnlyList<CaseHistoryEntry> History,
    IReadOnlyList<LostReportStatus> AllowedStatuses, CaseRecoveryDetails Recovery)
{
    public VerificationQuestionForm QuestionForm { get; } = new();
    public DeliveryQuoteForm QuoteForm { get; } = new();
    public CloseDeliveryForm CloseForm { get; } = new();
}

public sealed class CaseStatusForm
{
    [Required, EnumDataType(typeof(LostReportStatus)), Display(Name = "New status")]
    public LostReportStatus? Status { get; set; }

    [Required, EnumDataType(typeof(LostReportStatus))]
    public LostReportStatus? PreviousStatus { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

public record StaffDashboard(int OpenCases, int FoundBags, int PotentialMatches, int ReadyForPickup,
    IReadOnlyList<CaseSummary> RecentCases);
