namespace BaggageRecovery.Messaging.Configuration;

/// <summary>What this app publishes and consumes. Bound from the "Messaging" config section.</summary>
public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    /// <summary>Name shown in RabbitMQ (connection name, AppId property).</summary>
    public string AppName { get; set; } = "app";

    /// <summary>Exchange this app publishes its events to (e.g. "skybook.events").</summary>
    public string PublishExchange { get; set; } = "";

    /// <summary>Queue this app consumes from (e.g. "skybook.inbox").</summary>
    public string InboxQueue { get; set; } = "";

    /// <summary>How often the outbox publisher looks for unsent messages.</summary>
    public int OutboxPollIntervalSeconds { get; set; } = 2;

    /// <summary>Max unacknowledged messages the broker pushes to this consumer at once.</summary>
    public ushort PrefetchCount { get; set; } = 10;
}
