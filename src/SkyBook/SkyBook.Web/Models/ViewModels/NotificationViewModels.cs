namespace SkyBook.Web.Models.ViewModels;

/// <summary>One row on the notifications page (SB-18).</summary>
public class NotificationViewModel
{
    public int Id { get; init; }
    public Guid? ReportId { get; init; }
    public string? TagNumber { get; init; }
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public DateTime CreatedAtUtc { get; init; }
    public bool IsRead { get; init; }
}

public class NotificationsPageViewModel
{
    public List<NotificationViewModel> Items { get; init; } = [];
    public int UnreadCount { get; init; }

    /// <summary>The page shows the newest N; older ones are kept in the DB.</summary>
    public int Limit { get; init; }
}
