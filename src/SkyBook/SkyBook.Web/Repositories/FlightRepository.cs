using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

public class FlightRepository(ApplicationDbContext db) : IFlightRepository
{
    public Task<List<Flight>> ListAllAsync(CancellationToken ct = default) =>
        db.Flights.AsNoTracking().OrderBy(f => f.DepartureUtc).ToListAsync(ct);

    public Task<Flight?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Flights.FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<List<Flight>> SearchAsync(string? origin, string? destination, DateOnly? date, DateTime departingAfterUtc, CancellationToken ct = default)
    {
        // Build the query step by step; EF turns it into a single SQL statement.
        var query = db.Flights.AsNoTracking().Where(f => f.DepartureUtc > departingAfterUtc);
        if (!string.IsNullOrWhiteSpace(origin)) query = query.Where(f => f.Origin == origin);
        if (!string.IsNullOrWhiteSpace(destination)) query = query.Where(f => f.Destination == destination);
        if (date is { } d)
        {
            var dayStart = d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var dayEnd = dayStart.AddDays(1);
            query = query.Where(f => f.DepartureUtc >= dayStart && f.DepartureUtc < dayEnd);
        }
        return query.OrderBy(f => f.DepartureUtc).ToListAsync(ct);
    }

    public Task<bool> ExistsAsync(string flightNumber, DateTime departureUtc, int? excludeId, CancellationToken ct = default) =>
        db.Flights.AnyAsync(f => f.FlightNumber == flightNumber && f.DepartureUtc == departureUtc
                                 && (excludeId == null || f.Id != excludeId), ct);

    public Task<bool> AnyWithNumberAsync(string flightNumber, CancellationToken ct = default) =>
        db.Flights.AnyAsync(f => f.FlightNumber == flightNumber, ct);

    public Task<bool> HasBookingsAsync(int flightId, CancellationToken ct = default) =>
        db.Bookings.AnyAsync(b => b.FlightId == flightId, ct);

    public Task<Dictionary<int, int>> CountConfirmedBookingsAsync(IEnumerable<int> flightIds, CancellationToken ct = default)
    {
        var ids = flightIds.ToList();
        return db.Bookings
            .Where(b => ids.Contains(b.FlightId) && b.Status == BookingStatus.Confirmed)
            .GroupBy(b => b.FlightId)
            .Select(g => new { FlightId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.FlightId, x => x.Count, ct);
    }

    public void Add(Flight flight) => db.Flights.Add(flight);
    public void Remove(Flight flight) => db.Flights.Remove(flight);
}
