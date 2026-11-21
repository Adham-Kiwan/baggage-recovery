namespace SkyBook.Web.Models.Entities;

/// <summary>A passenger's seat on a flight.</summary>
public class Booking
{
    public int Id { get; set; }

    /// <summary>Human-friendly booking reference shown to the passenger, e.g. "SKB-7KQ2XM". Unique.</summary>
    public string Reference { get; set; } = "";

    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }

    public int FlightId { get; set; }
    public Flight? Flight { get; set; }

    /// <summary>Seat assigned at booking time, e.g. "12A".</summary>
    public string SeatNumber { get; set; } = "";

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public DateTime BookedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAtUtc { get; set; }

    public ICollection<CheckedBag> Bags { get; set; } = [];
}
