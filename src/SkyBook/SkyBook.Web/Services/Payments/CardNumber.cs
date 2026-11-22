using System.Globalization;

namespace SkyBook.Web.Services.Payments;

/// <summary>
/// Pure card helpers used by the validation attributes (server side) and the FakePay gateway.
/// Nothing here stores or logs a card number.
/// </summary>
public static class CardNumber
{
    /// <summary>Digits only ("4242 4242-4242 4242" → "4242424242424242").</summary>
    public static string Normalize(string? value) => new((value ?? "").Where(char.IsAsciiDigit).ToArray());

    /// <summary>
    /// Luhn checksum (what real gateways check first): from the right, double every second digit, subtract 9 if it is
    /// above 9, and the total must be a multiple of 10. Catches typos such as one wrong or two swapped digits.
    /// </summary>
    public static bool IsLuhnValid(string? value)
    {
        var digits = Normalize(value);
        if (digits.Length is < 12 or > 19) return false;
        var sum = 0;
        var doubleIt = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var d = digits[i] - '0';
            if (doubleIt) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
            doubleIt = !doubleIt;
        }
        return sum % 10 == 0;
    }

    /// <summary>Brand guess from the first digits (display only).</summary>
    public static string Brand(string digits) => digits switch
    {
        _ when digits.StartsWith('4') => "Visa",
        _ when digits.Length >= 2 && int.Parse(digits[..2]) is >= 51 and <= 55 => "Mastercard",
        _ when digits.Length >= 4 && int.Parse(digits[..4]) is >= 2221 and <= 2720 => "Mastercard",
        _ when digits.StartsWith("34") || digits.StartsWith("37") => "Amex",
        _ when digits.StartsWith("6011") || digits.StartsWith("65") => "Discover",
        _ => "Card"
    };

    public static string Last4(string digits) => digits.Length >= 4 ? digits[^4..] : digits;

    /// <summary>
    /// Parses "MM/YY" (also "MM / YY" or "MM/YYYY"). A card is valid THROUGH the last day of its expiry month.
    /// Returns false for bad formats, past dates or more than 20 years ahead.
    /// </summary>
    public static bool IsExpiryValid(string? value, DateTime nowUtc)
    {
        var parts = (value ?? "").Replace(" ", "").Split('/');
        if (parts.Length != 2 || parts[0].Length is < 1 or > 2 || parts[1].Length is not (2 or 4)) return false;
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var month) || month is < 1 or > 12) return false;
        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var year)) return false;
        if (parts[1].Length == 2) year += 2000;

        var firstDayAfterExpiry = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
        return firstDayAfterExpiry > nowUtc && year <= nowUtc.Year + 20;
    }
}
