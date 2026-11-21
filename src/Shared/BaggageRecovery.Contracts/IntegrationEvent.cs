namespace BaggageRecovery.Contracts;

/// <summary>
/// Base class for every message exchanged between SkyBook and BagTrace.
/// </summary>
/// <remarks>
/// <see cref="MessageId"/> is unique per message and is what consumers use to detect duplicates.
/// <see cref="CorrelationId"/> ties all messages of one business flow together (usually the lost report id).
/// </remarks>
public abstract record IntegrationEvent
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid CorrelationId { get; init; }
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;

    /// <summary>Logical message name, sent in the AMQP "type" property. Equals the class name.</summary>
    public string MessageType => GetType().Name;
}
