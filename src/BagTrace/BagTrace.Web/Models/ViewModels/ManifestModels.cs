using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BagTrace.Web.Models.ViewModels;

public sealed class ManifestSearch
{
    [StringLength(32), Display(Name = "Bag tag")]
    public string? Tag { get; set; }

    [StringLength(16), Display(Name = "Flight number")]
    public string? Flight { get; set; }

    [BindNever]
    public IReadOnlyList<ManifestEntry> Bags { get; set; } = [];
}

public record ManifestEntry(Guid BagId, string TagNumber, string PassengerName, string FlightNumber,
    string Origin, string Destination, DateTime DepartureUtc, BagType BagType, string? Color, decimal WeightKg);
