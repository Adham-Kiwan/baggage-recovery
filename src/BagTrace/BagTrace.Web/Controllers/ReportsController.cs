using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin,Manager")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("Home/Reports")]
public sealed class ReportsController(IReportService reports, IReportExport exports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ReportFilter filter, CancellationToken ct)
    {
        ViewData["Filter"] = filter;
        return View("~/Views/Home/Reports.cshtml", ModelState.IsValid ? await reports.ReadAsync(filter, ct) : null);
    }

    [HttpGet("Export/{format}")]
    public async Task<IActionResult> Export(string format, [FromQuery] ReportFilter filter, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest("Enter a valid UTC date range.");
        if (format is not ("pdf" or "xlsx"))
            return NotFound();

        var report = await reports.ReadAsync(filter, ct);
        return format == "pdf"
            ? File(exports.Pdf(report), "application/pdf", "bagtrace-operations.pdf")
            : File(exports.Excel(report), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "bagtrace-operations.xlsx");
    }
}
