using BaggageRecovery.Contracts;

namespace SkyBook.Web.Services;

/// <summary>What happened to an incoming <c>LostReportStatusChanged</c> (SB-12).</summary>
public enum StatusChangeOutcome
{
    /// <summary>Status updated and a history row added.</summary>
    Applied,
    /// <summary>No report with that id in SkyBook. Logged and acknowledged (retrying can never make it appear).</summary>
    UnknownReport,
    /// <summary>The report is already Closed/Rejected/Cancelled in SkyBook; final states never change.</summary>
    ReportIsFinal,
    /// <summary>Older than the last BagTrace status we applied (arrived out of order); ignored.</summary>
    Stale,
    /// <summary>A status BagTrace may not set (Submitted is SkyBook's own initial state); ignored.</summary>
    NotAllowed
}

/// <summary>Result of applying a status change. When Applied, carries what the live (SignalR) update needs.</summary>
public sealed record StatusChangeResult(
    StatusChangeOutcome Outcome,
    string? OwnerUserId = null,
    LostReportStatus? PreviousStatus = null,
    string? TagNumber = null,
    DateTime? ChangedAtUtc = null)
{
    public bool Applied => Outcome == StatusChangeOutcome.Applied;
}
