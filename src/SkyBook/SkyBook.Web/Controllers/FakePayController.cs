using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Services.Payments;

namespace SkyBook.Web.Controllers;

/// <summary>
/// SB-16: FakePay, a hosted-checkout style dummy gateway (its own layout and branding, like being sent to a payment
/// provider). The transaction was already created by SkyBook; these pages only collect the card and show the result.
/// Thin on purpose: the rules live in <see cref="IPaymentService"/>. Another passenger's transaction id → 404.
/// </summary>
[Authorize(Roles = "Passenger")]
public class FakePayController(IPaymentService paymentService) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Checkout(string id, CancellationToken ct)
    {
        var result = await paymentService.GetCheckoutAsync(id, UserId, ct);
        if (result.IsNotFound) return NotFound();
        NoStore();
        return View(result.Value);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(string id, [Bind(Prefix = "Card")] FakePayCardFormViewModel card, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var page = await paymentService.GetCheckoutAsync(id, UserId, ct);
            if (page.IsNotFound) return NotFound();
            // Never send the card number or CVC back to the browser: blank what was typed (the errors are kept).
            ForgetTypedValue("Card.CardNumber");
            ForgetTypedValue("Card.Cvc");
            NoStore();
            return View(page.Value);
        }

        var pay = await paymentService.PayAsync(id, card, UserId, ct);
        if (pay.IsNotFound) return NotFound();
        return RedirectToAction(nameof(Result), new { id }); // Post/Redirect/Get: a refresh shows the result, it doesn't resubmit
    }

    [HttpGet]
    public async Task<IActionResult> Result(string id, CancellationToken ct)
    {
        var result = await paymentService.GetResultAsync(id, UserId, ct);
        if (result.IsNotFound) return NotFound();
        if (result.Value!.Status == Models.Entities.PaymentStatus.Pending)
        {
            // Our submit lost a race (e.g. the report changed at the same moment): nothing was charged or saved.
            TempData["Error"] = "The payment was not completed. Please try again.";
            return RedirectToAction(nameof(Checkout), new { id });
        }
        NoStore();
        return View(result.Value);
    }

    /// <summary>After a decline: start a new attempt for the same quote and address.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retry(string id, CancellationToken ct)
    {
        var result = await paymentService.RetryAsync(id, UserId, ct);
        if (result.IsNotFound) return NotFound();
        if (result.Succeeded) return RedirectToAction(nameof(Checkout), new { id = result.Value });
        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Result), new { id });
    }

    private void ForgetTypedValue(string key) => ModelState.SetModelValue(key, new ValueProviderResult(string.Empty), string.Empty);

    private void NoStore() => Response.Headers.CacheControl = "no-store";
}
