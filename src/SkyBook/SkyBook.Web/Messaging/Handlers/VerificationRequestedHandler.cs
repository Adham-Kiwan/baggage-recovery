using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Messaging.Handlers;
using SkyBook.Web.Services;
using SkyBook.Web.Services.Realtime;

namespace SkyBook.Web.Messaging.Handlers;

/// <summary>
/// SB-14: staff ask the passenger an ownership question. Stores it (service) and notifies the passenger (stored notification + live push after commit).
/// Unknown report / final report / same VerificationId again / empty question → logged and acked (no retry can fix them).
/// </summary>
public class VerificationRequestedHandler(
    IVerificationService verificationService,
    INotificationService notifications,
    ILogger<VerificationRequestedHandler> logger) : IMessageHandler<VerificationRequested>
{
    public async Task HandleAsync(VerificationRequested message, CancellationToken cancellationToken)
    {
        var result = await verificationService.ApplyRequestAsync(message, cancellationToken);
        if (!result.Applied)
        {
            ReportMessageLog.Ignored(logger, nameof(VerificationRequested), message.ReportId, message.MessageId, result,
                $"verification {message.VerificationId}");
            return;
        }

        logger.LogInformation("Report {ReportId}: verification question {VerificationId} stored (message {MessageId})",
            message.ReportId, message.VerificationId, message.MessageId);
        notifications.Notify(new PassengerAlert(result.OwnerUserId!, message.ReportId, result.TagNumber ?? "",
            result.CurrentStatus!.Value, "Question from the baggage team",
            "Please answer to confirm the bag is yours: " + result.Detail));
    }
}
