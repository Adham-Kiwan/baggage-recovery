using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Staff")]
public class FoundBagsController(IFoundBagService bags, IBagImageAnalyzer analyzer, IBagPhotoStorage photos) : Controller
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

        return View(BuildEditForm(bag));
    }

    [HttpPost, ValidateAntiForgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Analyze(Guid id, string? version, bool photoReviewed, CancellationToken ct)
    {
        var bag = await bags.FindAsync(id, ct);
        if (bag is null)
            return NotFound();
        if (!photoReviewed || version != bag.Version || bag.Status != FoundBagStatus.InStorage)
        {
            TempData["Message"] = "Review the current photo for passenger information before requesting analysis.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var form = BuildEditForm(bag);
        var photo = await bags.OpenPhotoAsync(id, ct);
        if (photo is not null)
        {
            await using var stream = photo.Content;
            if (await analyzer.AnalyzeAsync(photo, ct) is { } suggestion)
            {
                form.BagType = suggestion.BagType ?? form.BagType;
                form.Color = suggestion.Color ?? form.Color;
                form.Brand = suggestion.Brand ?? form.Brand;
                form.Marks = suggestion.Marks ?? form.Marks;
                form.SuggestionConfidence = suggestion.Confidence;
            }
        }

        if (form.SuggestionConfidence is null)
            ViewData["AnalysisMessage"] = "Photo analysis is unavailable. You can enter the bag details manually.";
        return View(nameof(Edit), form);
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(LocalBagPhotoStorage.MaxRequestBytes)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AnalyzeUpload(IFormFile? photo, bool photoReviewed, CancellationToken ct)
    {
        if (!photoReviewed || photo is null)
            return BadRequest(new { message = "Choose a photo and confirm that it contains no passenger information." });

        try
        {
            var image = await photos.OpenUploadAsync(photo, ct);
            await using var upload = image.Content;
            if (await analyzer.AnalyzeAsync(image, ct) is not { } suggestion)
                return UnprocessableEntity(new { message = "Photo analysis is unavailable. Continue with manual entry." });

            return Json(new { bagType = (int?)suggestion.BagType, suggestion.Color, suggestion.Brand, suggestion.Marks });
        }
        catch (InvalidBagPhotoException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private static FoundBagForm BuildEditForm(FoundBagDetails bag) => new()
    {
        Location = bag.Location, FoundAtUtc = bag.FoundAtUtc, BagType = bag.BagType,
        Color = bag.Color, Brand = bag.Brand, TagNumber = bag.TagNumber, Marks = bag.Marks,
        Version = bag.Version, CurrentBag = bag
    };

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
