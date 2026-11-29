using BaggageRecovery.Contracts;
using BagTrace.Web.Data;
using BagTrace.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Repositories;

public interface IFoundBagRepository : IRepository<FoundBag>
{
    Task<IReadOnlyList<FoundBag>> ListAsync(
        FoundBagStatus? status, BagType? type, DateOnly? date, CancellationToken cancellationToken);
    void Remove(FoundBag bag);
}

public class FoundBagRepository(ApplicationDbContext db) : Repository<FoundBag>(db), IFoundBagRepository
{
    public async Task<IReadOnlyList<FoundBag>> ListAsync(
        FoundBagStatus? status, BagType? type, DateOnly? date, CancellationToken cancellationToken)
    {
        var query = Database.FoundBags.AsNoTracking();
        if (status.HasValue)
            query = query.Where(bag => bag.Status == status.Value);
        if (type.HasValue)
            query = query.Where(bag => bag.BagType == type.Value);
        if (date.HasValue)
        {
            var start = date.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(bag => bag.FoundAtUtc >= start);
            if (date.Value < DateOnly.MaxValue)
            {
                var end = start.AddDays(1);
                query = query.Where(bag => bag.FoundAtUtc < end);
            }
        }

        return await query.OrderByDescending(bag => bag.FoundAtUtc).ThenBy(bag => bag.Reference)
            .ToListAsync(cancellationToken);
    }

    public void Remove(FoundBag bag) => Database.FoundBags.Remove(bag);
}
