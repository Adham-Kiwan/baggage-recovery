using System.Globalization;

namespace SkyBook.Web.Helpers;

/// <summary>One money format everywhere (page, timeline, notifications, FakePay): "25.00 EUR".</summary>
public static class Money
{
    public static string Format(decimal amount, string currency) =>
        amount.ToString("0.00", CultureInfo.InvariantCulture) + " " + currency;
}
