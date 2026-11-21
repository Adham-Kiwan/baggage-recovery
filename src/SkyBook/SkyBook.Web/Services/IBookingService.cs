using SkyBook.Web.Models.ViewModels;

namespace SkyBook.Web.Services;

/// <summary>
/// Business rules for bookings and bag check-in. Every method takes the current user's id and only ever
/// touches that user's bookings: a passenger can never see or change someone else's trip.
/// </summary>
public interface IBookingService
{
    Task<List<TripSummaryViewModel>> GetMyTripsAsync(string userId, CancellationToken ct = default);
    Task<TripDetailsViewModel?> GetMyTripAsync(int bookingId, string userId, CancellationToken ct = default);

    /// <summary>Ids of the flights this user holds a confirmed booking on (for the search page).</summary>
    Task<HashSet<int>> GetMyBookedFlightIdsAsync(string userId, CancellationToken ct = default);

    /// <summary>Books a seat. Enforces: flight exists and hasn't departed, capacity, no double booking. Returns the booking id.</summary>
    Task<ServiceResult<int>> BookAsync(int flightId, string userId, CancellationToken ct = default);

    /// <summary>Cancels a booking before departure (only if no bags are checked in yet).</summary>
    Task<ServiceResult> CancelAsync(int bookingId, string userId, CancellationToken ct = default);

    /// <summary>
    /// Checks in one bag (max 3 per booking, before departure), generates its unique tag and
    /// publishes BagCheckedIn through the outbox in the same SaveChanges. Returns the tag number.
    /// </summary>
    Task<ServiceResult<string>> CheckInBagAsync(BagCheckInViewModel form, string userId, CancellationToken ct = default);
}
