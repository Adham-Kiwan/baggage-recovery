namespace BaggageRecovery.Messaging.Persistence;

/// <summary>
/// Remembers every message already processed. Inserted in the same transaction as the
/// handler's changes, so a redelivered duplicate is detected and ignored (idempotent consumer).
/// </summary>
public class InboxMessage
{
    public Guid MessageId { get; set; }
    public string MessageType { get; set; } = "";
    public DateTime ProcessedAtUtc { get; set; }
}
