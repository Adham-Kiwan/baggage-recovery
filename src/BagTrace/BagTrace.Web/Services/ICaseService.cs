using BagTrace.Web.Models.ViewModels;

namespace BagTrace.Web.Services;

public enum CaseStatusResult { Saved, Missing, Stale, InvalidTransition }

public interface ICaseService
{
    Task<IReadOnlyList<CaseSummary>> SearchAsync(CaseSearch search, CancellationToken cancellationToken);
    Task<CaseDetails?> ReadAsync(Guid reportId, CancellationToken cancellationToken);
    Task<StaffDashboard> ReadDashboardAsync(CancellationToken cancellationToken);
    Task<CaseStatusResult> ChangeStatusAsync(Guid reportId, CaseStatusForm form, string actor, CancellationToken cancellationToken);
}
