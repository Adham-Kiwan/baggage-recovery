using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

public class LostBagReportedHandler(ICaseIntake cases) : IMessageHandler<LostBagReported>
{
    public Task HandleAsync(LostBagReported message, CancellationToken cancellationToken)
        => cases.ReceiveAsync(message, cancellationToken);
}
