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
