using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using BagTrace.Web.Models;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.Authorization;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Staff")]
public class HomeController(ICaseService cases) : Controller
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
        => View(await cases.ReadDashboardAsync(cancellationToken));

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DashboardFragment(CancellationToken cancellationToken)
        => PartialView("_DashboardCases", await cases.ReadDashboardAsync(cancellationToken));

    [HttpGet]
    public IActionResult Cases() => RedirectToAction("Index", "Cases");

    [Authorize(Roles = "Admin,Manager")]
    public IActionResult Reports() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
