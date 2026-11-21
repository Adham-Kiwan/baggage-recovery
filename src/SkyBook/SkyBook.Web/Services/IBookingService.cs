using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Services;

/// <summary>Business rules for bookings and bag check-in. Every method is scoped to the current user.</summary>
public interface IBookingService
{
    Task<List<Booking>> GetMyTripsAsync(string userId, CancellationToken ct = default);
    Task<Booking?> GetMyTripAsync(int bookingId, string userId, CancellationToken ct = default);
}
