using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>A flight row with its confirmed-booking count (admin list and passenger search results).</summary>
public class FlightListItemViewModel
{
    public required Flight Flight { get; init; }
    public int BookedSeats { get; init; }
    public int SeatsLeft => Math.Max(0, Flight.Capacity - BookedSeats);
}
