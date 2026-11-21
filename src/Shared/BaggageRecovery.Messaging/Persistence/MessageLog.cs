namespace BaggageRecovery.Messaging.Persistence;

public enum MessageLogDirection
{
    Published,
    PublishFailed,
    Consumed,
    Duplicate,
    Retried,
    DeadLettered
}

/// <summary>Audit trail of every published, consumed and failed message (shown on the Diagnostics page).</summary>
public class MessageLog
{
    public long Id { get; set; }
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public MessageLogDirection Direction { get; set; }
    public Guid MessageId { get; set; }
    public Guid? CorrelationId { get; set; }
    public string MessageType { get; set; } = "";
    public string? RoutingKey { get; set; }
    public string? Details { get; set; }
}
