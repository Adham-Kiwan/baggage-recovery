using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

public class NotificationRepository(ApplicationDbContext db) : INotificationRepository
{
    public void Add(Notification notification) => db.Notifications.Add(notification);

    public Task<List<Notification>> ListForUserAsync(string userId, int take, CancellationToken ct = default) =>
        db.Notifications.AsNoTracking()
            .Include(n => n.Report!).ThenInclude(r => r.CheckedBag)
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc).ThenByDescending(n => n.Id)
            .Take(take)
            .ToListAsync(ct);

    public Task<int> CountUnreadAsync(string userId, CancellationToken ct = default) =>
        db.Notifications.CountAsync(n => n.UserId == userId && n.ReadAtUtc == null, ct);

    public Task<Notification?> GetForUserAsync(int id, string userId, CancellationToken ct = default) =>
        db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct);

    public Task<int> MarkAllReadAsync(string userId, DateTime readAtUtc, CancellationToken ct = default) =>
        db.Notifications
            .Where(n => n.UserId == userId && n.ReadAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAtUtc, readAtUtc), ct);
}
