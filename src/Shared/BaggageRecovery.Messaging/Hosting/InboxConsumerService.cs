using System.Text;
using BaggageRecovery.Contracts;
using BaggageRecovery.Messaging.Configuration;
using BaggageRecovery.Messaging.Handlers;
using BaggageRecovery.Messaging.Persistence;
using BaggageRecovery.Messaging.Rabbit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace BaggageRecovery.Messaging.Hosting;

/// <summary>
/// Consumes this app's inbox queue with MANUAL acknowledgements:
///  1. success          -> handler + inbox record committed in one transaction, then ack
///  2. duplicate        -> MessageId already in InboxMessages, just ack (idempotency)
///  3. failure          -> copy sent to "q.retry" with x-retry-count+1, original acked;
///                         after the TTL it flows back into "q" and is tried again
///  4. too many retries -> nack(requeue:false) so RabbitMQ dead-letters it to "q.dlq"
///  5. poison message   -> unknown type / bad JSON goes straight to "q.dlq"
/// </summary>
internal sealed class InboxConsumerService<TDbContext>(
    IServiceScopeFactory scopeFactory,
    RabbitMqConnection connection,
    MessageTypeRegistry registry,
    MessageSerializer serializer,
    IOptions<MessagingOptions> options,
    ILogger<InboxConsumerService<TDbContext>> logger) : BackgroundService
    where TDbContext : DbContext, IMessagingDbContext
{
    private const string RetryCountHeader = "x-retry-count";
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var queue = options.Value.InboxQueue;
        var conn = await connection.GetConnectionAsync(stoppingToken);

        _channel = await conn.CreateChannelAsync(cancellationToken: stoppingToken);
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: options.Value.PrefetchCount, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += (_, delivery) => OnMessageAsync(_channel, delivery, stoppingToken);

        await _channel.BasicConsumeAsync(queue, autoAck: false, consumer, stoppingToken);
        logger.LogInformation("Consuming {Queue}. Handlers registered for: {Types}", queue, string.Join(", ", registry.KnownTypes));

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task OnMessageAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken ct)
    {
        var props = delivery.BasicProperties;
        var typeName = props.Type ?? "(none)";
        var messageId = Guid.TryParse(props.MessageId, out var id) ? id : Guid.Empty;
        var retryCount = GetRetryCount(props.Headers);

        // Poison messages can never succeed, so retrying them is pointless.
        var registration = registry.Find(props.Type);
        IntegrationEvent? message = null;
        string? poisonReason = null;
        if (registration is null)
            poisonReason = $"No handler registered for message type '{typeName}'";
        else
        {
            try { message = serializer.Deserialize(delivery.Body.Span, registration.MessageType); }
            catch (Exception ex) { poisonReason = $"Invalid JSON: {ex.Message}"; }
            if (message is null && poisonReason is null) poisonReason = "Empty message body";
        }

        if (poisonReason is not null)
        {
            await DeadLetterAsync(channel, delivery, messageId, typeName, poisonReason, ct);
            return;
        }

        try
        {
            var duplicate = await ProcessAsync(message!, registration!, delivery.RoutingKey, ct);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, ct);
            logger.LogInformation(duplicate ? "Ignored duplicate {Type} {MessageId}" : "Consumed {Type} {MessageId}",
                typeName, message!.MessageId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (retryCount < Topology.MaxRetries)
            {
                await SendToRetryAsync(channel, delivery, retryCount + 1, ct);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, ct);
                logger.LogWarning(ex, "Handling {Type} {MessageId} failed, retry {Retry}/{Max} in {Delay}s",
                    typeName, messageId, retryCount + 1, Topology.MaxRetries, Topology.RetryDelay.TotalSeconds);
                await WriteLogAsync(MessageLogDirection.Retried, messageId, typeName, delivery.RoutingKey,
                    $"retry {retryCount + 1}/{Topology.MaxRetries}: {ex.Message}");
            }
            else
            {
                await DeadLetterAsync(channel, delivery, messageId, typeName,
                    $"Failed after {Topology.MaxRetries} retries: {ex.Message}", ct);
            }
        }
    }

    /// <summary>Runs the handler in a transaction. Returns true if the message was a duplicate.</summary>
    private async Task<bool> ProcessAsync(IntegrationEvent message, MessageTypeRegistry.Registration registration,
        string routingKey, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var alreadyProcessed = await db.InboxMessages.AnyAsync(m => m.MessageId == message.MessageId, ct);
        if (!alreadyProcessed)
        {
            // The handler gets the SAME scoped DbContext, so its changes and outbox replies join this transaction.
            await registration.Invoke(scope.ServiceProvider, message, ct);
            db.InboxMessages.Add(new InboxMessage
            {
                MessageId = message.MessageId,
                MessageType = message.MessageType,
                ProcessedAtUtc = DateTime.UtcNow
            });
        }

        db.MessageLogs.Add(new MessageLog
        {
            Direction = alreadyProcessed ? MessageLogDirection.Duplicate : MessageLogDirection.Consumed,
            MessageId = message.MessageId,
            CorrelationId = message.CorrelationId,
            MessageType = message.MessageType,
            RoutingKey = routingKey
        });

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return alreadyProcessed;
    }

    private async Task SendToRetryAsync(IChannel channel, BasicDeliverEventArgs delivery, int retryCount, CancellationToken ct)
    {
        var props = new BasicProperties(delivery.BasicProperties)
        {
            Headers = new Dictionary<string, object?>(delivery.BasicProperties.Headers ?? new Dictionary<string, object?>())
            {
                [RetryCountHeader] = retryCount
            }
        };

        // Default exchange ("") routes straight to the queue named by the routing key.
        await channel.BasicPublishAsync("", Topology.Queues.Retry(options.Value.InboxQueue), mandatory: false,
            props, delivery.Body, ct);
    }

    private async Task DeadLetterAsync(IChannel channel, BasicDeliverEventArgs delivery, Guid messageId,
        string typeName, string reason, CancellationToken ct)
    {
        // requeue:false + the queue's x-dead-letter-exchange => RabbitMQ moves it to "q.dlq".
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, ct);
        logger.LogError("Dead-lettered {Type} {MessageId}: {Reason}", typeName, messageId, reason);
        await WriteLogAsync(MessageLogDirection.DeadLettered, messageId, typeName, delivery.RoutingKey, reason);
    }

    /// <summary>Failure logs use a fresh scope because the failed transaction was rolled back.</summary>
    private async Task WriteLogAsync(MessageLogDirection direction, Guid messageId, string typeName, string routingKey, string details)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
            db.MessageLogs.Add(new MessageLog
            {
                Direction = direction,
                MessageId = messageId,
                MessageType = typeName,
                RoutingKey = routingKey,
                Details = details.Length <= 2000 ? details : details[..2000]
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not write message log");
        }
    }

    private static int GetRetryCount(IDictionary<string, object?>? headers) =>
        headers is not null && headers.TryGetValue(RetryCountHeader, out var value)
            ? value switch
            {
                int i => i,
                long l => (int)l,
                byte[] b when int.TryParse(Encoding.UTF8.GetString(b), out var p) => p,
                _ => 0
            }
            : 0;

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync(cancellationToken);
            await _channel.DisposeAsync();
        }
        await base.StopAsync(cancellationToken);
    }
}
