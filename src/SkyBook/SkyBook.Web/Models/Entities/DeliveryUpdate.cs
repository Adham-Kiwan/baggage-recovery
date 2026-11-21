using BaggageRecovery.Contracts;

namespace SkyBook.Web.Models.Entities;

/// <summary>
/// SB-17: one courier progress update from BagTrace (<c>DeliveryStatusChanged</c>). Kept as a list: the "current" delivery
/// status is simply the update with the newest BagTrace time, so an update arriving late (retry) can't overwrite a newer one.
/// </summary>
public class DeliveryUpdate
{
    public int Id { get; set; }

    public Guid ReportId { get; set; }
    public LostBagReport? Report { get; set; }

    /// <summary>BagTrace's delivery id.</summary>
    public Guid DeliveryId { get; set; }

    public DeliveryStatus Status { get; set; }
    public string? CourierName { get; set; }
    public string? Note { get; set; }

    /// <summary>BagTrace's OccurredAtUtc (capped to now).</summary>
    public DateTime OccurredAtUtc { get; set; }

    public Guid MessageId { get; set; }
}
