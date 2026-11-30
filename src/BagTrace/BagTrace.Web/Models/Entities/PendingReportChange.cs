using BaggageRecovery.Contracts;

namespace BagTrace.Web.Models.Entities;

/// <summary>The latest passenger edit and withdrawal received before the full report.</summary>
public class PendingReportChange
{
    public Guid ReportId { get; set; }
    public DateTime? EditedAtUtc { get; set; }
    public BagType BagType { get; set; }
    public string? Color { get; set; }
    public string? Brand { get; set; }
    public string? Description { get; set; }
    public string? LastSeenLocation { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }
}
