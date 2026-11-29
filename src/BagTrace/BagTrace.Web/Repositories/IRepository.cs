using BagTrace.Web.Data;

namespace BagTrace.Web.Repositories;

public interface IRepository<TEntity> where TEntity : class
{
    Task<TEntity?> FindAsync(Guid id, CancellationToken cancellationToken);
    void Add(TEntity entity);
}

public class Repository<TEntity>(ApplicationDbContext db) : IRepository<TEntity> where TEntity : class
{
    protected ApplicationDbContext Database { get; } = db;

    public async Task<TEntity?> FindAsync(Guid id, CancellationToken cancellationToken)
        => await Database.Set<TEntity>().FindAsync([id], cancellationToken);

    public void Add(TEntity entity) => Database.Set<TEntity>().Add(entity);
}
