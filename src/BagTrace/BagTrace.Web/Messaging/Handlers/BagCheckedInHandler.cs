using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

public class BagCheckedInHandler(IManifestService manifest) : IMessageHandler<BagCheckedIn>
{
    public Task HandleAsync(BagCheckedIn message, CancellationToken cancellationToken)
        => manifest.ApplyCheckInAsync(message, cancellationToken);
}
