namespace SkyBook.Web.Models.Entities;

/// <summary>
/// SB-18: an in-app notification for one passenger. Created by the message handlers, in the SAME transaction as the
/// change they announce (so there is never a notification for a change that was rolled back, or a change without one).
/// </summary>
public class Notification
{
    public int Id { get; set; }

    /// <summary>The passenger who sees it. Every query filters on it.</summary>
    public string UserId { get; set; } = "";

    /// <summary>The report it is about (the "open" link).</summary>
    public Guid? ReportId { get; set; }
    public LostBagReport? Report { get; set; }

    public string Title { get; set; } = "";
    public string Message { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Null = unread.</summary>
    public DateTime? ReadAtUtc { get; set; }

    public bool IsRead => ReadAtUtc is not null;
}
