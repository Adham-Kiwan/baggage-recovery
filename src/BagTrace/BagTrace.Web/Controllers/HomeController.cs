using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using BagTrace.Web.Models;
using Microsoft.AspNetCore.Authorization;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Staff")]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Cases() => View();

    [Authorize(Roles = "Admin,Manager")]
    public IActionResult Reports() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
