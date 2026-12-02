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

/// <summary>How the passenger wants to get a verified bag back (chosen in SkyBook, D-014).</summary>
public enum CollectionMethod
{
    /// <summary>Free: the passenger collects the bag at the destination airport desk (ID + tag check).</summary>
    AirportPickup,
    /// <summary>Paid: a courier brings the bag to the address the passenger gave; staff price it from that address.</summary>
    HomeDelivery
}
