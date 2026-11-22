using SkyBook.Web.Models.ViewModels;

namespace SkyBook.Web.Services;

/// <summary>SB-19: read-only admin overview of all bookings and lost reports (filters + paging). Changes nothing.</summary>
public interface IAdminOverviewService
{
    Task<AdminBookingsPageViewModel> GetBookingsAsync(AdminBookingFilterViewModel filter, CancellationToken ct = default);
    Task<AdminReportsPageViewModel> GetReportsAsync(AdminReportFilterViewModel filter, CancellationToken ct = default);
    Task<AdminReportDetailsViewModel?> GetReportAsync(Guid reportId, CancellationToken ct = default);
}
