using BaggageRecovery.Contracts;
using RabbitMQ.Client;

namespace BaggageRecovery.Messaging.Rabbit;

/// <summary>
/// Declares every exchange, queue and binding from <see cref="Topology"/>. Declarations are idempotent,
/// so both apps run this on startup. For each inbox queue "q" we create:
///   q        main queue; rejected messages dead-letter to "dlx" with key "q.dlq"
///   q.retry  holding queue with a TTL; expired messages dead-letter back into "q" (delayed retry)
///   q.dlq    dead-letter queue bound to "dlx", where failed messages wait for a human
/// </summary>
internal static class TopologyInitializer
{
    public static async Task DeclareAsync(IConnection connection, CancellationToken ct)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        await channel.ExchangeDeclareAsync(Topology.Exchanges.SkyBook, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(Topology.Exchanges.BagTrace, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(Topology.Exchanges.DeadLetter, ExchangeType.Direct, durable: true, cancellationToken: ct);

        foreach (var binding in Topology.Bindings)
        {
            var queue = binding.Queue;
            var retryQueue = Topology.Queues.Retry(queue);
            var deadLetterQueue = Topology.Queues.DeadLetter(queue);

            await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-dead-letter-exchange"] = Topology.Exchanges.DeadLetter,
                    ["x-dead-letter-routing-key"] = deadLetterQueue
                }, cancellationToken: ct);

            await channel.QueueDeclareAsync(retryQueue, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-message-ttl"] = (int)Topology.RetryDelay.TotalMilliseconds,
                    ["x-dead-letter-exchange"] = "",          // default exchange routes by queue name...
                    ["x-dead-letter-routing-key"] = queue     // ...back into the main queue
                }, cancellationToken: ct);

            await channel.QueueDeclareAsync(deadLetterQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
            await channel.QueueBindAsync(deadLetterQueue, Topology.Exchanges.DeadLetter, deadLetterQueue, cancellationToken: ct);

            foreach (var key in binding.BindingKeys)
                await channel.QueueBindAsync(queue, binding.Exchange, key, cancellationToken: ct);
        }
    }
}
