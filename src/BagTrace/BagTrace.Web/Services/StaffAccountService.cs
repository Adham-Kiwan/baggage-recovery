using System.Data;
using BagTrace.Web.Data;
using BagTrace.Web.Models;
using BagTrace.Web.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Services;

public class StaffAccountService(UserManager<ApplicationUser> users, IUnitOfWork work) : IStaffAccountService
{
    public async Task<IReadOnlyList<StaffAccount>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await users.Users.AsNoTracking().OrderBy(user => user.FullName).ThenBy(user => user.Email)
            .ToListAsync(cancellationToken);
        var accounts = new List<StaffAccount>(rows.Count);
        foreach (var user in rows)
            accounts.Add(await ToAccountAsync(user));
        return accounts;
    }

    public async Task<StaffAccount?> FindAsync(string id)
        => await users.FindByIdAsync(id) is { } user ? await ToAccountAsync(user) : null;

    public async Task<IdentityResult> CreateAsync(StaffCreateForm form, CancellationToken cancellationToken)
    {
        await using var transaction = await work.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var email = form.Email.Trim();
        var user = new ApplicationUser
        {
            FullName = form.FullName.Trim(), Email = email, UserName = email, EmailConfirmed = true
        };
        var result = await users.CreateAsync(user, form.Password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, form.Role);

        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<IdentityResult?> UpdateAsync(
        string id, string actorId, StaffEditForm form, CancellationToken cancellationToken)
    {
        await using var transaction = await work.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (!await IsActiveAdminAsync(actorId, cancellationToken))
            return Failure("Your account can no longer administer staff.");

        var user = await users.FindByIdAsync(id);
        if (user is null)
            return null;
        if (id == actorId && form.Role != "Admin")
            return Failure("You cannot change your own Admin role.");

        var roles = await users.GetRolesAsync(user);
        var roleChanged = roles.Count != 1 || roles[0] != form.Role;
        var email = form.Email.Trim();
        var emailChanged = email != user.Email;
        user.FullName = form.FullName.Trim();
        user.Email = email;
        user.UserName = email;

        var result = roleChanged || emailChanged
            ? await users.UpdateSecurityStampAsync(user)
            : await users.UpdateAsync(user);
        if (result.Succeeded && roleChanged)
        {
            result = await users.RemoveFromRolesAsync(user, roles);
            if (result.Succeeded)
                result = await users.AddToRoleAsync(user, form.Role);
        }

        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<IdentityResult?> DeactivateAsync(string id, string actorId, CancellationToken cancellationToken)
    {
        if (id == actorId)
            return Failure("You cannot deactivate your own account.");

        await using var transaction = await work.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (!await IsActiveAdminAsync(actorId, cancellationToken))
            return Failure("Your account can no longer administer staff.");

        var user = await users.FindByIdAsync(id);
        if (user is null)
            return null;
        if (!user.IsActive)
            return IdentityResult.Success;

        user.IsActive = false;
        var result = await users.UpdateSecurityStampAsync(user);
        if (result.Succeeded)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<bool> IsActiveAdminAsync(string id, CancellationToken cancellationToken)
    {
        // Read the acting admin again inside the transaction so concurrent demotions cannot remove every admin.
        var actor = await users.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id, cancellationToken);
        return actor is { IsActive: true } && await users.IsInRoleAsync(actor, "Admin");
    }

    private async Task<StaffAccount> ToAccountAsync(ApplicationUser user)
        => new(user.Id, user.FullName, user.Email ?? user.UserName ?? "",
            string.Join(", ", await users.GetRolesAsync(user)), user.IsActive);

    private static IdentityResult Failure(string description)
        => IdentityResult.Failed(new IdentityError { Description = description });
}
