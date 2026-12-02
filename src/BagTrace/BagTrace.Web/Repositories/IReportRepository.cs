using BaggageRecovery.Contracts;
using BagTrace.Web.Data;
using BagTrace.Web.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Repositories;

public interface IReportRepository
{
    Task<List<ReportCase>> CasesAsync(DateTime? start, DateTime? end, CancellationToken ct);
    Task<List<ReportRevenue>> RevenueAsync(DateTime? start, DateTime? end, CancellationToken ct);
}

public sealed class ReportRepository(ApplicationDbContext db) : IReportRepository
{
    public Task<List<ReportCase>> CasesAsync(DateTime? start, DateTime? end, CancellationToken ct)
    {
        var cases = db.LostCases.AsNoTracking();
        if (start is { } from)
            cases = cases.Where(x => x.CreatedAtUtc >= from);
        if (end is { } until)
            cases = cases.Where(x => x.CreatedAtUtc < until);

        return cases.Select(x => new ReportCase(x.CreatedAtUtc, x.Status, x.FlightNumber, x.Origin, x.Destination,
            x.StatusHistory.Any(h => h.Status == LostReportStatus.PotentialMatch && h.Note == "Found bag selected for verification"),
            x.Status == LostReportStatus.Closed && x.Resolution == ReportResolution.PickedUp,
            x.Status == LostReportStatus.Closed && x.Resolution == ReportResolution.Delivered,
            x.Resolution == ReportResolution.PickedUp ? x.ClosedAtUtc :
                x.ReceiptConfirmedAtUtc ?? db.Deliveries.Where(d => d.LostCaseId == x.Id).Select(d => d.DeliveredAtUtc).FirstOrDefault()
                    ?? (x.Resolution == ReportResolution.Delivered ? x.ClosedAtUtc : null)))
            .ToListAsync(ct);
    }

    public Task<List<ReportRevenue>> RevenueAsync(DateTime? start, DateTime? end, CancellationToken ct)
    {
        var payments = db.Deliveries.AsNoTracking().Where(x => x.PaidAtUtc != null && x.TransactionId != null);
        if (start is { } from)
            payments = payments.Where(x => x.PaidAtUtc >= from);
        if (end is { } until)
            payments = payments.Where(x => x.PaidAtUtc < until);
        return payments.GroupBy(x => x.Currency).OrderBy(g => g.Key)
            .Select(g => new ReportRevenue(g.Key, g.Count(), g.Sum(x => x.Fee))).ToListAsync(ct);
    }
}
