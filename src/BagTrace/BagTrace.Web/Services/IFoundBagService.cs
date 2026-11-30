using BagTrace.Web.Models.ViewModels;

namespace BagTrace.Web.Services;

public enum FoundBagChange
{
    Saved,
    Missing,
    Conflict
}

public interface IFoundBagService
{
    Task<IReadOnlyList<FoundBagDetails>> ListAsync(FoundBagList filters, CancellationToken cancellationToken);
    Task<FoundBagDetails?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<Guid> CreateAsync(FoundBagForm form, CancellationToken cancellationToken);
    Task<FoundBagChange> UpdateAsync(Guid id, FoundBagForm form, CancellationToken cancellationToken);
    Task<FoundBagChange> DeleteAsync(Guid id, string? version, CancellationToken cancellationToken);
    Task<BagPhoto?> OpenPhotoAsync(Guid id, CancellationToken cancellationToken);
}
