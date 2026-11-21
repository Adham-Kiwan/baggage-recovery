using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>The "check in a bag" form on the trip details page.</summary>
public class BagCheckInViewModel
{
    /// <summary>
    /// Fixed list of colours (a dropdown, not free text): BagTrace's matching engine compares colours,
    /// so "black", "Black " and "blk" must all be the same value.
    /// </summary>
    public static readonly string[] Colors =
        ["Black", "Grey", "Silver", "White", "Blue", "Navy", "Red", "Green", "Yellow", "Orange", "Brown", "Beige", "Purple", "Pink", "Multicolour"];

    public int BookingId { get; set; }

    [Required(ErrorMessage = "Choose the bag type.")]
    [Display(Name = "Bag type")]
    public BagType? BagType { get; set; }

    [Required(ErrorMessage = "Choose the main colour.")]
    [StringLength(30)]
    [Display(Name = "Main colour")]
    public string? Color { get; set; }

    [Required(ErrorMessage = "Enter the weight.")]
    [Range(0.5, 32.0, ErrorMessage = "Weight must be between 0.5 and 32 kg.")]
    [Display(Name = "Weight (kg)")]
    public decimal? WeightKg { get; set; }

    [StringLength(500)]
    [Display(Name = "Description (brand, marks, stickers…)")]
    public string? Description { get; set; }
}
