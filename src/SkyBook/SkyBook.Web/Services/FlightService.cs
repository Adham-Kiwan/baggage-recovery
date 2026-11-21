using SkyBook.Web.Models.Entities;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services;

public class FlightService(IFlightRepository flights) : IFlightService
{
    public Task<List<Flight>> ListAsync(CancellationToken ct = default) => flights.ListAllAsync(ct);

    public Task<Flight?> GetAsync(int id, CancellationToken ct = default) => flights.GetByIdAsync(id, ct);
}
