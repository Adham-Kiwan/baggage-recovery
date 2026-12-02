using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

/// <summary>BT-21: the passenger reported a problem with a delivered bag; staff re-dispatch or a manager closes.</summary>
public sealed class DeliveryProblemReportedHandler(ICaseRecoveryService recovery) : IMessageHandler<DeliveryProblemReported>
{
    public Task HandleAsync(DeliveryProblemReported message, CancellationToken cancellationToken) =>
        recovery.ReportProblemAsync(message, cancellationToken);
}
