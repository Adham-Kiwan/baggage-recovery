using BagTrace.Web.Data;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Repositories;

public interface IManifestRepository
{
    Task<ExpectedBag?> FindForUpdateAsync(string tag, CancellationToken cancellationToken);
    void Add(ExpectedBag bag);
    Task<IReadOnlyList<ManifestEntry>> SearchAsync(string? tag, string? flight, CancellationToken cancellationToken);
}

public class ManifestRepository(ApplicationDbContext db) : Repository<ExpectedBag>(db), IManifestRepository
{
    public Task<ExpectedBag?> FindForUpdateAsync(string tag, CancellationToken cancellationToken)
        => Database.ExpectedBags.FromSqlInterpolated(
            $"SELECT * FROM [ExpectedBags] WITH (UPDLOCK, HOLDLOCK) WHERE [TagNumber] = {tag}")
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ManifestEntry>> SearchAsync(string? tag, string? flight, CancellationToken cancellationToken)
    {
        var query = Database.ExpectedBags.AsNoTracking();
        if (!string.IsNullOrEmpty(tag))
            query = query.Where(bag => bag.TagNumber.Contains(tag));
        if (!string.IsNullOrEmpty(flight))
            query = query.Where(bag => bag.FlightNumber.Contains(flight));

        return await query.OrderByDescending(bag => bag.DepartureUtc).ThenBy(bag => bag.TagNumber)
            .Select(bag => new ManifestEntry(bag.BagId, bag.TagNumber, bag.PassengerName, bag.FlightNumber,
                bag.Origin, bag.Destination, bag.DepartureUtc, bag.BagType, bag.Color, bag.WeightKg))
            .ToListAsync(cancellationToken);
    }
}
