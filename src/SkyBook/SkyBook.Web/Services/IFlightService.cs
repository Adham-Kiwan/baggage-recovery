using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;

namespace SkyBook.Web.Services;

/// <summary>Business rules for flights (admin CRUD and passenger search).</summary>
public interface IFlightService
{
    /// <summary>All flights with booked-seat counts (admin list).</summary>
    Task<List<FlightListItemViewModel>> ListAsync(CancellationToken ct = default);

    Task<Flight?> GetAsync(int id, CancellationToken ct = default);

    /// <summary>Upcoming flights matching the (optional) route/date filters, with seats left.</summary>
    Task<List<FlightListItemViewModel>> SearchAsync(FlightSearchViewModel search, CancellationToken ct = default);

    /// <summary>Loads a flight into the edit form, including how many seats are already booked.</summary>
    Task<FlightFormViewModel?> GetFormAsync(int id, CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAsync(FlightFormViewModel form, CancellationToken ct = default);
    Task<ServiceResult> UpdateAsync(int id, FlightFormViewModel form, CancellationToken ct = default);

    /// <summary>Deletes a flight unless it has bookings (returns a friendly error instead).</summary>
    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
}
