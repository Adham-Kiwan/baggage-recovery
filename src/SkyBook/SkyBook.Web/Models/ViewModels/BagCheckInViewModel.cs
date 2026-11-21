using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>Placeholder; completed in SB-06.</summary>
public class BagCheckInViewModel
{
    public int BookingId { get; set; }

    [Required]
    [Display(Name = "Bag type")]
    public BagType? BagType { get; set; }
}
