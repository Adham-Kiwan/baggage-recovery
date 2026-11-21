using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Messaging.Handlers;
using SkyBook.Web.Services;
using SkyBook.Web.Services.Realtime;

namespace SkyBook.Web.Messaging.Handlers;

/// <summary>SB-17: courier progress. Stored as a timeline entry + delivery update; the passenger is alerted live after commit.</summary>
public class DeliveryStatusChangedHandler(
    IDeliveryService deliveryService,
    INotificationService notifications,
    ILogger<DeliveryStatusChangedHandler> logger) : IMessageHandler<DeliveryStatusChanged>
{
    public async Task HandleAsync(DeliveryStatusChanged message, CancellationToken cancellationToken)
    {
        var result = await deliveryService.ApplyDeliveryStatusAsync(message, cancellationToken);
        if (!result.Applied)
        {
            ReportMessageLog.Ignored(logger, nameof(DeliveryStatusChanged), message.ReportId, message.MessageId, result,
                $"delivery {message.DeliveryId} {message.Status}");
            return;
        }

        logger.LogInformation("Report {ReportId}: delivery {DeliveryId} {Status} (message {MessageId})",
            message.ReportId, message.DeliveryId, message.Status, message.MessageId);
        notifications.Notify(new PassengerAlert(result.OwnerUserId!, message.ReportId, result.TagNumber ?? "",
            result.CurrentStatus!.Value, "Delivery update", result.Detail!));
    }
}
