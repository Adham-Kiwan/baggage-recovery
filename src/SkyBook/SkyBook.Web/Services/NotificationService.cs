using SkyBook.Web.Data;
using SkyBook.Web.Helpers;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Repositories;
using SkyBook.Web.Services.Realtime;

namespace SkyBook.Web.Services;

public class NotificationService(
    INotificationRepository notifications,
    IPassengerNotifier notifier,
    IUnitOfWork unitOfWork) : INotificationService
{
    public const int PageSize = 50;

    public void Notify(PassengerAlert alert)
    {
        notifications.Add(new Notification
        {
            UserId = alert.UserId,
            ReportId = alert.ReportId,
            Title = TextClean.Truncate(alert.Title, 100)!,
            Message = TextClean.Truncate(alert.Message, 500)!,
            CreatedAtUtc = DateTime.UtcNow
        });
        // Same after-commit mechanism as the status pushes: the browser hears about it only once the row is committed,
        // and then re-fetches the unread count (so the bell always shows the database's number).
        notifier.PushAfterCommit(alert);
    }

    public async Task<NotificationsPageViewModel> GetMineAsync(string userId, CancellationToken ct = default)
    {
        var list = await notifications.ListForUserAsync(userId, PageSize, ct);
        return new NotificationsPageViewModel
        {
            Items = list.Select(n => new NotificationViewModel
            {
                Id = n.Id,
                ReportId = n.ReportId,
                TagNumber = n.Report?.CheckedBag?.TagNumber,
                Title = n.Title,
                Message = n.Message,
                CreatedAtUtc = n.CreatedAtUtc,
                IsRead = n.IsRead
            }).ToList(),
            UnreadCount = await notifications.CountUnreadAsync(userId, ct),
            Limit = PageSize
        };
    }

    public Task<int> CountUnreadAsync(string userId, CancellationToken ct = default) => notifications.CountUnreadAsync(userId, ct);

    public async Task<ServiceResult<Guid?>> MarkReadAsync(int id, string userId, CancellationToken ct = default)
    {
        var n = await notifications.GetForUserAsync(id, userId, ct);
        if (n is null) return ServiceResult<Guid?>.NotFound();
        if (n.ReadAtUtc is null)
        {
            n.ReadAtUtc = DateTime.UtcNow;
            await unitOfWork.SaveChangesAsync(ct);
        }
        return ServiceResult<Guid?>.Ok(n.ReportId);
    }

    public Task<int> MarkAllReadAsync(string userId, CancellationToken ct = default) =>
        notifications.MarkAllReadAsync(userId, DateTime.UtcNow, ct);
}
