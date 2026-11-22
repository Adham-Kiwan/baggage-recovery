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

    /// <summary>SB-20: friendly page for unhandled exceptions (UseExceptionHandler re-executes this). The exception is already logged.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => ErrorPage(StatusCodes.Status500InternalServerError);

    /// <summary>SB-20: friendly page for error status codes without a body (404, 403, 400…), via UseStatusCodePagesWithReExecute.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusCodePage(int code) => ErrorPage(code is >= 400 and < 600 ? code : 500);

    private ViewResult ErrorPage(int statusCode)
    {
        Response.StatusCode = statusCode; // keep the real status (a 404 page must still answer 404)
        return View("Error", new ErrorViewModel
        {
            StatusCode = statusCode,
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
