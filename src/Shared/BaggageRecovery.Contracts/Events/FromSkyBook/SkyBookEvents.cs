namespace BaggageRecovery.Contracts.Events.FromSkyBook;

// Messages published by SkyBook on the "skybook.events" exchange, consumed by BagTrace.

/// <summary>A passenger checked in a bag. Builds BagTrace's manifest of expected bags.</summary>
[RoutingKey("bag.checkedin")]
public sealed record BagCheckedIn : IntegrationEvent
{
    public required Guid BagId { get; init; }
    public required string TagNumber { get; init; }
    public required string PassengerName { get; init; }
    public required string FlightNumber { get; init; }
    public required string Origin { get; init; }
    public required string Destination { get; init; }
    public required DateTime DepartureUtc { get; init; }
    public BagType BagType { get; init; }
    public string? Color { get; init; }
    public decimal WeightKg { get; init; }
}

/// <summary>A passenger reported a lost bag. CorrelationId = ReportId.</summary>
[RoutingKey("lostreport.created")]
public sealed record LostBagReported : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required string TagNumber { get; init; }
    public required string PassengerName { get; init; }
    public required string PassengerEmail { get; init; }
    public string? PassengerPhone { get; init; }
    public required string FlightNumber { get; init; }
    public required string Origin { get; init; }
    public required string Destination { get; init; }
    public required DateTime FlightDateUtc { get; init; }
    public BagType BagType { get; init; }
    public string? Color { get; init; }
    public string? Brand { get; init; }
    public required string Description { get; init; }
    public string? LastSeenLocation { get; init; }
}

/// <summary>The passenger edited or added details to an existing report.</summary>
[RoutingKey("lostreport.updated")]
public sealed record LostBagReportUpdated : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public BagType BagType { get; init; }
    public string? Color { get; init; }
    public string? Brand { get; init; }
    public required string Description { get; init; }
    public string? LastSeenLocation { get; init; }
}

/// <summary>The passenger answered a verification question sent by BagTrace.</summary>
[RoutingKey("lostreport.verification.answered")]
public sealed record VerificationAnswered : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required Guid VerificationId { get; init; }
    public required string Answer { get; init; }
}

/// <summary>The passenger paid for home delivery through the payment gateway.</summary>
[RoutingKey("payment.completed")]
public sealed record DeliveryPaymentCompleted : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required Guid QuoteId { get; init; }
    public required string TransactionId { get; init; }
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required string DeliveryAddress { get; init; }
    public required string ContactPhone { get; init; }
}

/// <summary>
/// The passenger withdrew their report (e.g. the bag turned up). Allowed in SkyBook while the status is before Paid.
/// BagTrace should stop searching and mark its LostCase as Cancelled. CorrelationId = ReportId.
/// </summary>
[RoutingKey("lostreport.cancelled")]
public sealed record LostBagReportCancelled : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    /// <summary>Optional free text from the passenger ("found it at home"). Null when not given.</summary>
    public string? Reason { get; init; }
}
