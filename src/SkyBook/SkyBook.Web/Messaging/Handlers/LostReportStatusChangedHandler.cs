using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Messaging.Handlers;
using SkyBook.Web.Helpers;
using SkyBook.Web.Services;
using SkyBook.Web.Services.Realtime;

namespace SkyBook.Web.Messaging.Handlers;

/// <summary>
/// SB-12: BagTrace staff moved a lost report to a new status. The rules live in the service; this class only logs the
/// outcome and alerts the passenger (live push after commit, SB-13). It runs inside the inbox consumer's transaction
/// (with the duplicate check), so it never calls SaveChanges.
/// Expected "can't apply" cases (unknown id, final report, stale message) complete normally instead of throwing:
/// a retry could never make them succeed, so throwing would only push the message into the DLQ after 3 retries.
/// Real failures (DB down, concurrency conflict) DO throw and are retried by the library.
/// </summary>
public class LostReportStatusChangedHandler(
    ILostBagReportService reportService,
    INotificationService notifications,
    ILogger<LostReportStatusChangedHandler> logger) : IMessageHandler<LostReportStatusChanged>
{
    public async Task HandleAsync(LostReportStatusChanged message, CancellationToken cancellationToken)
    {
        var result = await reportService.ApplyStatusChangeAsync(message, cancellationToken);

        if (result.Applied)
        {
            logger.LogInformation("Report {ReportId}: {Previous} -> {NewStatus} (message {MessageId})",
                message.ReportId, result.PreviousStatus, message.NewStatus, message.MessageId);
            var label = LostReportStatusDisplay.Label(message.NewStatus);
            notifications.Notify(new PassengerAlert(result.OwnerUserId!, message.ReportId, result.TagNumber ?? "",
                message.NewStatus, $"Status: {label}",
                string.IsNullOrWhiteSpace(message.Note) ? LostReportStatusDisplay.NextStepHint(message.NewStatus) : message.Note.Trim()));
            return;
        }

        ReportMessageLog.Ignored(logger, nameof(LostReportStatusChanged), message.ReportId, message.MessageId, result,
            $"status {message.NewStatus} from {message.OccurredAtUtc:o}");
    }
}
