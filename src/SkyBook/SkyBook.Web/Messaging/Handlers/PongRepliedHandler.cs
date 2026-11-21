using BaggageRecovery.Contracts.Events.Diagnostics;
using BaggageRecovery.Messaging.Handlers;

namespace SkyBook.Web.Messaging.Handlers;

/// <summary>Last leg of the round trip: BagTrace answered our ping. The library records it in MessageLogs.</summary>
public class PongRepliedHandler(ILogger<PongRepliedHandler> logger) : IMessageHandler<PongReplied>
{
    public Task HandleAsync(PongReplied message, CancellationToken cancellationToken)
    {
        logger.LogInformation("Round trip complete for ping {PingId}: {Text}", message.CorrelationId, message.Text);
        return Task.CompletedTask;
    }
}
