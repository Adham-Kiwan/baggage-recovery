using BaggageRecovery.Contracts;
using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Services;

namespace SkyBook.Web.Repositories;

public class AdminOverviewRepository(ApplicationDbContext db) : IAdminOverviewRepository
{
    public async Task<(List<Booking> Items, int Total)> SearchBookingsAsync(string? q, BookingStatus? status, int skip, int take,
        CancellationToken ct = default)
    {
        var query = db.Bookings.AsNoTracking().AsQueryable();
        if (status is { } s) query = query.Where(b => b.Status == s);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            // Translated to SQL LIKE '%term%' (parameterized, so the search text can't inject SQL).
            query = query.Where(b => b.Reference.Contains(term) || b.Flight!.FlightNumber.Contains(term)
                || b.User!.FullName.Contains(term) || b.User.Email!.Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(b => b.Flight)
            .Include(b => b.User)
            .Include(b => b.Bags)
            .OrderByDescending(b => b.BookedAtUtc).ThenByDescending(b => b.Id)
            .Skip(skip).Take(take)
            .AsSplitQuery()
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task<(List<LostBagReport> Items, int Total)> SearchReportsAsync(string? q, LostReportStatus? status, bool openOnly,
        int skip, int take, CancellationToken ct = default)
    {
        var query = db.LostBagReports.AsNoTracking().AsQueryable();
        if (status is { } s) query = query.Where(r => r.Status == s);
        if (openOnly)
        {
            var final = LostReportRules.FinalStatuses.ToList();
            query = query.Where(r => !final.Contains(r.Status));
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(r => r.CheckedBag!.TagNumber.Contains(term) || r.CheckedBag.Booking!.Flight!.FlightNumber.Contains(term)
                || r.User!.FullName.Contains(term) || r.User.Email!.Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(r => r.CheckedBag!).ThenInclude(b => b.Booking!).ThenInclude(bk => bk.Flight)
            .Include(r => r.User)
            .Include(r => r.Payments)
            .OrderByDescending(r => r.UpdatedAtUtc).ThenByDescending(r => r.Id)
            .Skip(skip).Take(take)
            .AsSplitQuery()
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<Dictionary<LostReportStatus, int>> CountReportsByStatusAsync(CancellationToken ct = default) =>
        db.LostBagReports.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public Task<LostBagReport?> GetReportAsync(Guid reportId, CancellationToken ct = default) =>
        db.LostBagReports.AsNoTracking()
            .Include(r => r.CheckedBag!).ThenInclude(b => b.Booking!).ThenInclude(bk => bk.Flight)
            .Include(r => r.User)
            .Include(r => r.History)
            .Include(r => r.Verifications)
            .Include(r => r.Payments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Id == reportId, ct);
}
