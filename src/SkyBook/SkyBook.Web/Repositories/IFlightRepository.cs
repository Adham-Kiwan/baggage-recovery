using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

/// <summary>EF queries for flights. No business rules here: those live in FlightService.</summary>
public interface IFlightRepository
{
    Task<List<Flight>> ListAllAsync(CancellationToken ct = default);
    Task<Flight?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Flights departing after <paramref name="departingAfterUtc"/>, optionally filtered by route and UTC date.</summary>
    Task<List<Flight>> SearchAsync(string? origin, string? destination, DateOnly? date, DateTime departingAfterUtc, CancellationToken ct = default);

    /// <summary>True if another flight already uses this number at this departure time.</summary>
    Task<bool> ExistsAsync(string flightNumber, DateTime departureUtc, int? excludeId, CancellationToken ct = default);

    Task<bool> AnyWithNumberAsync(string flightNumber, CancellationToken ct = default);
    Task<bool> HasBookingsAsync(int flightId, CancellationToken ct = default);

    /// <summary>Confirmed bookings per flight id, for the given flights (used to show seats left).</summary>
    Task<Dictionary<int, int>> CountConfirmedBookingsAsync(IEnumerable<int> flightIds, CancellationToken ct = default);

    void Add(Flight flight);
    void Remove(Flight flight);
}
