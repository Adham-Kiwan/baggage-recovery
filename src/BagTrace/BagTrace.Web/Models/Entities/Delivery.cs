using BaggageRecovery.Contracts;

namespace BagTrace.Web.Models.Entities;

public class Delivery
{
    public Guid Id { get; set; }
    public Guid LostCaseId { get; set; }
    public Guid QuoteId { get; set; }
    public string? TransactionId { get; set; }
    public string Address { get; set; } = "";
    public string ContactPhone { get; set; } = "";
    public string? CourierName { get; set; }
    public decimal Fee { get; set; }
    public string Currency { get; set; } = "";
    public DeliveryStatus Status { get; set; }
    public DateTime EstimatedDeliveryUtc { get; set; }
    public DateTime? QuoteExpiresAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
}
