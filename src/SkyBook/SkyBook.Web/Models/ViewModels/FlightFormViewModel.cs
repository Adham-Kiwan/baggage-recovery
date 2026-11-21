using System.ComponentModel.DataAnnotations;
using SkyBook.Web.Validation;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>Create/Edit form for a flight (admin). Every rule is checked in the browser AND on the server.</summary>
public class FlightFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(8)]
    [RegularExpression("^[A-Za-z0-9]{2}[0-9]{1,4}$", ErrorMessage = "Use a 2-character airline code + 1–4 digits, e.g. SB101.")]
    [Display(Name = "Flight number")]
    public string FlightNumber { get; set; } = "";

    [Required]
    [RegularExpression("^[A-Za-z]{3}$", ErrorMessage = "Origin must be a 3-letter IATA code, e.g. BEY.")]
    [Display(Name = "Origin (IATA)")]
    public string Origin { get; set; } = "";

    [Required]
    [RegularExpression("^[A-Za-z]{3}$", ErrorMessage = "Destination must be a 3-letter IATA code, e.g. LHR.")]
    [NotEqualTo(nameof(Origin), ErrorMessage = "Destination must be different from the origin.")]
    [Display(Name = "Destination (IATA)")]
    public string Destination { get; set; } = "";

    [Required]
    [Display(Name = "Departure (UTC)")]
    public DateTime? DepartureUtc { get; set; }

    [Required]
    [DateAfter(nameof(DepartureUtc), ErrorMessage = "Arrival must be after departure.")]
    [Display(Name = "Arrival (UTC)")]
    public DateTime? ArrivalUtc { get; set; }

    [Required]
    [Range(1, 850, ErrorMessage = "Capacity must be between 1 and 850 seats.")]
    [Display(Name = "Capacity (seats)")]
    public int? Capacity { get; set; }

    /// <summary>Read-only info for the edit page (capacity can't go below this).</summary>
    public int BookedSeats { get; set; }
}
