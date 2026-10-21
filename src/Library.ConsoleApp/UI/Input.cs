using System.Globalization;
using Library.Core.Models;
using Library.Core.Services;

namespace Library.ConsoleApp.UI;

// Ismetama, kai konsoleje nebera ivesties (pvz. baigesi nukreiptas failas)
internal sealed class InputEndedException : Exception;

// Pagalbines funkcijos patikrintoms reiksmems is konsoles nuskaityti
internal static class Input
{
    public static string ReadLine(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim() ?? throw new InputEndedException();
    }

    public static string ReadText(string prompt, bool required = true)
    {
        while (true)
        {
            var text = ReadLine(required ? $"{prompt}: " : $"{prompt} (Enter to skip): ");
            if (text.Length > 0 || !required) return text;
            Console.WriteLine("  A value is required.");
        }
    }

    public static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue, int? defaultValue = null)
    {
        while (true)
        {
            var text = ReadLine(defaultValue is null ? $"{prompt}: " : $"{prompt} [{defaultValue}]: ");
            if (text.Length == 0 && defaultValue is int fallback)
                return fallback;
            if (int.TryParse(text, out int value) && value >= min && value <= max)
                return value;
            Console.WriteLine($"  Enter a whole number from {min} to {max}.");
        }
    }

    public static bool TryReadMoney(string prompt, out Money amount)
    {
        bool ok = decimal.TryParse(ReadLine($"{prompt}: "), NumberStyles.Number, LibraryConfig.Culture, out var value);
        amount = ok ? Money.FromDecimal(value) : Money.Zero;
        return ok;
    }

    // Parodo sunumeruota sarasa ir grazina pasirinkta reiksme
    public static T Choose<T>(string prompt, params T[] options)
    {
        for (int i = 0; i < options.Length; i++)
            Console.WriteLine($"  {i + 1}) {options[i]}");
        return options[ReadInt(prompt, 1, options.Length, defaultValue: 1) - 1];
    }

    public static bool Confirm(string prompt) => ReadLine($"{prompt} [y/N]: ").ToLowerInvariant() is "y" or "yes" or "t" or "taip";

    // Nuskaito zanrus ir sujungia bitwise or
    public static Genre ReadGenres(string prompt, bool allowNone = true)
    {
        Console.WriteLine($"  Genres: {Genre.All.ToDisplay()}");
        while (true)
        {
            var result = Genre.None;
            var unknown = new List<string>();
            foreach (var token in ReadLine($"{prompt}: ").Split([',', ' '], StringSplitOptions.RemoveEmptyEntries))
            {
                if (Enum.TryParse(token, ignoreCase: true, out Genre genre) && genre != Genre.All)
                    result |= genre;
                else
                    unknown.Add(token);
            }

            if (unknown.Count > 0)
                Console.WriteLine($"  Unknown genre(s): {string.Join(", ", unknown)}");
            else if (result == Genre.None && !allowNone)
                Console.WriteLine("  Choose at least one genre.");
            else
                return result;
        }
    }
}
