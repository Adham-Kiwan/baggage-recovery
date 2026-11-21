namespace BaggageRecovery.Contracts.Events.FromBagTrace;

// Messages published by BagTrace on the "bagtrace.events" exchange, consumed by SkyBook.

/// <summary>Staff moved a lost report to a new status.</summary>
[RoutingKey("lostreport.status.changed")]
public sealed record LostReportStatusChanged : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required LostReportStatus NewStatus { get; init; }
    public string? Note { get; init; }
    public string? ChangedBy { get; init; }
}

/// <summary>Staff found a potential match and asks the passenger to prove ownership.</summary>
[RoutingKey("lostreport.verification.requested")]
public sealed record VerificationRequested : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required Guid VerificationId { get; init; }
    public required string Question { get; init; }
}

/// <summary>The bag is verified; here is the price for home delivery.</summary>
[RoutingKey("delivery.quote.issued")]
public sealed record DeliveryQuoteIssued : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required Guid QuoteId { get; init; }
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required DateTime EstimatedDeliveryUtc { get; init; }
    public DateTime? ExpiresAtUtc { get; init; }
}

/// <summary>Progress of a paid home delivery.</summary>
[RoutingKey("delivery.status.changed")]
public sealed record DeliveryStatusChanged : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required Guid DeliveryId { get; init; }
    public required DeliveryStatus Status { get; init; }
    public string? CourierName { get; init; }
    public string? Note { get; init; }
}

/// <summary>The case is finished, one way or another.</summary>
[RoutingKey("lostreport.closed")]
public sealed record LostReportClosed : IntegrationEvent
{
    public required Guid ReportId { get; init; }
    public required ReportResolution Resolution { get; init; }
    public string? Note { get; init; }
}
