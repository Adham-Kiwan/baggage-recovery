using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;

namespace SkyBook.Web.Helpers;

/// <summary>How one timeline entry looks (title, icon, dot colour, who). Status changes reuse <see cref="LostReportStatusDisplay"/>.</summary>
public static class TimelineDisplay
{
    public static string Title(ReportTimelineEntryViewModel e) => e.Kind switch
    {
        HistoryEntryKind.DetailsUpdated => "Details updated",
        HistoryEntryKind.VerificationRequested => "Question from the baggage team",
        HistoryEntryKind.VerificationAnswered => "You answered the question",
        HistoryEntryKind.QuoteIssued => "Delivery quote received",
        HistoryEntryKind.DeliveryUpdate => "Delivery update",
        HistoryEntryKind.CollectionChosen => "You chose how to get your bag",
        _ => LostReportStatusDisplay.Label(e.Status)
    };

    public static string Icon(ReportTimelineEntryViewModel e) => e.Kind switch
    {
        HistoryEntryKind.DetailsUpdated => "bi-pencil-square",
        HistoryEntryKind.VerificationRequested => "bi-patch-question",
        HistoryEntryKind.VerificationAnswered => "bi-chat-left-text",
        HistoryEntryKind.QuoteIssued => "bi-receipt",
        HistoryEntryKind.DeliveryUpdate => "bi-truck",
        HistoryEntryKind.CollectionChosen => "bi-signpost-split",
        _ => LostReportStatusDisplay.Icon(e.Status)
    };

    public static string DotClass(ReportTimelineEntryViewModel e) => e.Kind switch
    {
        HistoryEntryKind.StatusChange => LostReportStatusDisplay.BadgeClass(e.Status),
        HistoryEntryKind.VerificationRequested or HistoryEntryKind.QuoteIssued => "text-bg-warning",
        HistoryEntryKind.DeliveryUpdate => "text-bg-primary",
        _ => "text-bg-light border"
    };

    public static string Who(ReportTimelineEntryViewModel e) => e.Source == HistorySource.BagTrace
        ? "Airport baggage team" + (string.IsNullOrWhiteSpace(e.ChangedBy) ? "" : $" · {e.ChangedBy}")
        : "You";
}
