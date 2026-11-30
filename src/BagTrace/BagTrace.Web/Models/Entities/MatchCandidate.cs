namespace BagTrace.Web.Models.Entities;

public enum MatchDecision
{
    Pending,
    Accepted,
    Rejected,
    Released
}

public class MatchCandidate
{
    public Guid Id { get; set; }
    public Guid LostCaseId { get; set; }
    public Guid FoundBagId { get; set; }
    public int Score { get; set; }
    public string Reasons { get; set; } = "";
    public MatchDecision Decision { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
