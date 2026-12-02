using BaggageRecovery.Contracts;

namespace SkyBook.Web.Models.Entities;

/// <summary>Who caused a timeline entry.</summary>
public enum HistorySource
{
    /// <summary>The passenger, in SkyBook (submitted, edited, cancelled).</summary>
    Passenger,
    /// <summary>Airport staff, received through a BagTrace message.</summary>
    BagTrace
}

/// <summary>What kind of timeline entry this is.</summary>
public enum HistoryEntryKind
{
    /// <summary>The report moved to <see cref="ReportStatusHistory.Status"/> (or got a note from staff).</summary>
    StatusChange,
    /// <summary>The passenger edited the bag details; the status stayed the same.</summary>
    DetailsUpdated,
    /// <summary>SB-14: staff sent an ownership question (Note = the question).</summary>
    VerificationRequested,
    /// <summary>SB-14: the passenger answered the ownership question.</summary>
    VerificationAnswered,
    /// <summary>SB-15: BagTrace sent a delivery quote (Note = amount, ETA).</summary>
    QuoteIssued,
    /// <summary>SB-17: progress of the home delivery (Note = delivery status, courier, note).</summary>
    DeliveryUpdate,
    /// <summary>SB-26: the passenger chose airport pickup or home delivery (Note = the choice and address).</summary>
    CollectionChosen,
    /// <summary>SB-27: the passenger confirmed the delivered bag arrived.</summary>
    ReceiptConfirmed,
    /// <summary>SB-27: the passenger reported a problem with the delivery (Note = their description).</summary>
    DeliveryProblemReported
}

/// <summary>One entry of a report's timeline. Rows are only ever added, never changed (an audit trail).</summary>
public class ReportStatusHistory
{
    public int Id { get; set; }

    public Guid ReportId { get; set; }
    public LostBagReport? Report { get; set; }

    /// <summary>The report status after this event.</summary>
    public LostReportStatus Status { get; set; }

    public string? Note { get; set; }
    public string? ChangedBy { get; set; }
    public HistorySource Source { get; set; }
    public HistoryEntryKind Kind { get; set; } = HistoryEntryKind.StatusChange;

    /// <summary>When it happened (for BagTrace entries: the message's OccurredAtUtc).</summary>
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>The message that caused this entry (BagTrace entries only), for tracing it back on /Diagnostics.</summary>
    public Guid? MessageId { get; set; }
}
