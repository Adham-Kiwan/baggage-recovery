using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Services;

namespace SkyBook.Web.Controllers;

/// <summary>SB-18: the passenger's notifications page + the unread count used by the navbar bell.</summary>
[Authorize(Roles = "Passenger")]
public class NotificationsController(INotificationService notificationService) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(CancellationToken ct) => View(await notificationService.GetMineAsync(UserId, ct));

    /// <summary>The list alone, re-fetched by the page after a live push.</summary>
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        return PartialView("_NotificationList", await notificationService.GetMineAsync(UserId, ct));
    }

    /// <summary>Called by passenger-live.js after every push: the bell shows the count from the database.</summary>
    [HttpGet]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        return Json(new { unread = await notificationService.CountUnreadAsync(UserId, ct) });
    }

    /// <summary>Marks one notification read; with open=true it then opens the report it is about.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id, bool open, CancellationToken ct)
    {
        var result = await notificationService.MarkReadAsync(id, UserId, ct);
        if (result.IsNotFound) return NotFound(); // another passenger's notification id
        if (open && result.Value is { } reportId) return RedirectToAction("Details", "LostBags", new { id = reportId });
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var count = await notificationService.MarkAllReadAsync(UserId, ct);
        TempData["Success"] = count == 0 ? "No unread notifications." : $"Marked {count} notification{(count == 1 ? "" : "s")} as read.";
        return RedirectToAction(nameof(Index));
    }
}
