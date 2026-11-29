using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;

namespace BagTrace.Web.Models.Entities;

public enum FoundBagStatus
{
    [Display(Name = "In storage")]
    InStorage,
    Matched,
    Returned
}

public class FoundBag
{
    public Guid Id { get; set; }
    public string Reference { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime FoundAtUtc { get; set; }
    public BagType BagType { get; set; }
    public string Color { get; set; } = "";
    public string? Brand { get; set; }
    public string? TagNumber { get; set; }
    public string? Marks { get; set; }
    public string? PhotoFileName { get; set; }
    public FoundBagStatus Status { get; set; } = FoundBagStatus.InStorage;
    public byte[] RowVersion { get; set; } = [];
}
