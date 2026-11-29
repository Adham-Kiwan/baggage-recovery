using System.Linq.Expressions;
using BaggageRecovery.Contracts;
using BagTrace.Web.Data;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Repositories;

public interface ICaseRepository
{
    Task<LostCase?> FindForUpdateAsync(Guid reportId, CancellationToken cancellationToken);
    void Add(LostCase lostCase);
    Task<PendingReportChange?> FindPendingAsync(Guid reportId, CancellationToken cancellationToken);
    void AddPending(PendingReportChange pending);
    void RemovePending(PendingReportChange pending);
    Task<IReadOnlyList<CaseSummary>> SearchAsync(CaseSearch filters, CancellationToken cancellationToken);
    Task<LostCase?> ReadDetailsAsync(Guid reportId, CancellationToken cancellationToken);
    Task<bool> IsOnManifestAsync(string tag, CancellationToken cancellationToken);
    Task<StaffDashboard> ReadDashboardAsync(CancellationToken cancellationToken);
}

public class CaseRepository(ApplicationDbContext db) : Repository<LostCase>(db), ICaseRepository
{
    private static readonly Expression<Func<LostCase, CaseSummary>> Summary = item =>
        new CaseSummary(item.ReportId, item.TagNumber, item.PassengerName, item.FlightNumber,
            item.Origin, item.Destination, item.Status, item.CreatedAtUtc);

    // The caller already has a transaction. The unique ReportId index also locks a missing key
    // until commit, so creation and a concurrent early edit/cancellation use the same sequence.
    public Task<LostCase?> FindForUpdateAsync(Guid reportId, CancellationToken cancellationToken)
        => Database.LostCases.FromSqlInterpolated(
            $"SELECT * FROM [LostCases] WITH (UPDLOCK, HOLDLOCK) WHERE [ReportId] = {reportId}")
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PendingReportChange?> FindPendingAsync(Guid reportId, CancellationToken cancellationToken)
        => await Database.PendingReportChanges.FindAsync([reportId], cancellationToken);

    public void AddPending(PendingReportChange pending) => Database.PendingReportChanges.Add(pending);

    public void RemovePending(PendingReportChange pending) => Database.PendingReportChanges.Remove(pending);

    public async Task<IReadOnlyList<CaseSummary>> SearchAsync(CaseSearch filters, CancellationToken cancellationToken)
    {
        var query = Database.LostCases.AsNoTracking();
        if (filters.Status is { } status)
            query = query.Where(item => item.Status == status);
        if (!string.IsNullOrWhiteSpace(filters.Flight))
        {
            var flight = filters.Flight.Trim().ToUpperInvariant();
            query = query.Where(item => item.FlightNumber.Contains(flight));
        }
        if (filters.Date is { } date)
        {
            var start = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(item => item.CreatedAtUtc >= start);
            if (date < DateOnly.MaxValue)
            {
                var end = start.AddDays(1);
                query = query.Where(item => item.CreatedAtUtc < end);
            }
        }

        return await MostRecent(query).Select(Summary).ToListAsync(cancellationToken);
    }

    public Task<LostCase?> ReadDetailsAsync(Guid reportId, CancellationToken cancellationToken)
        => Database.LostCases.AsNoTracking().Include(item => item.StatusHistory)
            .SingleOrDefaultAsync(item => item.ReportId == reportId, cancellationToken);

    public Task<bool> IsOnManifestAsync(string tag, CancellationToken cancellationToken)
        => Database.ExpectedBags.AnyAsync(bag => bag.TagNumber == tag, cancellationToken);

    public async Task<StaffDashboard> ReadDashboardAsync(CancellationToken cancellationToken)
    {
        var counts = await Database.LostCases.GroupBy(item => item.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);
        var foundBags = await Database.FoundBags.CountAsync(cancellationToken);
        var recent = await MostRecent(Database.LostCases.AsNoTracking()).Take(6)
            .Select(Summary).ToListAsync(cancellationToken);
        var open = counts.Where(count => count.Key is not
            (LostReportStatus.Closed or LostReportStatus.Rejected or LostReportStatus.Cancelled)).Sum(count => count.Value);
        return new StaffDashboard(open, foundBags, counts.GetValueOrDefault(LostReportStatus.PotentialMatch),
            counts.GetValueOrDefault(LostReportStatus.ReadyForPickup), recent);
    }

    private static IOrderedQueryable<LostCase> MostRecent(IQueryable<LostCase> query)
        => query.OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.ReportId);
}
