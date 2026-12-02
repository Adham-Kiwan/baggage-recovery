using BaggageRecovery.Contracts;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Repositories;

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

    /// <summary>Final states: nothing changes any more. Only after Cancelled may the same bag be reported again (SB-25).</summary>
    public static readonly IReadOnlySet<LostReportStatus> FinalStatuses = new HashSet<LostReportStatus>
    {
        LostReportStatus.Closed,
        LostReportStatus.Rejected,
        LostReportStatus.Cancelled
    };

    public static bool IsOpen(LostReportStatus status) => !FinalStatuses.Contains(status);

    /// <summary>Statuses that mean "not paid yet". Once SkyBook recorded a payment, BagTrace can't move the report back to one.</summary>
    public static bool IsBeforePayment(LostReportStatus status) => CancellableStatuses.Contains(status);
    public static bool CanEdit(LostReportStatus status) => EditableStatuses.Contains(status);
    public static bool CanCancel(LostReportStatus status) => CancellableStatuses.Contains(status);

    // ---- SB-25: which action a bag offers (D-016) ----

    /// <summary>
    /// The report that decides what the passenger may do with a bag: the open report if there is one, otherwise the newest
    /// report that was not cancelled (a closed/rejected case is the bag's final outcome), otherwise the newest cancelled one.
    /// </summary>
    public static BagReportSummary? MostRelevant(IEnumerable<BagReportSummary> reportsOfOneBag)
    {
        var list = reportsOfOneBag.OrderByDescending(r => r.CreatedAtUtc).ToList();
        return list.FirstOrDefault(r => IsOpen(r.Status))
            ?? list.FirstOrDefault(r => r.Status != LostReportStatus.Cancelled)
            ?? list.FirstOrDefault();
    }

    public static BagReportState ReportStateOf(BagReportSummary? report) => report switch
    {
        null => BagReportState.None,
        { Status: var s } when IsOpen(s) => BagReportState.Open,
        { Status: LostReportStatus.Cancelled } => BagReportState.CancelledCanReportAgain,
        { Status: LostReportStatus.Closed, Resolution: ReportResolution.Delivered or ReportResolution.PickedUp } => BagReportState.Recovered,
        _ => BagReportState.ClosedOther
    };

    /// <summary>
    /// Returns null when this bag may be reported lost now, otherwise the reason it can't. A bag has one lifetime case:
    /// it can only be reported again after the passenger cancelled their report (D-016).
    /// </summary>
    public static string? WhyCannotReport(CheckedBag bag, BagReportSummary? mostRelevantReport, DateTime nowUtc)
    {
        var booking = bag.Booking!;
        if (booking.Status != BookingStatus.Confirmed) return "This booking was cancelled.";
        if (booking.Flight!.DepartureUtc > nowUtc)
            return "You can report a bag lost once its flight has departed (until then it is still at check-in).";
        return ReportStateOf(mostRelevantReport) switch
        {
            BagReportState.Open => $"Bag {bag.TagNumber} already has an open report. You can follow it on the Lost Bags page.",
            BagReportState.Recovered => $"Bag {bag.TagNumber} was already recovered and its case is closed.",
            BagReportState.ClosedOther => $"The case for bag {bag.TagNumber} is closed, so it can't be reported again. Please contact SkyBook support.",
            _ => null
        };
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
        return AnswerableQuestion(status, all)?.Id == question.Id
            ? null
            : "This question was replaced by a newer one from the baggage team. Please answer the latest question.";
    }

    // ---- SB-15 / SB-16: delivery payment ----

    /// <summary>Delivery can be paid once staff verified the bag (whether or not BagTrace has sent AwaitingPayment yet).</summary>
    public static readonly IReadOnlySet<LostReportStatus> PayableStatuses = new HashSet<LostReportStatus>
    {
        LostReportStatus.Verified,
        LostReportStatus.AwaitingPayment
    };

    /// <summary>Statuses that mean "delivery was paid": SkyBook never lets a paid report go back before Paid.</summary>
    public static readonly IReadOnlySet<LostReportStatus> PaidStatuses = new HashSet<LostReportStatus>
    {
        LostReportStatus.Paid,
        LostReportStatus.OutForDelivery,
        LostReportStatus.Delivered
    };

    /// <summary>The newest quote by BagTrace's time (a late, older quote never replaces a newer one).</summary>
    public static DeliveryQuote? LatestQuote(IEnumerable<DeliveryQuote> quotes) =>
        quotes.OrderByDescending(q => q.IssuedAtUtc).ThenByDescending(q => q.Id).FirstOrDefault();

    /// <summary>Null when this quote can be paid now, otherwise the reason (shown to the passenger).</summary>
    public static string? WhyCannotPay(LostReportStatus status, bool alreadyPaid, CollectionMethod? chosen, DeliveryQuote quote,
        IEnumerable<DeliveryQuote> allQuotes, DateTime nowUtc)
    {
        if (!IsOpen(status)) return "This report is closed and can no longer be changed.";
        if (alreadyPaid || PaidStatuses.Contains(status)) return "Delivery for this report has already been paid.";
        if (status == LostReportStatus.ReadyForPickup)
            return "Your bag is ready for pickup at the airport, so home delivery isn't available.";
        if (!PayableStatuses.Contains(status)) return "Delivery can be paid once the baggage team has verified your bag.";
        if (chosen == CollectionMethod.AirportPickup)
            return "You chose to collect your bag at the airport, so home delivery isn't available.";
        if (chosen is null) return "Choose home delivery and give your address above before paying.";
        if (LatestQuote(allQuotes)?.Id != quote.Id) return "This quote was replaced by a newer one. Please use the latest quote.";
        if (quote.IsExpired(nowUtc))
            return $"This quote expired on {quote.ExpiresAtUtc:dd MMM yyyy HH:mm} UTC. The baggage team will send you a new one.";
        return null;
    }

    // ---- SB-26: collection choice (D-014) ----

    /// <summary>
    /// The passenger chooses once, after verification. AwaitingPayment is included so a report quoted before the choice
    /// existed can still choose home delivery and pay.
    /// </summary>
    public static bool CanChooseCollection(LostReportStatus status, CollectionMethod? chosen) =>
        chosen is null && PayableStatuses.Contains(status);

    public static string? WhyCannotChooseCollection(LostReportStatus status, CollectionMethod? chosen) => status switch
    {
        _ when CanChooseCollection(status, chosen) => null,
        _ when !IsOpen(status) => "This report is closed and can no longer be changed.",
        _ when chosen is not null => "You have already chosen how to get your bag back. Please contact SkyBook support to change it.",
        _ => "You can choose how to get your bag back once the baggage team has verified it is yours."
    };

    // ---- SB-27: receipt confirmation (D-015) ----

    /// <summary>The passenger can confirm a delivered bag arrived, once (also after reporting a problem, e.g. it turned up).</summary>
    public static bool CanConfirmReceipt(LostReportStatus status, DateTime? receiptConfirmedAtUtc) =>
        status == LostReportStatus.Delivered && receiptConfirmedAtUtc is null;

    /// <summary>One open problem at a time: a new one only after BagTrace acted on the last (e.g. re-dispatched and delivered again).</summary>
    public static bool CanReportDeliveryProblem(LostReportStatus status, DateTime? receiptConfirmedAtUtc, DateTime? openProblemAtUtc) =>
        CanConfirmReceipt(status, receiptConfirmedAtUtc) && openProblemAtUtc is null;

    public static string? WhyCannotConfirmReceipt(LostReportStatus status, DateTime? receiptConfirmedAtUtc) => status switch
    {
        _ when CanConfirmReceipt(status, receiptConfirmedAtUtc) => null,
        _ when !IsOpen(status) => "This report is closed and can no longer be changed.",
        _ when receiptConfirmedAtUtc is not null => "You have already confirmed you received your bag.",
        _ => "You can confirm receipt once the baggage team has marked your bag as delivered."
    };

    public static string? WhyCannotReportDeliveryProblem(LostReportStatus status, DateTime? receiptConfirmedAtUtc, DateTime? openProblemAtUtc) =>
        CanReportDeliveryProblem(status, receiptConfirmedAtUtc, openProblemAtUtc) ? null
            : openProblemAtUtc is not null && CanConfirmReceipt(status, receiptConfirmedAtUtc)
                ? "You have already reported a problem. The baggage team will contact you."
                : WhyCannotConfirmReceipt(status, receiptConfirmedAtUtc);

    public static string? WhyCannotEdit(LostReportStatus status) => CanEdit(status)
        ? null
        : FinalStatuses.Contains(status)
            ? "This report is closed and can no longer be changed."
            : "Staff have already verified your bag, so the details can no longer be changed.";

    public static string? WhyCannotCancel(LostReportStatus status) => status switch
    {
        _ when CanCancel(status) => null,
        _ when FinalStatuses.Contains(status) => "This report is already closed.",
        // Not paid, but the bag is already waiting at the desk: the airport team handles a withdrawal from here.
        LostReportStatus.ReadyForPickup =>
            "Your bag is waiting for you at the airport desk, so the report can't be cancelled online. Please contact SkyBook support.",
        _ => "Delivery has already been paid for, so the report can't be cancelled online. Please contact SkyBook support."
    };
}
