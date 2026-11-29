using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin")]
public class StaffController(IStaffAccountService accounts) : Controller
{
    private string ActorId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
        => View(await accounts.ListAsync(cancellationToken));

    [HttpGet]
    public IActionResult Create() => View(new StaffCreateForm { Role = "Staff" });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StaffCreateForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(form);

        var result = await accounts.CreateAsync(form, cancellationToken);
        if (result.Succeeded)
        {
            TempData["Message"] = "Staff account created.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError("", error.Description);
        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] string id)
    {
        var account = await accounts.FindAsync(id);
        if (account is null)
            return NotFound();

        return View(new StaffEditForm
        {
            FullName = account.FullName, Email = account.Email, Role = account.Role, IsCurrentUser = id == ActorId
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] string id, StaffEditForm form, CancellationToken cancellationToken)
    {
        form.IsCurrentUser = id == ActorId;
        if (!ModelState.IsValid)
            return View(form);

        var result = await accounts.UpdateAsync(id, ActorId, form, cancellationToken);
        if (result is null)
            return NotFound();
        if (result.Succeeded)
        {
            TempData["Message"] = "Staff account updated.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError("", error.Description);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate([FromRoute] string id, CancellationToken cancellationToken)
    {
        var result = await accounts.DeactivateAsync(id, ActorId, cancellationToken);
        if (result is null)
            return NotFound();

        TempData["Message"] = result.Succeeded
            ? "Staff account deactivated."
            : string.Join(" ", result.Errors.Select(error => error.Description));
        return RedirectToAction(nameof(Index));
    }
}
