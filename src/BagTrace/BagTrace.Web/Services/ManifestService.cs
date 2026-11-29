using BaggageRecovery.Contracts.Events.FromSkyBook;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Repositories;

namespace BagTrace.Web.Services;

public class ManifestService(IManifestRepository manifest, ILogger<ManifestService> logger) : IManifestService
{
    public Task<IReadOnlyList<ManifestEntry>> SearchAsync(ManifestSearch search, CancellationToken cancellationToken)
        => manifest.SearchAsync(search.Tag?.Trim().ToUpperInvariant(), search.Flight?.Trim().ToUpperInvariant(), cancellationToken);

    public async Task ApplyCheckInAsync(BagCheckedIn message, CancellationToken cancellationToken)
    {
        if (message.BagId == Guid.Empty || string.IsNullOrWhiteSpace(message.TagNumber))
        {
            logger.LogWarning("Check-in {MessageId} is missing a bag ID or tag", message.MessageId);
            return;
        }

        var tag = message.TagNumber.Trim().ToUpperInvariant();
        var bag = await manifest.FindForUpdateAsync(tag, cancellationToken);
        if (bag is null)
        {
            bag = new ExpectedBag { Id = Guid.NewGuid(), BagId = message.BagId, TagNumber = tag };
            manifest.Add(bag);
        }
        else if (bag.BagId != message.BagId)
        {
            logger.LogWarning("Check-in {MessageId} conflicts with the bag ID already assigned to its tag", message.MessageId);
            return;
        }

        if (bag.LastCheckInAtUtc >= message.OccurredAtUtc)
            return;

        bag.PassengerName = message.PassengerName;
        bag.FlightNumber = message.FlightNumber.Trim().ToUpperInvariant();
        bag.Origin = message.Origin;
        bag.Destination = message.Destination;
        bag.DepartureUtc = message.DepartureUtc;
        bag.BagType = message.BagType;
        bag.Color = message.Color;
        bag.WeightKg = message.WeightKg;
        bag.LastCheckInAtUtc = message.OccurredAtUtc;
    }
}
