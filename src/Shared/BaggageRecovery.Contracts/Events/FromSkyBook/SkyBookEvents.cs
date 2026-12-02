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

/// <summary>
/// After ownership is verified, the passenger chose how to get the bag back (D-014). Sent once per report, while the
/// status is Verified (or AwaitingPayment for reports quoted before this message existed). For HomeDelivery the address
/// and phone are required, so staff can price the delivery and estimate the arrival from the real destination.
/// CorrelationId = ReportId.
/// </summary>
[RoutingKey("lostreport.collection.chosen")]
public sealed record CollectionMethodChosen : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required CollectionMethod Method { get; init; }
    /// <summary>Required when Method = HomeDelivery; null for AirportPickup.</summary>
    public string? DeliveryAddress { get; init; }
    /// <summary>Required when Method = HomeDelivery; null for AirportPickup.</summary>
    public string? ContactPhone { get; init; }
}

/// <summary>
/// The passenger confirmed in SkyBook that the delivered bag arrived (D-015). BagTrace closes the case
/// (LostReportClosed, resolution Delivered). Only sent while the report is Delivered. CorrelationId = ReportId.
/// </summary>
[RoutingKey("lostreport.delivery.confirmed")]
public sealed record DeliveryReceiptConfirmed : IntegrationEvent
{
    public required Guid ReportId { get; init; }
}

/// <summary>
/// The passenger reported a problem with a delivery marked Delivered (not received, damaged, wrong bag...) (D-015).
/// BagTrace keeps the case open so staff can re-dispatch or a Manager/Admin can close it with a note. CorrelationId = ReportId.
/// </summary>
[RoutingKey("lostreport.delivery.problem")]
public sealed record DeliveryProblemReported : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required string Description { get; init; }
}
