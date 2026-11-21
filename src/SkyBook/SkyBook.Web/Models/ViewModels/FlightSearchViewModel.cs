using System.ComponentModel.DataAnnotations;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>The search form (landing page + search page). All fields are optional filters.</summary>
public class FlightSearchViewModel
{
    [RegularExpression("^[A-Za-z]{3}$", ErrorMessage = "Use a 3-letter airport code, e.g. BEY.")]
    [Display(Name = "From")]
    public string? Origin { get; set; }

    [RegularExpression("^[A-Za-z]{3}$", ErrorMessage = "Use a 3-letter airport code, e.g. LHR.")]
    [Display(Name = "To")]
    public string? Destination { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date (UTC)")]
    public DateOnly? Date { get; set; }
}
