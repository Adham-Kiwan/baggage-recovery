using BaggageRecovery.Contracts;

namespace BagTrace.Web.Models.Entities;

public class LostCase
{
    public Guid Id { get; set; }
    public Guid ReportId { get; set; }
    public string TagNumber { get; set; } = "";
    public string PassengerName { get; set; } = "";
    public string PassengerEmail { get; set; } = "";
    public string? PassengerPhone { get; set; }
    public string FlightNumber { get; set; } = "";
    public string Origin { get; set; } = "";
    public string Destination { get; set; } = "";
    public DateTime FlightDateUtc { get; set; }
    public BagType BagType { get; set; }
    public string? Color { get; set; }
    public string? Brand { get; set; }
    public string Description { get; set; } = "";
    public string? LastSeenLocation { get; set; }
    public LostReportStatus Status { get; set; } = LostReportStatus.Received;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? ReportedAtUtc { get; set; }
    public DateTime? PassengerDetailsAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public ReportResolution? Resolution { get; set; }

    // BT-20 (D-014): how the passenger wants the verified bag back, chosen in SkyBook (CollectionMethodChosen).
    // Staff can only prepare a pickup for AirportPickup and only quote a delivery for HomeDelivery.
    public CollectionMethod? CollectionMethod { get; set; }
    public DateTime? CollectionChosenAtUtc { get; set; }
    /// <summary>Where the courier must go; known before the quote, so the fee and arrival date fit the destination.</summary>
    public string? DeliveryAddress { get; set; }
    public string? DeliveryContactPhone { get; set; }

    // BT-21 (D-015): the passenger's answer once a delivery is marked Delivered.
    /// <summary>When the passenger confirmed the bag arrived (the case is then closed automatically).</summary>
    public DateTime? ReceiptConfirmedAtUtc { get; set; }
    /// <summary>An open problem reported by the passenger (cleared on re-dispatch; the text stays in the history).</summary>
    public string? DeliveryProblem { get; set; }
    public DateTime? DeliveryProblemReportedAtUtc { get; set; }

    public ICollection<CaseStatusHistory> StatusHistory { get; } = [];
}

public class CaseStatusHistory
{
    public Guid Id { get; set; }
    public Guid LostCaseId { get; set; }
    public LostReportStatus Status { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public string? ChangedBy { get; set; }
    public string? Note { get; set; }
}
