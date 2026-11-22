using BaggageRecovery.Contracts;
using Microsoft.AspNetCore.SignalR;
using SkyBook.Web.Data;
using SkyBook.Web.Helpers;
using SkyBook.Web.Hubs;

namespace SkyBook.Web.Services.Realtime;

/// <summary>
/// Something happened to one of a passenger's reports (status change, question, quote, delivery, closed).
/// The same data becomes the stored Notification (SB-18) and the live push.
/// </summary>
public sealed record PassengerAlert(
    string UserId,
    Guid ReportId,
    string TagNumber,
    LostReportStatus Status,
    string Title,
    string Message);

/// <summary>
/// What the browser receives (camelCase JSON). It is only a "something changed" signal plus the toast text and the
/// badge for list pages: the open report page re-fetches its live section from the server (SB-24), so the server-side
/// rules stay the only source of truth for what the page shows (buttons, question form, quote, timeline).
/// </summary>
public sealed record ReportUpdatedPush(
    Guid ReportId,
    string TagNumber,
    string Title,
    string Message,
    string Status,
    string StatusLabel,
    string BadgeClass,
    string Icon,
    bool NeedsAction);

/// <summary>Sends live updates to one passenger (all their open tabs) through <see cref="PassengerHub"/>.</summary>
public interface IPassengerNotifier
{
    /// <summary>Queues the push; it is sent only after the current DB transaction commits (dropped on rollback).</summary>
    void PushAfterCommit(PassengerAlert alert);
}

public class PassengerNotifier(
    IHubContext<PassengerHub> hub,
    IAfterCommitActions afterCommit,
    ILogger<PassengerNotifier> logger) : IPassengerNotifier
{
    public void PushAfterCommit(PassengerAlert alert)
    {
        var push = new ReportUpdatedPush(
            alert.ReportId,
            alert.TagNumber,
            alert.Title,
            alert.Message,
            alert.Status.ToString(),
            LostReportStatusDisplay.Label(alert.Status),
            LostReportStatusDisplay.BadgeClass(alert.Status),
            LostReportStatusDisplay.Icon(alert.Status),
            LostReportStatusDisplay.NeedsPassengerAction(alert.Status));

        afterCommit.Enqueue(async () =>
        {
            // IHubContext is a singleton, so it's safe to use here even though the scope is about to end.
            await hub.Clients.Group(PassengerHub.GroupFor(alert.UserId))
                .SendAsync(PassengerHub.Events.ReportUpdated, push);
            logger.LogInformation("Pushed \"{Title}\" for report {ReportId} to user {UserId}", alert.Title, alert.ReportId, alert.UserId);
        });
    }
}
