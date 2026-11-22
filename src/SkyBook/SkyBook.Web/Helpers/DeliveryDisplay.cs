using BaggageRecovery.Contracts;

namespace SkyBook.Web.Helpers;

/// <summary>Passenger-facing text for delivery statuses and final resolutions (SB-17).</summary>
public static class DeliveryDisplay
{
    public static string Label(DeliveryStatus status) => status switch
    {
        DeliveryStatus.Scheduled => "Courier booked",
        DeliveryStatus.Dispatched => "On its way",
        DeliveryStatus.Delivered => "Delivered",
        _ => "Delivery attempt failed"
    };

    public static string BadgeClass(DeliveryStatus status) => status switch
    {
        DeliveryStatus.Delivered => "text-bg-success",
        DeliveryStatus.Failed => "text-bg-danger",
        DeliveryStatus.Dispatched => "text-bg-primary",
        _ => "text-bg-secondary"
    };

    public static string Resolution(ReportResolution resolution) => resolution switch
    {
        ReportResolution.Delivered => "Your bag was delivered to you",
        ReportResolution.PickedUp => "You collected your bag at the airport",
        ReportResolution.Unrecoverable => "Unfortunately your bag could not be recovered",
        _ => "You cancelled the report"
    };

    public static string ResolutionIcon(ReportResolution resolution) => resolution switch
    {
        ReportResolution.Delivered => "bi-house-check",
        ReportResolution.PickedUp => "bi-bag-check",
        ReportResolution.Unrecoverable => "bi-emoji-frown",
        _ => "bi-slash-circle"
    };
}
