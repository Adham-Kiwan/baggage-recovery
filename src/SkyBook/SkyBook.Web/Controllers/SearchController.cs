using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Services;

namespace SkyBook.Web.Controllers;

/// <summary>Public flight search (anyone can search; booking requires the Passenger role).</summary>
public class SearchController(IFlightService flightService, IBookingService bookingService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(FlightSearchViewModel search, CancellationToken ct)
    {
        var results = ModelState.IsValid ? await flightService.SearchAsync(search, ct) : [];
        var booked = User.IsInRole("Passenger")
            ? await bookingService.GetMyBookedFlightIdsAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct)
            : [];
        return View(new SearchResultsViewModel { Search = search, Results = results, MyBookedFlightIds = booked });
    }
}
