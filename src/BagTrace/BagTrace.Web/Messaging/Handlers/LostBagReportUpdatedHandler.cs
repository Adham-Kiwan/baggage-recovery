using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

public class LostBagReportUpdatedHandler(ICaseIntake cases) : IMessageHandler<LostBagReportUpdated>
{
    public Task HandleAsync(LostBagReportUpdated message, CancellationToken cancellationToken)
        => cases.EditAsync(message, cancellationToken);
}
