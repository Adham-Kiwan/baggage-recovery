using BaggageRecovery.Contracts;
using Microsoft.AspNetCore.SignalR;
using SkyBook.Web.Data;
using SkyBook.Web.Helpers;
using SkyBook.Web.Hubs;

namespace SkyBook.Web.Services.Realtime;

/// <summary>What the browser receives when a report's status changes (camelCase JSON). Display text is pre-computed
/// by the same helper the Razor views use, so a live update looks exactly like a reload.</summary>
public sealed record ReportStatusChangedNotification(
    Guid ReportId,
    string TagNumber,
    string Status,
    string StatusLabel,
    string BadgeClass,
    string Icon,
    string Hint,
    string? Note,
    string? ChangedBy,
    DateTime ChangedAtUtc,
    bool CanEdit,
    bool CanCancel);

/// <summary>Sends live updates to one passenger (all their open tabs) through <see cref="PassengerHub"/>.</summary>
public interface IPassengerNotifier
{
    /// <summary>Queues the push; it is sent only after the current DB transaction commits.</summary>
    void ReportStatusChangedAfterCommit(string userId, Guid reportId, string tagNumber, LostReportStatus status,
        string? note, string? changedBy, DateTime changedAtUtc);
}

public class PassengerNotifier(
    IHubContext<PassengerHub> hub,
    IAfterCommitActions afterCommit,
    ILogger<PassengerNotifier> logger) : IPassengerNotifier
{
    public void ReportStatusChangedAfterCommit(string userId, Guid reportId, string tagNumber, LostReportStatus status,
        string? note, string? changedBy, DateTime changedAtUtc)
    {
        var notification = new ReportStatusChangedNotification(
            reportId,
            tagNumber,
            status.ToString(),
            LostReportStatusDisplay.Label(status),
            LostReportStatusDisplay.BadgeClass(status),
            LostReportStatusDisplay.Icon(status),
            LostReportStatusDisplay.NextStepHint(status),
            note,
            changedBy,
            changedAtUtc,
            LostReportRules.CanEdit(status),
            LostReportRules.CanCancel(status));

        afterCommit.Enqueue(async () =>
        {
            // IHubContext is a singleton, so it's safe to use here even though the scope is about to end.
            await hub.Clients.Group(PassengerHub.GroupFor(userId))
                .SendAsync(PassengerHub.Events.ReportStatusChanged, notification);
            logger.LogInformation("Pushed status {Status} of report {ReportId} to user {UserId}", status, reportId, userId);
        });
    }
}
