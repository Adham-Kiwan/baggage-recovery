using BagTrace.Web.Models;
using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Staff")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CasesController(ICaseService cases, UserManager<ApplicationUser> users, ICaseRecoveryService recovery) : Controller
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

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Decide(Guid id, MatchForm form, CancellationToken ct)
        => RecoverAsync(id, recovery.DecideAsync, form, ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Ask(Guid id, [Bind(Prefix = "QuestionForm")] VerificationQuestionForm form, CancellationToken ct)
        => RecoverAsync(id, recovery.AskAsync, form, ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Review(Guid id, VerificationReviewForm form, CancellationToken ct)
        => RecoverAsync(id, recovery.ReviewAsync, form, ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Quote(Guid id, [Bind(Prefix = "QuoteForm")] DeliveryQuoteForm form, CancellationToken ct)
        => RecoverAsync(id, recovery.QuoteAsync, form, ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Fulfill(Guid id, FulfillmentForm form, CancellationToken ct)
        => RecoverAsync(id, recovery.FulfillAsync, form, ct);

    /// <summary>BT-21 (D-015): only a Manager/Admin may close a delivered case without the passenger's confirmation.</summary>
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Manager")]
    public Task<IActionResult> CloseDelivery(Guid id, [Bind(Prefix = "CloseForm")] CloseDeliveryForm form, CancellationToken ct)
        => RecoverAsync(id, recovery.CloseDeliveryAsync, form, ct);

    private async Task<IActionResult> RecoverAsync<T>(Guid id,
        Func<Guid, T, string, CancellationToken, Task<CaseStatusResult>> action, T form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await StatusErrorAsync(id, "Check the required fields and their limits.", StatusCodes.Status400BadRequest, ct);

        var staff = await users.GetUserAsync(User);
        if (staff is not { IsActive: true })
            return Forbid();

        var actor = string.IsNullOrWhiteSpace(staff.FullName) ? staff.UserName ?? staff.Id : staff.FullName;
        return await action(id, form, actor, ct) switch
        {
            CaseStatusResult.Missing => NotFound(),
            CaseStatusResult.Saved => RedirectToAction(nameof(Details), new { id }),
            _ => await StatusErrorAsync(id, "This action is unavailable or the values are invalid. Review the current case details.",
                StatusCodes.Status422UnprocessableEntity, ct)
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
