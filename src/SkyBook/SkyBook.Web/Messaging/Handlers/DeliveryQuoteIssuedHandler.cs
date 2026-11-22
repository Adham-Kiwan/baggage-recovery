using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Messaging.Handlers;
using SkyBook.Web.Services;
using SkyBook.Web.Services.Realtime;

namespace SkyBook.Web.Messaging.Handlers;

/// <summary>
/// SB-15: BagTrace priced the home delivery. Stores the quote (service) and notifies the passenger (stored notification + live push after commit).
/// Unknown / final report, same QuoteId again, or an unusable amount/currency → logged and acked.
/// </summary>
public class DeliveryQuoteIssuedHandler(
    IDeliveryService deliveryService,
    INotificationService notifications,
    ILogger<DeliveryQuoteIssuedHandler> logger) : IMessageHandler<DeliveryQuoteIssued>
{
    public async Task HandleAsync(DeliveryQuoteIssued message, CancellationToken cancellationToken)
    {
        var result = await deliveryService.ApplyQuoteAsync(message, cancellationToken);
        if (!result.Applied)
        {
            ReportMessageLog.Ignored(logger, nameof(DeliveryQuoteIssued), message.ReportId, message.MessageId, result,
                $"quote {message.QuoteId}");
            return;
        }

        logger.LogInformation("Report {ReportId}: delivery quote {QuoteId} {Amount} {Currency} stored (message {MessageId})",
            message.ReportId, message.QuoteId, message.Amount, message.Currency, message.MessageId);
        notifications.Notify(new PassengerAlert(result.OwnerUserId!, message.ReportId, result.TagNumber ?? "",
            result.CurrentStatus!.Value, "Delivery quote received", result.Detail!));
    }
}
