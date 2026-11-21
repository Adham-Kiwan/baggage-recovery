using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Services;

/// <summary>Business rules for flights (admin CRUD and passenger search).</summary>
public interface IFlightService
{
    Task<List<Flight>> ListAsync(CancellationToken ct = default);
    Task<Flight?> GetAsync(int id, CancellationToken ct = default);
}
