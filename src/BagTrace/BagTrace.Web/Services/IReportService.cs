using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Repositories;

namespace BagTrace.Web.Services;

public interface IReportService
{
    Task<OperationsReport> ReadAsync(ReportFilter filter, CancellationToken ct);
}

public sealed class ReportService(IReportRepository repository) : IReportService
{
    public async Task<OperationsReport> ReadAsync(ReportFilter filter, CancellationToken ct)
    {
        var start = filter.From?.ToDateTime(TimeOnly.MinValue);
        var end = filter.Through == DateOnly.MaxValue ? null : filter.Through?.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var cases = await repository.CasesAsync(start, end, ct);
        var revenue = await repository.RevenueAsync(start, end, ct);
        var durations = cases.Where(x => x.PickedUp || x.Delivered).Select(x => x.RecoveryAt - x.Received)
            .OfType<TimeSpan>().Where(x => x >= TimeSpan.Zero).ToList();
        return new OperationsReport(filter, DateTime.UtcNow, cases.Count, cases.Count(x => x.Matched),
            cases.Count(x => x.PickedUp), cases.Count(x => x.Delivered),
            durations.Count, durations.Count == 0 ? null : durations.Average(x => x.TotalHours),
            Count(cases.Select(x => x.Received.ToString("yyyy-MM-dd"))).OrderBy(x => x.Label).ToList(),
            Count(cases.Select(x => OpsDisplay.Label(x.Status))).ToList(),
            Count(cases.Select(x => Known(x.Flight))).Take(10).ToList(),
            Count(cases.Select(x => $"{Known(x.Origin)} to {Known(x.Destination)}")).Take(10).ToList(), revenue);
    }

    private static string Known(string value) => string.IsNullOrWhiteSpace(value) ? "Unknown" : value.Trim();

    private static IOrderedEnumerable<ReportCount> Count(IEnumerable<string> values) =>
        values.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Select(g => new ReportCount(g.Key, g.Count()))
            .OrderByDescending(x => x.Count).ThenBy(x => x.Label, StringComparer.OrdinalIgnoreCase);
}
