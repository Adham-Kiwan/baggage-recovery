namespace BaggageRecovery.Messaging.Persistence;

/// <summary>
/// A message waiting to be published. Saved in the SAME transaction as the business change,
/// so a crash can never leave "data saved but message lost" (Outbox pattern).
/// </summary>
public class OutboxMessage
{
    /// <summary>Equals the event's MessageId.</summary>
    public Guid Id { get; set; }
    public Guid CorrelationId { get; set; }
    public string MessageType { get; set; } = "";
    public string Exchange { get; set; } = "";
    public string RoutingKey { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}
