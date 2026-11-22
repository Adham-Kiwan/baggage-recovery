using BaggageRecovery.Contracts;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

/// <summary>
/// SB-19: read-only queries across ALL users, for the admin overview pages. Kept apart from the passenger repositories on
/// purpose: every passenger method takes a user id and filters on it, and none of these methods exists there, so a passenger
/// page can't accidentally call an unfiltered query. Everything is AsNoTracking (nothing here is ever saved).
/// </summary>
public interface IAdminOverviewRepository
{
    /// <summary>One page of bookings (newest first) with flight, user and bags, plus the total count for the pager.</summary>
    Task<(List<Booking> Items, int Total)> SearchBookingsAsync(string? q, BookingStatus? status, int skip, int take, CancellationToken ct = default);

    /// <summary>One page of lost reports (most recently updated first) with bag, flight, user and payments, plus the total count.</summary>
    Task<(List<LostBagReport> Items, int Total)> SearchReportsAsync(string? q, LostReportStatus? status, bool openOnly, int skip, int take,
        CancellationToken ct = default);

    /// <summary>Number of reports per status (for the summary tiles).</summary>
    Task<Dictionary<LostReportStatus, int>> CountReportsByStatusAsync(CancellationToken ct = default);

    /// <summary>Any report by id, with everything the read-only detail page shows.</summary>
    Task<LostBagReport?> GetReportAsync(Guid reportId, CancellationToken ct = default);
}
