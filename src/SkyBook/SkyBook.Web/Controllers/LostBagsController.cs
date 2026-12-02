using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Services;
using SkyBook.Web.Services.Payments;

namespace SkyBook.Web.Controllers;

/// <summary>
/// The passenger's lost-bag reports: report, follow, edit, cancel. Thin on purpose: every rule lives in
/// <see cref="ILostBagReportService"/>, which receives the current user id so a passenger only ever sees their own reports.
/// </summary>
[Authorize(Roles = "Passenger")]
public class LostBagsController(
    ILostBagReportService reportService,
    IVerificationService verificationService,
    IPaymentService paymentService) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>"Lost Bags": the passenger's reports (SB-11).</summary>
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await reportService.GetMyReportsAsync(UserId, ct));

    /// <summary>
    /// Step 1 (no bagId): choose which checked bag is missing. Step 2 (bagId): the report form, pre-filled from check-in.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Create(Guid? bagId, CancellationToken ct)
    {
        if (bagId is null) return View("ChooseBag", await reportService.GetReportableBagsAsync(UserId, ct));

        var result = await reportService.GetNewReportFormAsync(bagId.Value, UserId, ct);
        if (result.IsNotFound) return NotFound();
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Create), new { bagId = (Guid?)null });
        }
        return View(result.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReportLostBagViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await reportService.CreateAsync(form, UserId, ct);
            if (result.IsNotFound) return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Your report was sent to the airport baggage team. You can follow it here.";
                return RedirectToAction(nameof(Details), new { id = result.Value });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        if ((await reportService.FillBagInfoAsync(form, UserId, ct)).IsNotFound) return NotFound();
        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var result = await reportService.GetEditFormAsync(id, UserId, ct);
        if (result.IsNotFound) return NotFound();
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }
        return View(result.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditLostBagReportViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await reportService.UpdateAsync(form, UserId, ct);
            if (result.IsNotFound) return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Your report was updated and the baggage team has been informed.";
                return RedirectToAction(nameof(Details), new { id = form.ReportId });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        if ((await reportService.FillBagInfoAsync(form, UserId, ct)).IsNotFound) return NotFound();
        return View(form);
    }

    /// <summary>Cancels the report (allowed before Paid). The form lives on the report page.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel([Bind(Prefix = "Cancel")] CancelLostBagReportViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = form.ReportId });
        }

        var result = await reportService.CancelAsync(form, UserId, ct);
        if (result.IsNotFound) return NotFound();
        if (result.Succeeded) TempData["Success"] = "Your report was cancelled and the baggage team has been informed.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id = form.ReportId });
    }

    /// <summary>Report tracking page: status badge, next-step hint, timeline (SB-11), updated live by SignalR (SB-13).</summary>
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var report = await reportService.GetMyReportAsync(id, UserId, ct);
        return report is null ? NotFound() : View(report); // someone else's report id also gives 404
    }

    /// <summary>
    /// SB-24: the live part of the report page as an HTML fragment. After any SignalR push the page re-fetches this,
    /// so what the page shows (buttons, question form, quote, timeline) always comes from the server-side rules.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Live(Guid id, CancellationToken ct)
    {
        var report = await reportService.GetMyReportAsync(id, UserId, ct);
        if (report is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        return PartialView("_ReportLive", report);
    }

    /// <summary>SB-14: answer the ownership question (once). Publishes VerificationAnswered.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Answer([Bind(Prefix = "AnswerForm")] AnswerVerificationViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await verificationService.AnswerAsync(form, UserId, ct);
            if (result.IsNotFound) return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Answer sent. The baggage team will review it and update your report.";
                return RedirectToAction(nameof(Details), new { id = form.ReportId });
            }
            // A rule refusal (already answered, replaced, closed): the form may not even be on the page any more,
            // so show the reason as a page message instead of next to the field.
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Details), new { id = form.ReportId });
        }
        return await RedisplayDetailsAsync(form.ReportId, vm => vm.AnswerForm = form, ct);
    }

    /// <summary>
    /// SB-26: the passenger chooses airport pickup or home delivery (with the address) after verification.
    /// Publishes CollectionMethodChosen so BagTrace prepares the pickup or prices the delivery for that address.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChooseCollection([Bind(Prefix = "CollectionForm")] ChooseCollectionViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await reportService.ChooseCollectionAsync(form, UserId, ct);
            if (result.IsNotFound) return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = form.Method == BaggageRecovery.Contracts.CollectionMethod.AirportPickup
                    ? "Thanks! The baggage team will bring your bag to the airport desk and tell you when it's ready."
                    : "Thanks! The baggage team will send you a delivery quote for your address.";
                return RedirectToAction(nameof(Details), new { id = form.ReportId });
            }
            TempData["Error"] = result.Error; // already chosen, not verified yet, closed: the form may be gone
            return RedirectToAction(nameof(Details), new { id = form.ReportId });
        }
        return await RedisplayDetailsAsync(form.ReportId, vm => vm.CollectionForm = form, ct);
    }

    /// <summary>SB-27: the passenger confirms the delivered bag arrived. BagTrace then closes the case.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmReceipt(ConfirmReceiptViewModel form, CancellationToken ct)
    {
        var result = await reportService.ConfirmReceiptAsync(form, UserId, ct);
        if (result.IsNotFound) return NotFound();
        if (result.Succeeded) TempData["Success"] = "Thank you for confirming. The baggage team will close your case.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id = form.ReportId });
    }

    /// <summary>SB-27: the passenger reports a problem with a bag marked delivered. The case stays open.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportDeliveryProblem([Bind(Prefix = "ProblemForm")] DeliveryProblemViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await reportService.ReportDeliveryProblemAsync(form, UserId, ct);
            if (result.IsNotFound) return NotFound();
            if (result.Succeeded) TempData["Success"] = "Problem reported. The baggage team will contact you.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Details), new { id = form.ReportId });
        }
        return await RedisplayDetailsAsync(form.ReportId, vm => vm.ProblemForm = form, ct);
    }

    /// <summary>
    /// SB-15/16: "Pay for home delivery". Creates a Pending FakePay transaction (amount from the stored quote, address from
    /// the collection choice) and sends the passenger to the FakePay checkout page.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PayDelivery([Bind(Prefix = "DeliveryForm")] DeliveryFormViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await paymentService.StartAsync(form, UserId, ct);
            if (result.IsNotFound) return NotFound();
            if (result.Succeeded) return RedirectToAction("Checkout", "FakePay", new { id = result.Value });
            TempData["Error"] = result.Error; // quote expired/replaced, already paid…: the quote card may be gone
            return RedirectToAction(nameof(Details), new { id = form.ReportId });
        }
        return await RedisplayDetailsAsync(form.ReportId, vm => vm.DeliveryForm = form, ct);
    }

    /// <summary>Shows the report page again with a posted form and its validation errors (server-side validation).</summary>
    private async Task<IActionResult> RedisplayDetailsAsync(Guid reportId, Action<LostBagReportDetailsViewModel> keepForm, CancellationToken ct)
    {
        var report = await reportService.GetMyReportAsync(reportId, UserId, ct);
        if (report is null) return NotFound();
        keepForm(report);
        return View(nameof(Details), report);
    }
}
