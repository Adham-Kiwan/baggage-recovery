namespace BaggageRecovery.Contracts.Events.Diagnostics;

// Used to prove the round trip SkyBook -> BagTrace -> SkyBook works (Milestone 1 exit test).

/// <summary>SkyBook asks BagTrace to answer. Published on "skybook.events".</summary>
[RoutingKey("diagnostics.ping")]
public sealed record PingRequested : IntegrationEvent
{
    public required string Text { get; init; }
}

/// <summary>BagTrace's answer to a ping. Published on "bagtrace.events". CorrelationId = the ping's MessageId.</summary>
[RoutingKey("diagnostics.pong")]
public sealed record PongReplied : IntegrationEvent
{
    public required string Text { get; init; }
}
