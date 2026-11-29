using BagTrace.Web.Models;
using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Staff")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CasesController(ICaseService cases, UserManager<ApplicationUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] CaseSearch search, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
            search.Cases = await cases.SearchAsync(search, cancellationToken);
        return View(search);
    }

    [HttpGet]
    public async Task<IActionResult> ListFragment([FromQuery] CaseSearch search, CancellationToken cancellationToken)
        => ModelState.IsValid
            ? PartialView("_CaseRows", await cases.SearchAsync(search, cancellationToken))
            : BadRequest();

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
        => await cases.ReadAsync(id, cancellationToken) is { } item ? View(item) : NotFound();

    [HttpGet]
    public async Task<IActionResult> DetailsFragment(Guid id, CancellationToken cancellationToken)
        => await cases.ReadAsync(id, cancellationToken) is { } item ? PartialView("_CaseDetails", item) : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(Guid id, [Bind(Prefix = "Change")] CaseStatusForm form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return await StatusErrorAsync(id, "Choose a valid status and keep the note within 500 characters.",
                StatusCodes.Status400BadRequest, cancellationToken);

        var staff = await users.GetUserAsync(User);
        if (staff is not { IsActive: true })
            return Forbid();

        var actor = string.IsNullOrWhiteSpace(staff.FullName) ? staff.UserName ?? staff.Id : staff.FullName;
        var result = await cases.ChangeStatusAsync(id, form, actor, cancellationToken);
        return result switch
        {
            CaseStatusResult.Missing => NotFound(),
            CaseStatusResult.Stale => await StatusErrorAsync(id, "The case changed. Review the current status and try again.",
                StatusCodes.Status409Conflict, cancellationToken),
            CaseStatusResult.InvalidTransition => await StatusErrorAsync(id, "That transition is unavailable for the current status.",
                StatusCodes.Status422UnprocessableEntity, cancellationToken),
            _ => RedirectToAction(nameof(Details), new { id })
        };
    }

    private async Task<IActionResult> StatusErrorAsync(Guid id, string message, int statusCode, CancellationToken cancellationToken)
    {
        var item = await cases.ReadAsync(id, cancellationToken);
        if (item is null)
            return NotFound();

        ModelState.Clear();
        ViewData["StatusError"] = message;
        Response.StatusCode = statusCode;
        return View(nameof(Details), item);
    }
}
