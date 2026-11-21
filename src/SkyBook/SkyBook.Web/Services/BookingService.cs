using SkyBook.Web.Models.Entities;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services;

public class BookingService(IBookingRepository bookings) : IBookingService
{
    public Task<List<Booking>> GetMyTripsAsync(string userId, CancellationToken ct = default) =>
        bookings.ListForUserAsync(userId, ct);

    public Task<Booking?> GetMyTripAsync(int bookingId, string userId, CancellationToken ct = default) =>
        bookings.GetForUserAsync(bookingId, userId, ct);
}
