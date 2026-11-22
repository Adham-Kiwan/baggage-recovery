namespace SkyBook.Web.Models.ViewModels;

/// <summary>What the shared _Pager partial needs: the page numbers and the filter values to keep in every page link.</summary>
public class PagerViewModel
{
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int FirstItem { get; init; }
    public int LastItem { get; init; }
    public int TotalCount { get; init; }
    public string Action { get; init; } = "";

    /// <summary>Current filters (query string) without "page"; empty values are left out.</summary>
    public Dictionary<string, string> RouteValues { get; init; } = [];

    public static PagerViewModel For<T>(PagedResult<T> result, string action, params (string Key, object? Value)[] filters) => new()
    {
        Page = result.Page,
        TotalPages = result.TotalPages,
        FirstItem = result.FirstItem,
        LastItem = result.LastItem,
        TotalCount = result.TotalCount,
        Action = action,
        RouteValues = filters
            .Where(f => f.Value is not null && f.Value.ToString() is { Length: > 0 } v && v != "False")
            .ToDictionary(f => f.Key, f => f.Value!.ToString()!)
    };

    public Dictionary<string, string> With(int page) => new(RouteValues) { ["page"] = page.ToString() };
}
