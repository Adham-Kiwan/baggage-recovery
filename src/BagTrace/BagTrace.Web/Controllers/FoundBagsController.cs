using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Staff")]
public class FoundBagsController(IFoundBagService bags) : Controller
{
    public async Task<IActionResult> Index([FromQuery] FoundBagList filters, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
            filters.Bags = await bags.ListAsync(filters, cancellationToken);
        return View(filters);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
        => await bags.FindAsync(id, cancellationToken) is { } bag ? View(bag) : NotFound();

    [HttpGet]
    public IActionResult Create() => View(new FoundBagForm { FoundAtUtc = DateTime.UtcNow });

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(LocalBagPhotoStorage.MaxRequestBytes)]
    public async Task<IActionResult> Create(FoundBagForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(form);

        try
        {
            var id = await bags.CreateAsync(form, cancellationToken);
            TempData["Message"] = "Found bag registered.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (InvalidBagPhotoException ex)
        {
            ModelState.AddModelError(nameof(form.Photo), ex.Message);
            return View(form);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var bag = await bags.FindAsync(id, cancellationToken);
        if (bag is null)
            return NotFound();

        return View(new FoundBagForm
        {
            Location = bag.Location, FoundAtUtc = bag.FoundAtUtc, BagType = bag.BagType,
            Color = bag.Color, Brand = bag.Brand, TagNumber = bag.TagNumber, Marks = bag.Marks,
            Version = bag.Version, CurrentBag = bag
        });
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(LocalBagPhotoStorage.MaxRequestBytes)]
    public async Task<IActionResult> Edit(Guid id, FoundBagForm form, CancellationToken cancellationToken)
    {
        form.CurrentBag = await bags.FindAsync(id, cancellationToken);
        if (form.CurrentBag is null)
            return NotFound();
        if (!ModelState.IsValid)
            return View(form);

        try
        {
            var result = await bags.UpdateAsync(id, form, cancellationToken);
            if (result != FoundBagChange.Saved)
                return ChangeError(id, result);

            TempData["Message"] = "Found bag updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (InvalidBagPhotoException ex)
        {
            ModelState.AddModelError(nameof(form.Photo), ex.Message);
            return View(form);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => await bags.FindAsync(id, cancellationToken) is { } bag ? View(bag) : NotFound();

    [HttpPost, ActionName(nameof(Delete)), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id, string? version, CancellationToken cancellationToken)
    {
        var result = await bags.DeleteAsync(id, version, cancellationToken);
        if (result != FoundBagChange.Saved)
            return ChangeError(id, result);

        TempData["Message"] = "Found bag deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Photo(Guid id, CancellationToken cancellationToken)
    {
        var photo = await bags.OpenPhotoAsync(id, cancellationToken);
        if (photo is null)
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(photo.Content, photo.ContentType);
    }

    private IActionResult ChangeError(Guid id, FoundBagChange result)
    {
        if (result == FoundBagChange.Missing)
            return NotFound();

        TempData["Message"] = "This record changed. Review the latest details before trying again.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
