using BaggageRecovery.Messaging.Configuration;
using BaggageRecovery.Messaging.Persistence;
using BaggageRecovery.Messaging.Rabbit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BaggageRecovery.Messaging.Hosting;

/// <summary>
/// Background loop: every few seconds, read unsent outbox rows (oldest first), publish them,
/// and mark them as published. If RabbitMQ is down, rows simply wait and are sent when it is back.
/// </summary>
internal sealed class OutboxPublisherService<TDbContext>(
    IServiceScopeFactory scopeFactory,
    RabbitMqPublisher publisher,
    IOptions<MessagingOptions> options,
    ILogger<OutboxPublisherService<TDbContext>> logger) : BackgroundService
    where TDbContext : DbContext, IMessagingDbContext
{
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.OutboxPollIntervalSeconds));
        using var timer = new PeriodicTimer(interval);

        do
        {
            try
            {
                await PublishPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // e.g. database not ready yet; try again on the next tick
                logger.LogWarning(ex, "Outbox cycle failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PublishPendingAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();

        var pending = await db.OutboxMessages
            .Where(m => m.PublishedAtUtc == null)
            .OrderBy(m => m.OccurredAtUtc)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (pending.Count == 0) return;

        foreach (var message in pending)
        {
            try
            {
                await publisher.PublishAsync(message, ct);
                message.PublishedAtUtc = DateTime.UtcNow;
                db.MessageLogs.Add(Log(message, MessageLogDirection.Published, $"exchange={message.Exchange}"));
                logger.LogInformation("Published {Type} {MessageId} to {Exchange} with key {RoutingKey}",
                    message.MessageType, message.Id, message.Exchange, message.RoutingKey);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.Attempts++;
                message.LastError = Truncate(ex.Message);
                db.MessageLogs.Add(Log(message, MessageLogDirection.PublishFailed, message.LastError));
                logger.LogWarning("Publishing {Type} {MessageId} failed (attempt {Attempt}): {Error}",
                    message.MessageType, message.Id, message.Attempts, ex.Message);
                break; // keep ordering: don't publish later messages before this one succeeds
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static MessageLog Log(OutboxMessage m, MessageLogDirection direction, string? details) => new()
    {
        Direction = direction,
        MessageId = m.Id,
        CorrelationId = m.CorrelationId,
        MessageType = m.MessageType,
        RoutingKey = m.RoutingKey,
        Details = details
    };

    private static string Truncate(string s) => s.Length <= 2000 ? s : s[..2000];
}
