using BaggageRecovery.Contracts;

namespace BagTrace.Web.Models.Entities;

public class ExpectedBag
{
    public Guid Id { get; set; }
    public Guid BagId { get; set; }
    public string TagNumber { get; set; } = "";
    public string PassengerName { get; set; } = "";
    public string FlightNumber { get; set; } = "";
    public string Origin { get; set; } = "";
    public string Destination { get; set; } = "";
    public DateTime DepartureUtc { get; set; }
    public BagType BagType { get; set; }
    public string? Color { get; set; }
    public decimal WeightKg { get; set; }
    public DateTime? LastCheckInAtUtc { get; set; }
}
