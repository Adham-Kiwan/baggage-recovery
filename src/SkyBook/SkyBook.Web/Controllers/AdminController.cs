using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Services;

namespace SkyBook.Web.Controllers;

/// <summary>
/// SB-19: read-only overview for admins (support desk): all bookings and all lost reports, with filters and paging.
/// GET only: admins can look, but every change still happens through the passenger flows or BagTrace messages.
/// </summary>
[Authorize(Roles = "Admin")]
public class AdminController(IAdminOverviewService overviewService) : Controller
{
    public async Task<IActionResult> Bookings([FromQuery] AdminBookingFilterViewModel filter, CancellationToken ct)
    {
        if (!ModelState.IsValid) filter = new AdminBookingFilterViewModel(); // tampered query string: show the unfiltered list
        return View(await overviewService.GetBookingsAsync(filter, ct));
    }

    public async Task<IActionResult> Reports([FromQuery] AdminReportFilterViewModel filter, CancellationToken ct)
    {
        if (!ModelState.IsValid) filter = new AdminReportFilterViewModel();
        return View(await overviewService.GetReportsAsync(filter, ct));
    }

    public async Task<IActionResult> Report(Guid id, CancellationToken ct)
    {
        var report = await overviewService.GetReportAsync(id, ct);
        return report is null ? NotFound() : View(report);
    }
}
