namespace SkyBook.Web.Models.Entities;

/// <summary>
/// SB-14: one ownership question sent by BagTrace (<c>VerificationRequested</c>) and the passenger's answer.
/// A report can have several rounds: if staff reject an answer they move the report back (e.g. to Searching) and may ask
/// again later with a NEW VerificationId. Each question can be answered exactly once, and only the newest one is answerable.
/// </summary>
public class VerificationRequest
{
    public int Id { get; set; }

    /// <summary>BagTrace's id for this question; sent back in <c>VerificationAnswered</c>. Unique (a re-sent question isn't stored twice).</summary>
    public Guid VerificationId { get; set; }

    public Guid ReportId { get; set; }
    public LostBagReport? Report { get; set; }

    public string Question { get; set; } = "";

    /// <summary>BagTrace's OccurredAtUtc (capped to "now"). "Newest question" is decided on this, so a late, older message never wins.</summary>
    public DateTime AskedAtUtc { get; set; }

    public string? Answer { get; set; }
    public DateTime? AnsweredAtUtc { get; set; }

    /// <summary>The message that carried the question, for tracing it on /Diagnostics.</summary>
    public Guid MessageId { get; set; }

    public bool IsAnswered => Answer is not null;
}
