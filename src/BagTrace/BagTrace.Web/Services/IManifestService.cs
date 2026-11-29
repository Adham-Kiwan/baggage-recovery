using BaggageRecovery.Contracts.Events.FromSkyBook;
using BagTrace.Web.Models.ViewModels;

namespace BagTrace.Web.Services;

public interface IManifestService
{
    Task<IReadOnlyList<ManifestEntry>> SearchAsync(ManifestSearch search, CancellationToken cancellationToken);
    Task ApplyCheckInAsync(BagCheckedIn message, CancellationToken cancellationToken);
}
