using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;
using BagTrace.Web.Models.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BagTrace.Web.Models.ViewModels;

public class FoundBagForm
{
    [Required, StringLength(200), Display(Name = "Found location")]
    public string Location { get; set; } = "";

    [Required, Display(Name = "Found at (UTC)")]
    public DateTime? FoundAtUtc { get; set; }

    [Required, EnumDataType(typeof(BagType)), Display(Name = "Bag type")]
    public BagType? BagType { get; set; }

    [Required, StringLength(80)]
    public string Color { get; set; } = "";

    [StringLength(100)]
    public string? Brand { get; set; }

    [StringLength(32), Display(Name = "Readable tag")]
    public string? TagNumber { get; set; }

    [StringLength(1000), Display(Name = "Distinguishing marks")]
    public string? Marks { get; set; }

    public IFormFile? Photo { get; set; }

    public string? Version { get; set; }

    [BindNever]
    public FoundBagDetails? CurrentBag { get; set; }

    [BindNever]
    public decimal? SuggestionConfidence { get; set; }
}

public record FoundBagDetails(
    Guid Id, string Reference, string Location, DateTime FoundAtUtc, BagType BagType,
    string Color, string? Brand, string? TagNumber, string? Marks, FoundBagStatus Status,
    bool HasPhoto, string Version)
{
    public static FoundBagDetails FromEntity(FoundBag bag) =>
        new(bag.Id, bag.Reference, bag.Location, bag.FoundAtUtc, bag.BagType, bag.Color, bag.Brand,
            bag.TagNumber, bag.Marks, bag.Status, bag.PhotoFileName != null, Convert.ToBase64String(bag.RowVersion));
}

public class FoundBagList
{
    public FoundBagStatus? Status { get; set; }
    public BagType? Type { get; set; }
    public DateOnly? Date { get; set; }

    [BindNever]
    public IReadOnlyList<FoundBagDetails> Bags { get; set; } = [];
}
