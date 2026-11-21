using BaggageRecovery.Contracts;
using BaggageRecovery.Messaging.Configuration;
using BaggageRecovery.Messaging.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BaggageRecovery.Messaging;

/// <summary>The only way app code sends a message: it is stored, then published by OutboxPublisherService.</summary>
public interface IOutbox
{
    /// <summary>
    /// Adds the message to the DbContext's change tracker. It is persisted when YOU call SaveChanges
    /// (together with your business changes), and published a moment later.
    /// </summary>
    void Add(IntegrationEvent message);
}

internal sealed class Outbox<TDbContext>(
    TDbContext db,
    MessageSerializer serializer,
    IOptions<MessagingOptions> options) : IOutbox
    where TDbContext : DbContext, IMessagingDbContext
{
    public void Add(IntegrationEvent message)
    {
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = message.MessageId,
            CorrelationId = message.CorrelationId,
            MessageType = message.MessageType,
            Exchange = options.Value.PublishExchange,
            RoutingKey = RoutingKeyAttribute.For(message.GetType()),
            Payload = serializer.Serialize(message),
            OccurredAtUtc = message.OccurredAtUtc
        });
    }
}
