using System.Data;
using BagTrace.Web.Data;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Services;

public class FoundBagService(IFoundBagRepository bags, IUnitOfWork work, IBagPhotoStorage photos,
    ICaseRecoveryRepository recovery) : IFoundBagService
{
    public async Task<IReadOnlyList<FoundBagDetails>> ListAsync(FoundBagList filters, CancellationToken cancellationToken)
    {
        var rows = await bags.ListAsync(filters.Status, filters.Type, filters.Date, cancellationToken);
        return rows.Select(FoundBagDetails.FromEntity).ToList();
    }

    public async Task<FoundBagDetails?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var bag = await bags.FindAsync(id, cancellationToken);
        return bag is null ? null : FoundBagDetails.FromEntity(bag);
    }

    public async Task<Guid> CreateAsync(FoundBagForm form, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var bag = new FoundBag { Id = id, Reference = $"FB-{id:N}" };
        ApplyForm(bag, form);
        bags.Add(bag);
        await SaveWithPhotoAsync(bag, form.Photo, cancellationToken);
        return id;
    }

    public async Task<FoundBagChange> UpdateAsync(Guid id, FoundBagForm form, CancellationToken cancellationToken)
    {
        var bag = await bags.FindAsync(id, cancellationToken);
        if (bag is null)
            return FoundBagChange.Missing;
        if (bag.Status != FoundBagStatus.InStorage || !MatchesVersion(bag, form.Version))
            return FoundBagChange.Conflict;

        ApplyForm(bag, form);
        try
        {
            await SaveWithPhotoAsync(bag, form.Photo, cancellationToken);
            return FoundBagChange.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return FoundBagChange.Conflict;
        }
    }

    public async Task<FoundBagChange> DeleteAsync(Guid id, string? version, CancellationToken cancellationToken)
    {
        await using var transaction = await work.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var bag = await recovery.LockBagAsync(id, cancellationToken);
        if (bag is null)
            return FoundBagChange.Missing;
        if (bag.Status != FoundBagStatus.InStorage || !MatchesVersion(bag, version) ||
            await recovery.HasMatchHistoryAsync(id, cancellationToken))
            return FoundBagChange.Conflict;

        bags.Remove(bag);
        try
        {
            await work.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return FoundBagChange.Conflict;
        }

        if (bag.PhotoFileName is { } fileName)
            photos.Delete(fileName);
        return FoundBagChange.Saved;
    }

    public async Task<BagPhoto?> OpenPhotoAsync(Guid id, CancellationToken cancellationToken)
    {
        var bag = await bags.FindAsync(id, cancellationToken);
        return bag?.PhotoFileName is { } fileName ? photos.Open(fileName) : null;
    }

    private async Task SaveWithPhotoAsync(FoundBag bag, IFormFile? photo, CancellationToken cancellationToken)
    {
        if (photo is null)
        {
            await work.SaveChangesAsync(cancellationToken);
            return;
        }

        var previous = bag.PhotoFileName;
        var replacement = await photos.SaveAsync(photo, cancellationToken);
        bag.PhotoFileName = replacement;
        try
        {
            // Finish the save and cleanup even if the browser disconnects after the file is written.
            await work.SaveChangesAsync();
        }
        catch
        {
            bag.PhotoFileName = previous;
            photos.Delete(replacement);
            throw;
        }

        if (previous is not null)
            photos.Delete(previous);
    }

    private static bool MatchesVersion(FoundBag bag, string? version)
        => Convert.ToBase64String(bag.RowVersion) == version;

    private static void ApplyForm(FoundBag bag, FoundBagForm form)
    {
        bag.Location = form.Location.Trim();
        bag.FoundAtUtc = DateTime.SpecifyKind(form.FoundAtUtc!.Value, DateTimeKind.Utc);
        bag.BagType = form.BagType!.Value;
        bag.Color = form.Color.Trim();
        bag.Brand = form.Brand?.Trim();
        bag.TagNumber = form.TagNumber?.Trim().ToUpperInvariant();
        bag.Marks = form.Marks?.Trim();
    }
}
