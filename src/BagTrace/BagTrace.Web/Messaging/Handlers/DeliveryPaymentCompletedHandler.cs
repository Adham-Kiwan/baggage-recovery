using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

public sealed class DeliveryPaymentCompletedHandler(ICaseRecoveryService recovery) : IMessageHandler<DeliveryPaymentCompleted>
{
    public Task HandleAsync(DeliveryPaymentCompleted message, CancellationToken cancellationToken) =>
        recovery.PayAsync(message, cancellationToken);
}
