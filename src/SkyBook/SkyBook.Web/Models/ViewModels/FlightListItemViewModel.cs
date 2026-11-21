using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>A flight row with its confirmed-booking count (admin list and passenger search results).</summary>
public class FlightListItemViewModel
{
    public int Id { get; init; }
    public string FlightNumber { get; init; } = "";
    public string Origin { get; init; } = "";
    public string Destination { get; init; } = "";
    public DateTime DepartureUtc { get; init; }
    public DateTime ArrivalUtc { get; init; }
    public int Capacity { get; init; }
    public int BookedSeats { get; init; }

    public int SeatsLeft => Math.Max(0, Capacity - BookedSeats);
    public bool HasDeparted => DepartureUtc <= DateTime.UtcNow;
    public TimeSpan Duration => ArrivalUtc - DepartureUtc;

    public static FlightListItemViewModel From(Flight f, int bookedSeats) => new()
    {
        Id = f.Id,
        FlightNumber = f.FlightNumber,
        Origin = f.Origin,
        Destination = f.Destination,
        DepartureUtc = f.DepartureUtc,
        ArrivalUtc = f.ArrivalUtc,
        Capacity = f.Capacity,
        BookedSeats = bookedSeats
    };
}
