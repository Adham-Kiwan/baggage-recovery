using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SkyBook.Web.Helpers;

/// <summary>
/// Turns enum names into readable text ("CarryOn" → "Carry on"). The shared Contracts enums can't carry
/// UI attributes (they're a pure message contract), so the display text is produced here, in the UI layer.
/// </summary>
public static partial class EnumDisplay
{
    public static string Humanize<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        var spaced = CamelCaseBoundary().Replace(value.ToString(), " $1").ToLowerInvariant();
        return char.ToUpperInvariant(spaced[0]) + spaced[1..];
    }

    public static IEnumerable<SelectListItem> SelectList<TEnum>() where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().Select(v => new SelectListItem(Humanize(v), Convert.ToInt32(v).ToString()));

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex CamelCaseBoundary();
}
