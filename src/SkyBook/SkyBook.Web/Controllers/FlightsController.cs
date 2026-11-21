using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Services;

namespace SkyBook.Web.Controllers;

/// <summary>Admin flight management. Thin: validation via DataAnnotations, rules in IFlightService.</summary>
[Authorize(Roles = "Admin")]
public class FlightsController(IFlightService flightService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await flightService.ListAsync(ct));

    public IActionResult Create()
    {
        // Sensible defaults: tomorrow 08:00 UTC, 3-hour flight.
        var departure = DateTime.UtcNow.Date.AddDays(1).AddHours(8);
        return View(new FlightFormViewModel { DepartureUtc = departure, ArrivalUtc = departure.AddHours(3), Capacity = 180 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FlightFormViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(form);

        var result = await flightService.CreateAsync(form, ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(form);
        }
        TempData["Success"] = $"Flight {form.FlightNumber.ToUpperInvariant()} created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var form = await flightService.GetFormAsync(id, ct);
        return form is null ? NotFound() : View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FlightFormViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(form);

        var result = await flightService.UpdateAsync(id, form, ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            form.BookedSeats = (await flightService.GetFormAsync(id, ct))?.BookedSeats ?? 0;
            return View(form);
        }
        TempData["Success"] = $"Flight {form.FlightNumber.ToUpperInvariant()} updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var flight = await flightService.GetAsync(id, ct);
        return flight is null ? NotFound() : View(flight);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct)
    {
        var result = await flightService.DeleteAsync(id, ct);
        if (result.Succeeded) TempData["Success"] = "Flight deleted.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }
}
