using BaggageRecovery.Contracts;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>One card on "My Trips".</summary>
public class TripSummaryViewModel
{
    public int BookingId { get; init; }
    public string Reference { get; init; } = "";
    public string FlightNumber { get; init; } = "";
    public string Origin { get; init; } = "";
    public string Destination { get; init; } = "";
    public DateTime DepartureUtc { get; init; }
    public DateTime ArrivalUtc { get; init; }
    public string SeatNumber { get; init; } = "";
    public BookingStatus Status { get; init; }
    public int BagCount { get; init; }

    public bool HasDeparted => DepartureUtc <= DateTime.UtcNow;
}

/// <summary>A checked bag as shown to its owner.</summary>
public class CheckedBagViewModel
{
    public Guid BagId { get; init; }
    public string TagNumber { get; init; } = "";
    public BagType BagType { get; init; }
    public string Color { get; init; } = "";
    public decimal WeightKg { get; init; }
    public string? Description { get; init; }
    public DateTime CheckedInAtUtc { get; init; }

    /// <summary>SB-25: Report / Track / View recovery / Report again.</summary>
    public BagReportActionViewModel ReportAction { get; init; } = new();
}

/// <summary>The trip details page: booking, flight, bags, and what the passenger may do next.</summary>
public class TripDetailsViewModel : TripSummaryViewModel
{
    public string PassengerName { get; init; } = "";
    public DateTime BookedAtUtc { get; init; }
    public List<CheckedBagViewModel> Bags { get; init; } = [];

    public bool CanCancel { get; init; }
    /// <summary>Why Cancel is not offered (shown as a hint), or null when it is.</summary>
    public string? CancelBlockedReason { get; init; }

    public bool CanAddBags { get; init; }
    public int BagsRemaining { get; init; }

    /// <summary>The empty "add a bag" form rendered on the page.</summary>
    public BagCheckInViewModel NewBag { get; set; } = new();
}

/// <summary>SB-25: where a bag stands in the lost-bag process, which decides the one action offered for it (D-016).</summary>
public enum BagReportState
{
    /// <summary>Never reported: "Report lost" (once the flight has departed).</summary>
    None,
    /// <summary>A report is open: "Track report".</summary>
    Open,
    /// <summary>Closed after delivery or pickup: "View recovery details".</summary>
    Recovered,
    /// <summary>Rejected, or closed as unrecoverable: "View report".</summary>
    ClosedOther,
    /// <summary>The last report was cancelled by the passenger: "Report again".</summary>
    CancelledCanReportAgain
}

/// <summary>SB-25: the lost-bag action of one bag (partial <c>_BagReportAction</c>, used on the trip page and the choose-bag page).</summary>
public class BagReportActionViewModel
{
    public Guid BagId { get; init; }
    public BagReportState State { get; init; }
    /// <summary>The report the Track/View link opens (null when the bag was never reported).</summary>
    public Guid? ReportId { get; init; }
    /// <summary>Why a (new) report can't be filed now; null = the Report button is offered.</summary>
    public string? BlockedReason { get; init; }

    public bool CanReport => BlockedReason is null;
}
