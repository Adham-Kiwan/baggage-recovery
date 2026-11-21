namespace SkyBook.Web.Models.Entities;

/// <summary>A scheduled flight managed by SkyBook admins. All times are stored in UTC.</summary>
public class Flight
{
    public int Id { get; set; }

    /// <summary>Airline code + number, e.g. "SB101". Unique together with <see cref="DepartureUtc"/>.</summary>
    public string FlightNumber { get; set; } = "";

    /// <summary>3-letter IATA airport code, e.g. "BEY".</summary>
    public string Origin { get; set; } = "";

    /// <summary>3-letter IATA airport code, e.g. "LHR".</summary>
    public string Destination { get; set; } = "";

    public DateTime DepartureUtc { get; set; }
    public DateTime ArrivalUtc { get; set; }

    /// <summary>Total seats. Confirmed bookings can never exceed this.</summary>
    public int Capacity { get; set; }

    public ICollection<Booking> Bookings { get; set; } = [];
}
