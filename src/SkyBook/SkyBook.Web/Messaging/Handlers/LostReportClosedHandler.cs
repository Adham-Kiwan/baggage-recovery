using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Messaging.Handlers;
using SkyBook.Web.Services;
using SkyBook.Web.Services.Realtime;

namespace SkyBook.Web.Messaging.Handlers;

/// <summary>SB-17: BagTrace closed the case. The report becomes Closed (read-only) with its resolution; live alert after commit.</summary>
public class LostReportClosedHandler(
    ILostBagReportService reportService,
    INotificationService notifications,
    ILogger<LostReportClosedHandler> logger) : IMessageHandler<LostReportClosed>
{
    public async Task HandleAsync(LostReportClosed message, CancellationToken cancellationToken)
    {
        var result = await reportService.ApplyClosedAsync(message, cancellationToken);
        if (!result.Applied)
        {
            ReportMessageLog.Ignored(logger, nameof(LostReportClosed), message.ReportId, message.MessageId, result,
                $"resolution {message.Resolution}");
            return;
        }

        logger.LogInformation("Report {ReportId}: {Previous} -> Closed ({Resolution}) (message {MessageId})",
            message.ReportId, result.PreviousStatus, message.Resolution, message.MessageId);
        notifications.Notify(new PassengerAlert(result.OwnerUserId!, message.ReportId, result.TagNumber ?? "",
            result.CurrentStatus!.Value, "Case closed", result.Detail!));
    }
}
