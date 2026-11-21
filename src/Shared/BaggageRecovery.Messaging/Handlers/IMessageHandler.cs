using BaggageRecovery.Contracts;

namespace BaggageRecovery.Messaging.Handlers;

/// <summary>
/// Implement once per message type an app consumes. The handler runs inside a DB transaction
/// together with the inbox (duplicate) record: change entities and/or add replies to IOutbox,
/// and the library saves and commits everything at once. No need to call SaveChanges.
/// Throw to make the message retry (and eventually go to the dead-letter queue).
/// </summary>
public interface IMessageHandler<in TMessage> where TMessage : IntegrationEvent
{
    Task HandleAsync(TMessage message, CancellationToken cancellationToken);
}
