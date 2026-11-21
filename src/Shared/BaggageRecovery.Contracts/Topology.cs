namespace BaggageRecovery.Contracts;

/// <summary>
/// The RabbitMQ topology is part of the contract between the two apps:
/// both apps declare all of it on startup, so start order never matters
/// and messages are queued even if the receiving app has never run yet.
/// </summary>
public static class Topology
{
    public static class Exchanges
    {
        /// <summary>Topic exchange SkyBook publishes to.</summary>
        public const string SkyBook = "skybook.events";
        /// <summary>Topic exchange BagTrace publishes to.</summary>
        public const string BagTrace = "bagtrace.events";
        /// <summary>Direct dead-letter exchange shared by both apps.</summary>
        public const string DeadLetter = "dlx";
    }

    public static class Queues
    {
        /// <summary>BagTrace consumes messages coming from SkyBook here.</summary>
        public const string BagTraceInbox = "bagtrace.inbox";
        /// <summary>SkyBook consumes messages coming from BagTrace here.</summary>
        public const string SkyBookInbox = "skybook.inbox";

        public static string Retry(string queue) => $"{queue}.retry";
        public static string DeadLetter(string queue) => $"{queue}.dlq";
    }

    /// <summary>Which inbox queue listens to which exchange, and with which binding keys.</summary>
    public static readonly IReadOnlyList<QueueBinding> Bindings =
    [
        new(Queues.BagTraceInbox, Exchanges.SkyBook, ["bag.#", "lostreport.#", "payment.#", "diagnostics.#"]),
        new(Queues.SkyBookInbox, Exchanges.BagTrace, ["lostreport.#", "delivery.#", "diagnostics.#"]),
    ];

    /// <summary>Delay before a failed message is retried.</summary>
    public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    /// <summary>After this many failed attempts a message goes to the dead-letter queue.</summary>
    public const int MaxRetries = 3;
}

public sealed record QueueBinding(string Queue, string Exchange, IReadOnlyList<string> BindingKeys);
