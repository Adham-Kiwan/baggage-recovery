using BaggageRecovery.Contracts;

namespace SkyBook.Web.Services;

/// <summary>
/// What happened to an incoming BagTrace message about a report (SB-12, extended in M4 for every consumed message).
/// Only <see cref="Applied"/> changes data. Every other outcome is an expected "can't apply" case: the handler logs it
/// and completes (the message is acked), because a retry could never make it succeed.
/// </summary>
public enum ReportMessageOutcome
{
    /// <summary>Data updated (status, question, quote, delivery…) and a timeline row added.</summary>
    Applied,
    /// <summary>No report with that id in SkyBook. Logged and acknowledged (retrying can never make it appear).</summary>
    UnknownReport,
    /// <summary>The report is already Closed/Rejected/Cancelled in SkyBook; final states never change.</summary>
    ReportIsFinal,
    /// <summary>Older than the last BagTrace status we applied (arrived out of order); ignored.</summary>
    Stale,
    /// <summary>A change SkyBook doesn't accept (Submitted is SkyBook's own state; a paid report can't go back before Paid).</summary>
    NotAllowed,
    /// <summary>The same question / quote was already stored under another message id (BagTrace re-sent it).</summary>
    AlreadyRecorded,
    /// <summary>The payload is unusable (empty question, amount ≤ 0, bad currency…).</summary>
    Invalid
}

/// <summary>Result of applying a BagTrace message. When Applied, carries what the notification + live push need.</summary>
public sealed record ReportMessageResult(
    ReportMessageOutcome Outcome,
    string? OwnerUserId = null,
    LostReportStatus? PreviousStatus = null,
    string? TagNumber = null,
    DateTime? ChangedAtUtc = null,
    LostReportStatus? CurrentStatus = null,
    string? Detail = null)
{
    public bool Applied => Outcome == ReportMessageOutcome.Applied;

    public static ReportMessageResult Unknown() => new(ReportMessageOutcome.UnknownReport);
}
