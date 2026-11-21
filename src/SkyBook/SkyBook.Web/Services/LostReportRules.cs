using BaggageRecovery.Contracts;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Services;

/// <summary>
/// The lost-report rules in one place, so the service (which enforces them), the pages (which show or hide buttons)
/// and the SignalR push (which tells the open page what is still allowed) always agree. Pure functions.
/// Status sets are listed explicitly instead of comparing enum numbers: side exits such as ReadyForPickup sit
/// "after" Paid in the enum but don't mean the bag was paid for.
/// </summary>
public static class LostReportRules
{
    /// <summary>The passenger may edit the details until staff have verified the bag is theirs.</summary>
    public static readonly IReadOnlySet<LostReportStatus> EditableStatuses = new HashSet<LostReportStatus>
    {
        LostReportStatus.Submitted,
        LostReportStatus.Received,
        LostReportStatus.Searching,
        LostReportStatus.PotentialMatch,
        LostReportStatus.AwaitingVerification
    };

    /// <summary>The passenger may cancel until they have paid (after that the delivery is under way: contact support).</summary>
    public static readonly IReadOnlySet<LostReportStatus> CancellableStatuses = new HashSet<LostReportStatus>(EditableStatuses)
    {
        LostReportStatus.Verified,
        LostReportStatus.AwaitingPayment
    };

    /// <summary>Final states: nothing changes any more, and a new report may be filed for the same bag.</summary>
    public static readonly IReadOnlySet<LostReportStatus> FinalStatuses = new HashSet<LostReportStatus>
    {
        LostReportStatus.Closed,
        LostReportStatus.Rejected,
        LostReportStatus.Cancelled
    };

    public static bool IsOpen(LostReportStatus status) => !FinalStatuses.Contains(status);
    public static bool CanEdit(LostReportStatus status) => EditableStatuses.Contains(status);
    public static bool CanCancel(LostReportStatus status) => CancellableStatuses.Contains(status);

    /// <summary>Returns null when this bag may be reported lost, otherwise the reason it can't.</summary>
    public static string? WhyCannotReport(CheckedBag bag, bool hasOpenReport, DateTime nowUtc)
    {
        var booking = bag.Booking!;
        if (booking.Status != BookingStatus.Confirmed) return "This booking was cancelled.";
        if (booking.Flight!.DepartureUtc > nowUtc)
            return "You can report a bag lost once its flight has departed (until then it is still at check-in).";
        if (hasOpenReport) return $"Bag {bag.TagNumber} already has an open report. You can follow or edit it on the Lost Bags page.";
        return null;
    }

    /// <summary>SB-14: questions can be answered while the report is open (a closed report is read-only).</summary>
    public static bool CanAnswer(LostReportStatus status) => IsOpen(status);

    /// <summary>
    /// SB-14: the one question the passenger may answer now: the NEWEST question (by BagTrace's time, so a late older
    /// message never wins), and only while it is unanswered. Older unanswered questions were replaced by a newer round.
    /// </summary>
    public static VerificationRequest? AnswerableQuestion(LostReportStatus status, IEnumerable<VerificationRequest> questions)
    {
        if (!CanAnswer(status)) return null;
        var newest = questions.OrderByDescending(v => v.AskedAtUtc).ThenByDescending(v => v.Id).FirstOrDefault();
        return newest is { IsAnswered: false } ? newest : null;
    }

    public static string? WhyCannotAnswer(LostReportStatus status, VerificationRequest question, IEnumerable<VerificationRequest> all)
    {
        if (!CanAnswer(status)) return "This report is closed and can no longer be changed.";
        if (question.IsAnswered) return "You have already answered this question.";
        return AnswerableQuestion(status, all) == question
            ? null
            : "This question was replaced by a newer one from the baggage team. Please answer the latest question.";
    }

    public static string? WhyCannotEdit(LostReportStatus status) => CanEdit(status)
        ? null
        : FinalStatuses.Contains(status)
            ? "This report is closed and can no longer be changed."
            : "Staff have already verified your bag, so the details can no longer be changed.";

    public static string? WhyCannotCancel(LostReportStatus status) => CanCancel(status)
        ? null
        : FinalStatuses.Contains(status)
            ? "This report is already closed."
            : "Delivery has already been paid for, so the report can't be cancelled online. Please contact SkyBook support.";
}
