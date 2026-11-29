using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

public class LostBagReportCancelledHandler(ICaseIntake cases) : IMessageHandler<LostBagReportCancelled>
{
    public Task HandleAsync(LostBagReportCancelled message, CancellationToken cancellationToken)
        => cases.CancelAsync(message, cancellationToken);
}
