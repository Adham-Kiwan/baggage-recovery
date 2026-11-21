using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

public class BookingRepository(ApplicationDbContext db) : IBookingRepository
{
    public Task<List<Booking>> ListForUserAsync(string userId, CancellationToken ct = default) =>
        db.Bookings.AsNoTracking()
            .Include(b => b.Flight)
            .Include(b => b.Bags)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.Flight!.DepartureUtc)
            .ToListAsync(ct);

    public Task<Booking?> GetForUserAsync(int bookingId, string userId, CancellationToken ct = default) =>
        db.Bookings
            .Include(b => b.Flight)
            .Include(b => b.Bags.OrderBy(bag => bag.CheckedInAtUtc))
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId, ct);

    public Task<Booking?> GetByReferenceAsync(string reference, CancellationToken ct = default) =>
        db.Bookings.Include(b => b.Bags).FirstOrDefaultAsync(b => b.Reference == reference, ct);

    public Task<bool> HasConfirmedBookingAsync(int flightId, string userId, CancellationToken ct = default) =>
        db.Bookings.AnyAsync(b => b.FlightId == flightId && b.UserId == userId && b.Status == BookingStatus.Confirmed, ct);

    public Task<int> CountConfirmedForFlightAsync(int flightId, CancellationToken ct = default) =>
        db.Bookings.CountAsync(b => b.FlightId == flightId && b.Status == BookingStatus.Confirmed, ct);

    public Task<List<string>> GetTakenSeatsAsync(int flightId, CancellationToken ct = default) =>
        db.Bookings.Where(b => b.FlightId == flightId && b.Status == BookingStatus.Confirmed)
            .Select(b => b.SeatNumber).ToListAsync(ct);

    public Task<bool> ReferenceExistsAsync(string reference, CancellationToken ct = default) =>
        db.Bookings.AnyAsync(b => b.Reference == reference, ct);

    public Task<bool> TagExistsAsync(string tagNumber, CancellationToken ct = default) =>
        db.CheckedBags.AnyAsync(b => b.TagNumber == tagNumber, ct);

    public void Add(Booking booking) => db.Bookings.Add(booking);
    public void AddBag(CheckedBag bag) => db.CheckedBags.Add(bag);
}
