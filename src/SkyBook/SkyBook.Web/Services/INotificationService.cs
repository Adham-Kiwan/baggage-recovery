using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Services.Realtime;

namespace SkyBook.Web.Services;

/// <summary>SB-18: in-app notifications for passengers.</summary>
public interface INotificationService
{
    /// <summary>
    /// Called by message handlers: adds a Notification row to the CURRENT unit of work (committed by the inbox consumer
    /// together with the change it announces) and queues the live push, which is sent only after that commit.
    /// </summary>
    void Notify(PassengerAlert alert);

    Task<NotificationsPageViewModel> GetMineAsync(string userId, CancellationToken ct = default);
    Task<int> CountUnreadAsync(string userId, CancellationToken ct = default);

    /// <summary>Marks one of the user's notifications read. Returns its report id (to open it). NotFound if not theirs.</summary>
    Task<ServiceResult<Guid?>> MarkReadAsync(int id, string userId, CancellationToken ct = default);

    Task<int> MarkAllReadAsync(string userId, CancellationToken ct = default);
}
