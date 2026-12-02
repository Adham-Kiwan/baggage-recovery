using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

/// <summary>BT-21: the passenger confirmed the delivered bag arrived; the case is closed.</summary>
public sealed class DeliveryReceiptConfirmedHandler(ICaseRecoveryService recovery) : IMessageHandler<DeliveryReceiptConfirmed>
{
    public Task HandleAsync(DeliveryReceiptConfirmed message, CancellationToken cancellationToken) =>
        recovery.ConfirmReceiptAsync(message, cancellationToken);
}
