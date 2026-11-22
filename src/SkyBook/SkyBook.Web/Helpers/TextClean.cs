namespace SkyBook.Web.Helpers;

/// <summary>Small string helpers for text that comes from forms or from BagTrace messages.</summary>
public static class TextClean
{
    /// <summary>Trims; empty/whitespace becomes null.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Cuts text to the column length, so a long staff note can't make the message fail forever.</summary>
    public static string? Truncate(string? value, int max) => value is null || value.Length <= max ? value : value[..max];

    /// <summary>Clean + Truncate.</summary>
    public static string? CleanTo(string? value, int max) => Truncate(Clean(value), max);

    /// <summary>A timestamp from the future (bad clock / hand-typed test) is capped to now, so it can't make later messages look stale.</summary>
    public static DateTime CapToNow(DateTime utc, DateTime nowUtc) => utc > nowUtc ? nowUtc : utc;
}
