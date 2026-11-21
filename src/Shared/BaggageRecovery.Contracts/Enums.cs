namespace BaggageRecovery.Contracts;

/// <summary>Lifecycle of a lost bag report, shared by both apps.</summary>
public enum LostReportStatus
{
    Submitted,
    Received,
    Searching,
    PotentialMatch,
    AwaitingVerification,
    Verified,
    AwaitingPayment,
    Paid,
    ReadyForPickup,
    OutForDelivery,
    Delivered,
    Closed,
    Rejected,
    Cancelled
}

public enum BagType
{
    Suitcase,
    CarryOn,
    Backpack,
    Duffel,
    GarmentBag,
    SportsEquipment,
    Stroller,
    Other
}

public enum DeliveryStatus
{
    Scheduled,
    Dispatched,
    Delivered,
    Failed
}

public enum ReportResolution
{
    Delivered,
    PickedUp,
    Unrecoverable,
    CancelledByPassenger
}
