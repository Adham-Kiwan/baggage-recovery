using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Repositories;

namespace BagTrace.Web.Services;

public interface IMatchingService
{
    Task<IReadOnlyList<RankedBag>> RankAsync(LostCase item, IEnumerable<MatchCandidate> decisions, CancellationToken ct);
    RankedBag Score(LostCase item, FoundBag bag);
}

public sealed class MatchingService(IFoundBagRepository bags, IConfiguration configuration) : IMatchingService
{
    private readonly int dateWindowDays = Math.Clamp(configuration.GetValue("Matching:DateWindowDays", 7), 0, 30);

    public async Task<IReadOnlyList<RankedBag>> RankAsync(LostCase item, IEnumerable<MatchCandidate> decisions, CancellationToken ct)
    {
        var decided = decisions.Where(x => x.Decision != MatchDecision.Released).Select(x => x.FoundBagId).ToHashSet();
        var available = await bags.ListAsync(FoundBagStatus.InStorage, null, null, ct);
        return available.Where(bag => !decided.Contains(bag.Id)).Select(bag => Score(item, bag))
            .Where(candidate => candidate.Score > 0)
            .OrderByDescending(candidate => candidate.ExactTag).ThenByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Reference, StringComparer.Ordinal).ThenBy(candidate => candidate.BagId)
            .Take(10).ToList();
    }

    public RankedBag Score(LostCase item, FoundBag bag)
    {
        var expectedTag = ReadableTag(item.TagNumber);
        var foundTag = ReadableTag(bag.TagNumber);
        if (expectedTag is not null && foundTag is not null && !Equal(expectedTag, foundTag))
            return Describe(new RankedBag(bag.Id, bag.Reference, 0, "Conflicting baggage tags", false)
                { ConflictingTag = true }, item, bag);
        if (Equal(expectedTag, foundTag))
            return Describe(new RankedBag(bag.Id, bag.Reference, 100, "Exact baggage tag +100", true), item, bag);

        var reasons = new List<string>();
        var score = 0;
        var locationTokens = bag.Location.Split([' ', ',', '/', '-', '→', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
        if (locationTokens.Any(token => Equal(token, item.Destination) || Equal(token, item.Origin) || Equal(token, item.FlightNumber)))
            Add(30, "Flight or route");
        if (Equal(item.Color, bag.Color))
            Add(20, "Colour");
        if (item.BagType == bag.BagType)
            Add(20, "Baggage type");
        if (Equal(item.Brand, bag.Brand))
            Add(15, "Brand");
        if (item.FlightDateUtc != default && bag.FoundAtUtc != default &&
            Math.Abs((bag.FoundAtUtc.Date - item.FlightDateUtc.Date).Days) <= dateWindowDays)
            Add(15, $"Within {dateWindowDays} UTC days");

        return Describe(new RankedBag(bag.Id, bag.Reference, score, string.Join(", ", reasons), false), item, bag);

        void Add(int points, string reason)
        {
            score += points;
            reasons.Add($"{reason} +{points}");
        }
    }

    private static string? ReadableTag(string? value)
    {
        var tag = value?.Trim();
        if (string.IsNullOrEmpty(tag) || !tag.Any(char.IsLetterOrDigit) ||
            new[] { "unknown", "unreadable", "none", "n/a", "na" }.Contains(tag, StringComparer.OrdinalIgnoreCase))
            return null;
        return tag;
    }

    private static RankedBag Describe(RankedBag result, LostCase item, FoundBag bag)
    {
        var differences = new List<string>();
        if (item.BagType != bag.BagType)
            differences.Add($"Type: expected {OpsDisplay.Label(item.BagType)}");
        Compare("Colour", item.Color, bag.Color);
        Compare("Brand", item.Brand, bag.Brand);
        return result with
        {
            HasPhoto = !string.IsNullOrEmpty(bag.PhotoFileName),
            Attributes = $"{OpsDisplay.Label(bag.BagType)} · {bag.Color} · {bag.Brand ?? "Brand unknown"} · {bag.Location} · {bag.FoundAtUtc:yyyy-MM-dd} UTC · Tag {ReadableTag(bag.TagNumber) ?? "unavailable"}",
            Mismatches = string.Join(" · ", differences)
        };

        void Compare(string label, string? expected, string? actual)
        {
            if (!string.IsNullOrWhiteSpace(expected) && !string.IsNullOrWhiteSpace(actual) && !Equal(expected, actual))
                differences.Add($"{label}: expected {expected}");
        }
    }

    private static bool Equal(string? left, string? right) => !string.IsNullOrWhiteSpace(left)
        && string.Equals(left.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);
}
