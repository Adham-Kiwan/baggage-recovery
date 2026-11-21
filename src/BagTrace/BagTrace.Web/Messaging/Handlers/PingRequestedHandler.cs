using BaggageRecovery.Contracts.Events.Diagnostics;
using BaggageRecovery.Messaging;
using BaggageRecovery.Messaging.Handlers;

namespace BagTrace.Web.Messaging.Handlers;

/// <summary>
/// Answers SkyBook's ping. The reply goes into the outbox inside the same transaction as the
/// inbox record, so it is sent exactly when (and only if) the ping is marked as processed.
/// </summary>
public class PingRequestedHandler(IOutbox outbox) : IMessageHandler<PingRequested>
{
    public Task HandleAsync(PingRequested message, CancellationToken cancellationToken)
    {
        outbox.Add(new PongReplied
        {
            CorrelationId = message.MessageId,
            Text = $"Pong from BagTrace for \"{message.Text}\""
        });
        return Task.CompletedTask;
    }
}
