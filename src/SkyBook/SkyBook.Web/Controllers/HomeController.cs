using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Models;
using SkyBook.Web.Models.ViewModels;

namespace SkyBook.Web.Controllers;

public class HomeController : Controller
{
    /// <summary>Landing page with the flight search form.</summary>
    public IActionResult Index() => View(new FlightSearchViewModel());

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
