namespace BagTrace.Web.Models.Entities;

public enum VerificationStatus
{
    Pending,
    Verified,
    Failed,
    Superseded
}

public class Verification
{
    public Guid Id { get; set; }
    public Guid LostCaseId { get; set; }
    public string Question { get; set; } = "";
    public string? Answer { get; set; }
    public VerificationStatus Status { get; set; }
    public DateTime RequestedAtUtc { get; set; }
    public DateTime? AnsweredAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewedBy { get; set; }
    public Guid? MatchCandidateId { get; set; }
}
