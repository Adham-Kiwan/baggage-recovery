using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Messaging.Handlers;
using SkyBook.Web.Services;
using SkyBook.Web.Services.Realtime;

namespace SkyBook.Web.Messaging.Handlers;

/// <summary>
/// SB-12: BagTrace staff moved a lost report to a new status. The rules live in the service; this class only logs the
/// outcome and queues the live SignalR push (SB-13). It runs inside the inbox consumer's transaction (with the duplicate check), so it never calls SaveChanges.
/// Expected "can't apply" cases (unknown id, final report, stale message) complete normally instead of throwing:
/// a retry could never make them succeed, so throwing would only push the message into the DLQ after 3 retries.
/// Real failures (DB down, concurrency conflict) DO throw and are retried by the library.
/// </summary>
public class LostReportStatusChangedHandler(
    ILostBagReportService reportService,
    IPassengerNotifier notifier,
    ILogger<LostReportStatusChangedHandler> logger) : IMessageHandler<LostReportStatusChanged>
{
    public async Task HandleAsync(LostReportStatusChanged message, CancellationToken cancellationToken)
    {
        var result = await reportService.ApplyStatusChangeAsync(message, cancellationToken);

        switch (result.Outcome)
        {
            case StatusChangeOutcome.Applied:
                logger.LogInformation("Report {ReportId}: {Previous} -> {NewStatus} (message {MessageId})",
                    message.ReportId, result.PreviousStatus, message.NewStatus, message.MessageId);
                // SB-13: live update for the report's owner only. Queued, and sent after the library commits.
                notifier.ReportStatusChangedAfterCommit(result.OwnerUserId!, message.ReportId, result.TagNumber ?? "",
                    message.NewStatus, message.Note, message.ChangedBy, result.ChangedAtUtc ?? message.OccurredAtUtc);
                break;
            case StatusChangeOutcome.UnknownReport:
                logger.LogWarning("Ignored status change {NewStatus} for unknown report {ReportId} (message {MessageId})",
                    message.NewStatus, message.ReportId, message.MessageId);
                break;
            case StatusChangeOutcome.ReportIsFinal:
                logger.LogWarning("Ignored status change {NewStatus} for report {ReportId}: it is already {Status} (message {MessageId})",
                    message.NewStatus, message.ReportId, result.PreviousStatus, message.MessageId);
                break;
            case StatusChangeOutcome.Stale:
                logger.LogWarning("Ignored stale status change {NewStatus} for report {ReportId} from {OccurredAt:o} (message {MessageId})",
                    message.NewStatus, message.ReportId, message.OccurredAtUtc, message.MessageId);
                break;
            case StatusChangeOutcome.NotAllowed:
                logger.LogWarning("Ignored status change to {NewStatus} for report {ReportId}: BagTrace may not set it (message {MessageId})",
                    message.NewStatus, message.ReportId, message.MessageId);
                break;
        }
    }
}
