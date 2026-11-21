using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

/// <summary>EF queries for bookings and their checked bags (a bag always belongs to a booking).</summary>
public interface IBookingRepository
{
    /// <summary>All bookings of one user, newest flight first, with the flight and bags loaded.</summary>
    Task<List<Booking>> ListForUserAsync(string userId, CancellationToken ct = default);

    /// <summary>Returns the booking only if it belongs to <paramref name="userId"/> (ownership check in the query).</summary>
    Task<Booking?> GetForUserAsync(int bookingId, string userId, CancellationToken ct = default);

    Task<Booking?> GetByReferenceAsync(string reference, CancellationToken ct = default);
    Task<bool> HasConfirmedBookingAsync(int flightId, string userId, CancellationToken ct = default);
    Task<int> CountConfirmedForFlightAsync(int flightId, CancellationToken ct = default);
    Task<List<string>> GetTakenSeatsAsync(int flightId, CancellationToken ct = default);
    Task<bool> ReferenceExistsAsync(string reference, CancellationToken ct = default);
    Task<bool> TagExistsAsync(string tagNumber, CancellationToken ct = default);

    void Add(Booking booking);
    void AddBag(CheckedBag bag);
}
