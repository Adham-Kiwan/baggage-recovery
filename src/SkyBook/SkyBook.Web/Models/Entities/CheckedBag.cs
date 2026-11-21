using BaggageRecovery.Contracts;

namespace SkyBook.Web.Models.Entities;

/// <summary>
/// A bag checked in on a booking. The Guid id is the same value sent as <c>BagCheckedIn.BagId</c>,
/// so both apps can refer to the same bag without sharing a database.
/// </summary>
public class CheckedBag
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int BookingId { get; set; }
    public Booking? Booking { get; set; }

    /// <summary>Bag tag printed at check-in: "SB" + 6 digits. Unique across SkyBook.</summary>
    public string TagNumber { get; set; } = "";

    /// <summary>Uses the shared enum from Contracts, so the value means the same thing in BagTrace.</summary>
    public BagType BagType { get; set; }

    public string Color { get; set; } = "";
    public decimal WeightKg { get; set; }
    public string? Description { get; set; }
    public DateTime CheckedInAtUtc { get; set; } = DateTime.UtcNow;
}
