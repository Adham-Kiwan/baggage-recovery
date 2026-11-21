using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Services;

namespace SkyBook.Web.Controllers;

/// <summary>The passenger's own trips: book, list, details, cancel. Every call passes the current user id to the service.</summary>
[Authorize(Roles = "Passenger")]
public class TripsController(IBookingService bookingService) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>"My Trips".</summary>
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await bookingService.GetMyTripsAsync(UserId, ct));

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var trip = await bookingService.GetMyTripAsync(id, UserId, ct);
        return trip is null ? NotFound() : View(trip); // someone else's booking id also gives 404
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int flightId, string? returnUrl, CancellationToken ct)
    {
        var result = await bookingService.BookAsync(flightId, UserId, ct);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Search");
        }
        TempData["Success"] = "Your seat is booked. You can now check in your bags.";
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var result = await bookingService.CancelAsync(id, UserId, ct);
        if (result.Succeeded) TempData["Success"] = "Your booking has been cancelled.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
