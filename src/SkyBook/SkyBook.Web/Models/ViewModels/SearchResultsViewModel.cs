namespace SkyBook.Web.Models.ViewModels;

/// <summary>The search page: the form values plus the matching upcoming flights.</summary>
public class SearchResultsViewModel
{
    public FlightSearchViewModel Search { get; init; } = new();
    public List<FlightListItemViewModel> Results { get; init; } = [];

    /// <summary>Flights the signed-in passenger already booked (shown as "Booked" instead of a Book button).</summary>
    public HashSet<int> MyBookedFlightIds { get; init; } = [];
}
