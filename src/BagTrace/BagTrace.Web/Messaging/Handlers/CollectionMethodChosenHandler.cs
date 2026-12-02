using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

/// <summary>BT-20: the passenger chose airport pickup or home delivery (with the address) in SkyBook.</summary>
public sealed class CollectionMethodChosenHandler(ICaseRecoveryService recovery) : IMessageHandler<CollectionMethodChosen>
{
    public Task HandleAsync(CollectionMethodChosen message, CancellationToken cancellationToken) =>
        recovery.ChooseCollectionAsync(message, cancellationToken);
}
