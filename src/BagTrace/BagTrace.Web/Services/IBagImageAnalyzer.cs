using BaggageRecovery.Contracts;

namespace BagTrace.Web.Services;

public record BagImageSuggestion(BagType? BagType, string? Color, string? Brand, string? Marks, decimal Confidence);

public interface IBagImageAnalyzer
{
    Task<BagImageSuggestion?> AnalyzeAsync(BagPhoto photo, CancellationToken ct);
}

public sealed class GeminiOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gemini-3.5-flash-lite";
    public int TimeoutSeconds { get; set; } = 20;
}
