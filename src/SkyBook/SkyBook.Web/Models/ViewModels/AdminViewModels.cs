using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>One page of a longer list plus what the pager needs.</summary>
public class PagedResult<T>
{
    public List<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
    /// <summary>1-based position of the first row on this page (for "21–40 of 57").</summary>
    public int FirstItem => TotalCount == 0 ? 0 : (Page - 1) * PageSize + 1;
    public int LastItem => Math.Min(Page * PageSize, TotalCount);
}

/// <summary>SB-19: filters of the admin bookings list (GET query string, so a filtered page can be bookmarked).</summary>
public class AdminBookingFilterViewModel
{
    [StringLength(50, ErrorMessage = "Search text can be at most 50 characters.")]
    [Display(Name = "Search")]
    public string? Q { get; set; }

    [Display(Name = "Status")]
    public BookingStatus? Status { get; set; }

    /// <summary>Not validated on purpose: the service clamps it to 1…last page, so a bad page number never drops the filters.</summary>
    public int Page { get; set; } = 1;
}

/// <summary>SB-19: filters of the admin lost-reports list.</summary>
public class AdminReportFilterViewModel
{
    [StringLength(50, ErrorMessage = "Search text can be at most 50 characters.")]
    [Display(Name = "Search")]
    public string? Q { get; set; }

    [Display(Name = "Status")]
    public LostReportStatus? Status { get; set; }

    /// <summary>Only reports that are not Closed/Rejected/Cancelled.</summary>
    [Display(Name = "Open only")]
    public bool OpenOnly { get; set; }

    /// <summary>Not validated on purpose: the service clamps it to 1…last page, so a bad page number never drops the filters.</summary>
    public int Page { get; set; } = 1;
}

public class AdminBookingRowViewModel
{
    public string Reference { get; init; } = "";
    public string PassengerName { get; init; } = "";
    public string PassengerEmail { get; init; } = "";
    public string FlightNumber { get; init; } = "";
    public string Route { get; init; } = "";
    public DateTime DepartureUtc { get; init; }
    public string SeatNumber { get; init; } = "";
    public int BagCount { get; init; }
    public BookingStatus Status { get; init; }
    public DateTime BookedAtUtc { get; init; }
    public bool HasDeparted => DepartureUtc <= DateTime.UtcNow;
}

public class AdminBookingsPageViewModel
{
    public AdminBookingFilterViewModel Filter { get; init; } = new();
    public PagedResult<AdminBookingRowViewModel> Result { get; init; } = new();
}

public class AdminReportRowViewModel
{
    public Guid ReportId { get; init; }
    public string TagNumber { get; init; } = "";
    public string PassengerName { get; init; } = "";
    public string PassengerEmail { get; init; } = "";
    public string FlightNumber { get; init; } = "";
    public string Route { get; init; } = "";
    public LostReportStatus Status { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
    public decimal? PaidAmount { get; init; }
    public string? PaidCurrency { get; init; }
}

public class AdminReportsPageViewModel
{
    public AdminReportFilterViewModel Filter { get; init; } = new();
    public PagedResult<AdminReportRowViewModel> Result { get; init; } = new();
    public int OpenCount { get; init; }
    public int AwaitingPassengerCount { get; init; }
    public int ClosedCount { get; init; }
}

/// <summary>One FakePay attempt as the admin sees it (no card data beyond last 4 exists anyway).</summary>
public class AdminPaymentViewModel
{
    public string TransactionId { get; init; } = "";
    public PaymentStatus Status { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "";
    public string? CardBrand { get; init; }
    public string? CardLast4 { get; init; }
    public string? FailureReason { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
}

/// <summary>SB-19: read-only view of any passenger's report for support staff.</summary>
public class AdminReportDetailsViewModel
{
    public Guid ReportId { get; init; }
    public string TagNumber { get; init; } = "";
    public string PassengerName { get; init; } = "";
    public string PassengerEmail { get; init; } = "";
    public string ContactPhone { get; init; } = "";
    public string FlightNumber { get; init; } = "";
    public string Route { get; init; } = "";
    public DateTime FlightDepartureUtc { get; init; }
    public BagType BagType { get; init; }
    public string Color { get; init; } = "";
    public string? Brand { get; init; }
    public string Description { get; init; } = "";
    public string? LastSeenLocation { get; init; }
    public LostReportStatus Status { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
    public string? DeliveryAddress { get; init; }
    /// <summary>SB-26: pickup or home delivery, as chosen by the passenger (null = not chosen yet).</summary>
    public BaggageRecovery.Contracts.CollectionMethod? CollectionMethod { get; init; }
    /// <summary>SB-27: when the passenger confirmed the delivery arrived, and their open delivery problem (if any).</summary>
    public DateTime? ReceiptConfirmedAtUtc { get; init; }
    public string? DeliveryProblemDescription { get; init; }
    public ReportResolution? Resolution { get; init; }
    public string? ResolutionNote { get; init; }
    public List<VerificationViewModel> Verifications { get; init; } = [];
    public List<AdminPaymentViewModel> Payments { get; init; } = [];
    public List<ReportTimelineEntryViewModel> Timeline { get; init; } = [];
}
