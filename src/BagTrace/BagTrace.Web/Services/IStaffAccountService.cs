using BagTrace.Web.Models.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace BagTrace.Web.Services;

public interface IStaffAccountService
{
    Task<IReadOnlyList<StaffAccount>> ListAsync(CancellationToken cancellationToken);
    Task<StaffAccount?> FindAsync(string id);
    Task<IdentityResult> CreateAsync(StaffCreateForm form, CancellationToken cancellationToken);
    Task<IdentityResult?> UpdateAsync(string id, string actorId, StaffEditForm form, CancellationToken cancellationToken);
    Task<IdentityResult?> DeactivateAsync(string id, string actorId, CancellationToken cancellationToken);
}
