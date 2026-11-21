using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Services;

/// <summary>
/// The booking rules in one place, so the service (which enforces them) and the page (which hides buttons)
/// always agree. Pure functions: easy to read and to unit test.
/// </summary>
public static class BookingRules
{
    public const int MaxBagsPerBooking = 3;

    /// <summary>Returns null when the booking can be cancelled, otherwise the reason it can't.</summary>
    public static string? WhyCannotCancel(Booking booking, DateTime nowUtc)
    {
        if (booking.Status != BookingStatus.Confirmed) return "This booking is already cancelled.";
        if (booking.Flight!.DepartureUtc <= nowUtc) return "The flight has already departed.";
        if (booking.Bags.Count > 0) return "Bags are already checked in on this booking, so it can no longer be cancelled online.";
        return null;
    }

    /// <summary>Returns null when another bag can be checked in, otherwise the reason it can't.</summary>
    public static string? WhyCannotAddBag(Booking booking, DateTime nowUtc)
    {
        if (booking.Status != BookingStatus.Confirmed) return "Bags can't be added to a cancelled booking.";
        if (booking.Flight!.DepartureUtc <= nowUtc) return "Check-in is closed: the flight has already departed.";
        if (booking.Bags.Count >= MaxBagsPerBooking) return $"You can check in at most {MaxBagsPerBooking} bags per booking.";
        return null;
    }

    /// <summary>
    /// Seat map = rows of six (A–F). Seats are numbered in order (1A, 1B, ... 1F, 2A ...) and the first free one is taken.
    /// Returns null if every seat up to the capacity is taken.
    /// </summary>
    public static string? FirstFreeSeat(int capacity, IReadOnlyCollection<string> takenSeats)
    {
        const string letters = "ABCDEF";
        var taken = new HashSet<string>(takenSeats, StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < capacity; i++)
        {
            var seat = $"{i / letters.Length + 1}{letters[i % letters.Length]}";
            if (!taken.Contains(seat)) return seat;
        }
        return null;
    }
}
