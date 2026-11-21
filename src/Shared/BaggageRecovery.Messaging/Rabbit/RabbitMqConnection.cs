using BaggageRecovery.Messaging.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace BaggageRecovery.Messaging.Rabbit;

/// <summary>
/// One long-lived connection per app (connections are expensive, channels are cheap).
/// Keeps retrying until the broker is reachable, then declares the topology once.
/// AutomaticRecovery reconnects and re-registers consumers if RabbitMQ restarts.
/// </summary>
public sealed class RabbitMqConnection(
    IOptions<RabbitMqOptions> rabbitOptions,
    IOptions<MessagingOptions> messagingOptions,
    ILogger<RabbitMqConnection> logger) : IAsyncDisposable
{
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;

    public bool IsConnected => _connection is { IsOpen: true };

    public async Task<IConnection> GetConnectionAsync(CancellationToken ct)
    {
        if (_connection is not null) return _connection;

        await _lock.WaitAsync(ct);
        try
        {
            while (_connection is null)
            {
                try
                {
                    var o = rabbitOptions.Value;
                    var factory = new ConnectionFactory
                    {
                        HostName = o.HostName,
                        Port = o.Port,
                        UserName = o.UserName,
                        Password = o.Password,
                        VirtualHost = o.VirtualHost,
                        AutomaticRecoveryEnabled = true,
                        TopologyRecoveryEnabled = true,
                        ClientProvidedName = messagingOptions.Value.AppName
                    };

                    var connection = await factory.CreateConnectionAsync(ct);
                    await TopologyInitializer.DeclareAsync(connection, ct);
                    _connection = connection;
                    logger.LogInformation("Connected to RabbitMQ at {Host}:{Port} and declared topology", o.HostName, o.Port);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning("RabbitMQ not reachable ({Error}). Retrying in {Delay}s", ex.Message, ReconnectDelay.TotalSeconds);
                    await Task.Delay(ReconnectDelay, ct);
                }
            }
            return _connection;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync();
            _connection.Dispose();
        }
        _lock.Dispose();
    }
}
