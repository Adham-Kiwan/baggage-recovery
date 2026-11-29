namespace BagTrace.Web.Models.Entities;

public class DeliveryQuote
{
    public Guid Id { get; set; }
    public Guid LostCaseId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public DateTime IssuedAtUtc { get; set; }
    public DateTime EstimatedDeliveryUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
}
