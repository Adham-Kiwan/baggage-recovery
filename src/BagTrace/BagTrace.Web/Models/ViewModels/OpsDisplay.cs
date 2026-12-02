using BaggageRecovery.Contracts;
using BagTrace.Web.Models.Entities;

namespace BagTrace.Web.Models.ViewModels;

public static class OpsDisplay
{
    public static string Label(Enum value) => value.ToString() switch
    {
        "GarmentBag" => "Garment bag",
        "SportsEquipment" => "Sports equipment",
        "CarryOn" => "Carry-on",
        "PotentialMatch" => "Potential match",
        "AwaitingVerification" => "Awaiting verification",
        "AwaitingPayment" => "Awaiting payment",
        "ReadyForPickup" => "Ready for pickup",
        "OutForDelivery" => "Out for delivery",
        "InStorage" => "In storage",
        "PickedUp" => "Picked up",
        "CancelledByPassenger" => "Cancelled by passenger",
        var label => label
    };

    public static IEnumerable<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Options<T>() where T : struct, Enum =>
        Enum.GetValues<T>().Select(value => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(Label(value), value.ToString("d")));

    public static string Next(LostReportStatus status, bool answerReceived, CaseRecoveryDetails recovery) => status switch
    {
        LostReportStatus.Submitted or LostReportStatus.Received => "Next: start searching for the bag.",
        LostReportStatus.Searching => "Next: review available bag candidates.",
        LostReportStatus.PotentialMatch => "Next: send an ownership verification question.",
        LostReportStatus.AwaitingVerification => answerReceived ? "Next: review the verification answer." : "Waiting for a verification answer.",
        LostReportStatus.Verified when recovery.CanPreparePickup => "Next: prepare the bag for airport pickup.",
        LostReportStatus.Verified when recovery.CanQuote => "Next: issue a delivery quote.",
        LostReportStatus.Verified => "Waiting for the passenger to choose a collection method.",
        LostReportStatus.AwaitingPayment => "Waiting for payment. Review the quote if it has expired.",
        LostReportStatus.ReadyForPickup => "Next: check identification and confirm collection.",
        LostReportStatus.Paid => "Next: assign a courier and dispatch the bag.",
        LostReportStatus.OutForDelivery => "Next: confirm delivery.",
        LostReportStatus.Delivered when recovery.Problem is not null => "Next: review the delivery problem.",
        LostReportStatus.Delivered => "Waiting for the passenger to confirm receipt.",
        _ => "No further action required."
    };

    public static string Tone(FoundBagStatus status) => status switch
    {
        FoundBagStatus.InStorage => "info",
        FoundBagStatus.Matched => "warning",
        FoundBagStatus.Returned => "success",
        _ => "secondary"
    };

    public static string Tone(LostReportStatus status) => status switch
    {
        LostReportStatus.Searching or LostReportStatus.ReadyForPickup or LostReportStatus.OutForDelivery => "info",
        LostReportStatus.PotentialMatch or LostReportStatus.AwaitingVerification or LostReportStatus.AwaitingPayment => "warning",
        LostReportStatus.Verified or LostReportStatus.Paid or LostReportStatus.Delivered or LostReportStatus.Closed => "success",
        LostReportStatus.Rejected or LostReportStatus.Cancelled => "danger",
        _ => "secondary"
    };
}
