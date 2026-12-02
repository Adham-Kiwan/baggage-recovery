using BaggageRecovery.Contracts;

namespace SkyBook.Web.Helpers;

/// <summary>
/// How a report status looks to the passenger: label, Bootstrap badge colour, and the "what happens next" hint.
/// Used by the Razor views AND by the SignalR push, so a live update renders exactly like a page reload.
/// </summary>
public static class LostReportStatusDisplay
{
    public static string Label(LostReportStatus status) => status switch
    {
        LostReportStatus.PotentialMatch => "Potential match",
        LostReportStatus.AwaitingVerification => "Awaiting verification",
        LostReportStatus.AwaitingPayment => "Awaiting payment",
        LostReportStatus.ReadyForPickup => "Ready for pickup",
        LostReportStatus.OutForDelivery => "Out for delivery",
        _ => status.ToString()
    };

    public static string BadgeClass(LostReportStatus status) => status switch
    {
        LostReportStatus.Submitted or LostReportStatus.Received => "text-bg-secondary",
        LostReportStatus.Searching => "text-bg-info",
        LostReportStatus.PotentialMatch or LostReportStatus.AwaitingVerification or LostReportStatus.AwaitingPayment => "text-bg-warning",
        LostReportStatus.Verified or LostReportStatus.Paid or LostReportStatus.ReadyForPickup or LostReportStatus.OutForDelivery => "text-bg-primary",
        LostReportStatus.Delivered or LostReportStatus.Closed => "text-bg-success",
        LostReportStatus.Rejected => "text-bg-danger",
        _ => "text-bg-dark" // Cancelled
    };

    public static string Icon(LostReportStatus status) => status switch
    {
        LostReportStatus.Submitted => "bi-send",
        LostReportStatus.Received => "bi-inbox",
        LostReportStatus.Searching => "bi-search",
        LostReportStatus.PotentialMatch => "bi-bullseye",
        LostReportStatus.AwaitingVerification => "bi-patch-question",
        LostReportStatus.Verified => "bi-patch-check",
        LostReportStatus.AwaitingPayment => "bi-credit-card",
        LostReportStatus.Paid => "bi-cash-coin",
        LostReportStatus.ReadyForPickup => "bi-shop",
        LostReportStatus.OutForDelivery => "bi-truck",
        LostReportStatus.Delivered => "bi-house-check",
        LostReportStatus.Closed => "bi-check2-circle",
        LostReportStatus.Rejected => "bi-x-octagon",
        _ => "bi-slash-circle"
    };

    /// <summary>
    /// SB-21: statuses where the passenger usually has to do something (answer, choose pickup/delivery, pay, collect,
    /// confirm receipt): highlighted in lists. Used by the live push, which only knows the status.
    /// </summary>
    public static bool NeedsPassengerAction(LostReportStatus status) =>
        status is LostReportStatus.AwaitingVerification or LostReportStatus.Verified or LostReportStatus.AwaitingPayment
            or LostReportStatus.ReadyForPickup or LostReportStatus.Delivered;

    /// <summary>SB-26/27: the precise version for pages that have the report: Verified needs action only until a choice is made.</summary>
    public static bool NeedsPassengerAction(LostReportStatus status, CollectionMethod? chosen, bool receiptAnswered) => status switch
    {
        LostReportStatus.Verified => chosen is null,
        LostReportStatus.Delivered => !receiptAnswered,
        _ => NeedsPassengerAction(status)
    };

    /// <summary>SB-26/27: the hint for the report page, which knows the passenger's choice and receipt answer.</summary>
    public static string NextStepHint(LostReportStatus status, CollectionMethod? chosen, bool receiptConfirmed, bool problemReported) =>
        (status, chosen) switch
        {
            (LostReportStatus.Verified, CollectionMethod.AirportPickup) =>
                "You chose airport pickup. The baggage team is bringing your bag to the desk; you'll be told when it's ready.",
            (LostReportStatus.Verified, CollectionMethod.HomeDelivery) =>
                "You chose home delivery. The baggage team will send you a delivery quote for your address.",
            (LostReportStatus.AwaitingPayment, CollectionMethod.AirportPickup) =>
                "You chose airport pickup. The baggage team is bringing your bag to the desk; you'll be told when it's ready.",
            (LostReportStatus.AwaitingPayment, null) =>
                "Choose home delivery and give your address, then pay the delivery fee. Or choose free airport pickup.",
            (LostReportStatus.Delivered, _) when receiptConfirmed =>
                "Thank you for confirming you received your bag. The case will be closed shortly.",
            (LostReportStatus.Delivered, _) when problemReported =>
                "You reported a problem with the delivery. The baggage team will contact you.",
            _ => NextStepHint(status)
        };

    public static string NextStepHint(LostReportStatus status) => status switch
    {
        LostReportStatus.Submitted => "Your report was sent to the airport baggage team. You'll see an update here as soon as they receive it.",
        LostReportStatus.Received => "The baggage team has your report and will start searching shortly.",
        LostReportStatus.Searching => "Staff are searching found-bag records and airport storage for your bag. You can still add details.",
        LostReportStatus.PotentialMatch => "A bag that looks like yours was found. Staff may ask you a question to confirm it's yours.",
        LostReportStatus.AwaitingVerification => "Please answer the ownership question from the baggage team.",
        LostReportStatus.Verified => "Your ownership is confirmed. Choose how you'd like to get your bag back: free airport pickup or paid home delivery.",
        LostReportStatus.AwaitingPayment => "Pay the delivery fee to have your bag brought to your address.",
        LostReportStatus.Paid => "Payment received. The baggage team is arranging the courier.",
        LostReportStatus.ReadyForPickup => "Your bag is ready to collect at the airport baggage desk. Bring your ID and tag number.",
        LostReportStatus.OutForDelivery => "Your bag is on its way to you.",
        LostReportStatus.Delivered => "Your bag was delivered. Please confirm you received it, or tell us if something is wrong.",
        LostReportStatus.Closed => "This case is closed. Thank you for your patience.",
        LostReportStatus.Rejected => "The baggage team could not process this report. See the note in the timeline.",
        _ => "You cancelled this report. If the bag is still missing, you can file a new report."
    };
}
