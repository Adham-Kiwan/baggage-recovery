using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SkyBook.Web.Services;

namespace SkyBook.Web.ViewComponents;

/// <summary>SB-18: navbar bell with the unread count (rendered on page load; kept current by passenger-live.js).</summary>
public class NotificationBellViewComponent(INotificationService notificationService) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        var count = userId is null ? 0 : await notificationService.CountUnreadAsync(userId, HttpContext.RequestAborted);
        return View(count);
    }
}
