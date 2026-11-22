using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

/// <summary>EF queries for notifications. Every method is scoped to one user id.</summary>
public interface INotificationRepository
{
    void Add(Notification notification);
    Task<List<Notification>> ListForUserAsync(string userId, int take, CancellationToken ct = default);
    Task<int> CountUnreadAsync(string userId, CancellationToken ct = default);
    Task<Notification?> GetForUserAsync(int id, string userId, CancellationToken ct = default);

    /// <summary>Marks all the user's unread notifications read in one UPDATE statement. Returns how many changed.</summary>
    Task<int> MarkAllReadAsync(string userId, DateTime readAtUtc, CancellationToken ct = default);
}
