using System.Globalization;
using Library.Core.Services;

namespace Library.Core.Extensions;

// Papildomi metodai standartiniams C# tipams
public static class StringExtensions
{
    public static bool ContainsIgnoreCase(this string text, string part) =>
        text.Contains(part, StringComparison.CurrentCultureIgnoreCase);

    // CSV laukas imamas i kabutes, jei jame yra kablelis, kabute ar nauja eilute
    public static string ToCsvField(this string value) =>
        value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
}

public static class DateTimeExtensions
{
    public static string ToIsoDate(this DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // Kiek dienu liko iki datos pagal bibliotekos laika (neigiama - jau praejo)
    public static int DaysUntil(this DateTime date) => (date.Date - LibraryConfig.Today).Days;
}

public static class IntExtensions
{
    // 1 -> "1 day", 3 -> "3 days"
    public static string Pluralize(this int count, string word) => $"{count} {word}{(count == 1 ? "" : "s")}";
}
