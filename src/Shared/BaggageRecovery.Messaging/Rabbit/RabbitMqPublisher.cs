using System.Text;
using BaggageRecovery.Messaging.Configuration;
using BaggageRecovery.Messaging.Persistence;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace BaggageRecovery.Messaging.Rabbit;

/// <summary>
/// Publishes stored outbox rows. Uses publisher confirms + mandatory flag, so PublishAsync only
/// returns once the broker has accepted the message AND routed it to at least one queue;
/// otherwise it throws and the outbox row stays unsent to be retried.
/// </summary>
public sealed class RabbitMqPublisher(RabbitMqConnection connection, IOptions<MessagingOptions> options) : IAsyncDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IChannel? _channel;

    public async Task PublishAsync(OutboxMessage message, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (_channel is not { IsOpen: true })
            {
                var conn = await connection.GetConnectionAsync(ct);
                _channel = await conn.CreateChannelAsync(
                    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
                    ct);
            }

            var properties = new BasicProperties
            {
                Persistent = true,                       // survives a broker restart
                ContentType = "application/json",
                Type = message.MessageType,              // tells the consumer which class to deserialize
                MessageId = message.Id.ToString(),
                CorrelationId = message.CorrelationId.ToString(),
                AppId = options.Value.AppName,
                Timestamp = new AmqpTimestamp(new DateTimeOffset(message.OccurredAtUtc).ToUnixTimeSeconds())
            };

            // Throws PublishException if the broker nacks or returns (unroutable) the message.
            await _channel.BasicPublishAsync(
                exchange: message.Exchange,
                routingKey: message.RoutingKey,
                mandatory: true,
                basicProperties: properties,
                body: Encoding.UTF8.GetBytes(message.Payload),
                cancellationToken: ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        _lock.Dispose();
    }
}
