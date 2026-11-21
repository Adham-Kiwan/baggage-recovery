using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BaggageRecovery.Messaging.Rabbit;

/// <summary>Reports Healthy when the app's RabbitMQ connection is open. Exposed on /health.</summary>
public sealed class RabbitMqHealthCheck(RabbitMqConnection connection) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(connection.IsConnected
            ? HealthCheckResult.Healthy("Connected to RabbitMQ")
            : HealthCheckResult.Unhealthy("Not connected to RabbitMQ"));
}
