using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Models.ViewModels;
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

    /// <summary>Checks in one bag from the trip page. Invalid input re-renders the page with the errors.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckInBag([Bind(Prefix = "NewBag")] BagCheckInViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await bookingService.CheckInBagAsync(form, UserId, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Bag checked in. Your tag number is {result.Value}.";
                return RedirectToAction(nameof(Details), new { id = form.BookingId });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        var trip = await bookingService.GetMyTripAsync(form.BookingId, UserId, ct);
        if (trip is null) return NotFound();
        trip.NewBag = form; // keep what the passenger typed
        return View(nameof(Details), trip);
    }
}
