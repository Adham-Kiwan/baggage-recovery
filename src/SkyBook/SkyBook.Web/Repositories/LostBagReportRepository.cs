using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Services;

namespace SkyBook.Web.Repositories;

public class LostBagReportRepository(ApplicationDbContext db) : ILostBagReportRepository
{
    public Task<List<LostBagReport>> ListForUserAsync(string userId, CancellationToken ct = default) =>
        db.LostBagReports.AsNoTracking()
            .Include(r => r.CheckedBag!).ThenInclude(b => b.Booking!).ThenInclude(bk => bk.Flight)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(ct);

    public Task<LostBagReport?> GetForUserAsync(Guid reportId, string userId, CancellationToken ct = default) =>
        db.LostBagReports
            .Include(r => r.CheckedBag!).ThenInclude(b => b.Booking!).ThenInclude(bk => bk.Flight)
            .Include(r => r.History.OrderBy(h => h.ChangedAtUtc).ThenBy(h => h.Id))
            .Include(r => r.User)
            .Include(r => r.Verifications)
            .Include(r => r.Quotes)
            .Include(r => r.Payments)
            .Include(r => r.DeliveryUpdates)
            .AsSplitQuery() // several child collections: one query each instead of one huge cartesian JOIN
            .FirstOrDefaultAsync(r => r.Id == reportId && r.UserId == userId, ct);

    public Task<LostBagReport?> GetByIdAsync(Guid reportId, CancellationToken ct = default) =>
        db.LostBagReports.Include(r => r.CheckedBag).FirstOrDefaultAsync(r => r.Id == reportId, ct);

    public Task<CheckedBag?> GetBagForUserAsync(Guid bagId, string userId, CancellationToken ct = default) =>
        db.CheckedBags
            .Include(b => b.Booking!).ThenInclude(bk => bk.Flight)
            .Include(b => b.Booking!).ThenInclude(bk => bk.User)
            .FirstOrDefaultAsync(b => b.Id == bagId && b.Booking!.UserId == userId, ct);

    public Task<List<CheckedBag>> ListBagsForUserAsync(string userId, CancellationToken ct = default) =>
        db.CheckedBags.AsNoTracking()
            .Include(b => b.Booking!).ThenInclude(bk => bk.Flight)
            .Where(b => b.Booking!.UserId == userId && b.Booking.Status == BookingStatus.Confirmed)
            .OrderByDescending(b => b.Booking!.Flight!.DepartureUtc).ThenBy(b => b.TagNumber)
            .ToListAsync(ct);

    public async Task<HashSet<Guid>> GetBagIdsWithOpenReportAsync(IEnumerable<Guid> bagIds, CancellationToken ct = default)
    {
        var ids = bagIds.ToList();
        var final = LostReportRules.FinalStatuses.ToList();
        var open = await db.LostBagReports
            .Where(r => ids.Contains(r.CheckedBagId) && !final.Contains(r.Status))
            .Select(r => r.CheckedBagId)
            .ToListAsync(ct);
        return open.ToHashSet();
    }

    public void Add(LostBagReport report) => db.LostBagReports.Add(report);
    public void AddHistory(ReportStatusHistory entry) => db.ReportStatusHistory.Add(entry);

    public Task<bool> VerificationExistsAsync(Guid verificationId, CancellationToken ct = default) =>
        db.VerificationRequests.AnyAsync(v => v.VerificationId == verificationId, ct);

    public void AddVerification(VerificationRequest verification) => db.VerificationRequests.Add(verification);

    public Task<bool> QuoteExistsAsync(Guid quoteId, CancellationToken ct = default) =>
        db.DeliveryQuotes.AnyAsync(q => q.QuoteId == quoteId, ct);

    public void AddQuote(DeliveryQuote quote) => db.DeliveryQuotes.Add(quote);

    public void AddDeliveryUpdate(DeliveryUpdate update) => db.DeliveryUpdates.Add(update);
}
