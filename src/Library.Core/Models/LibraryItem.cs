using System.Globalization;
using Library.Core.Interfaces;
using Library.Core.Services;

namespace Library.Core.Models;

public abstract class LibraryItem : ILoanable, IComparable<LibraryItem>, IEquatable<LibraryItem>, IFormattable, ICloneable
{
    private const string RowFormat = "{0,4} | {1,-8} | {2,-32} | {3,-20} | {4,4} | {5,9} | {6}";
    private static int _nextId = 1;

    public int Id { get; private set; } = _nextId++;
    public string Title { get; }
    public int Year { get; }
    public Genre Genres { get; set; }
    public bool IsAvailable { get; private set; } = true;
    public int TimesBorrowed { get; private set; }

    protected LibraryItem(string title, int year, Genre genres)
    {
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("Title is required.") : title.Trim();
        Year = year;
        Genres = genres;
    }

    public abstract string Kind { get; }
    public abstract string Creator { get; }          // autorius, rezisierius arba leidejas
    protected abstract string IdentityKey { get; }
    protected abstract IEnumerable<string> DetailLines(IFormatProvider provider);

    public virtual TimeSpan LoanPeriod => LibraryConfig.LoanPeriodFor(Kind);
    public virtual Money DailyFine => LibraryConfig.DailyFineFor(Kind);

    public void MarkBorrowed()
    {
        if (!IsAvailable)
            throw new InvalidOperationException($"'{Title}' is already on loan.");
        IsAvailable = false;
        TimesBorrowed++;
    }

    public void MarkReturned() => IsAvailable = true;

    // Visi laukai yra reiksmes arba nekeiciami objektai (string, Isbn), todel MemberwiseClone
    // duoda pilnai nepriklausoma kopija. Kopija turi ta pati Id - tai tas pats leidinys, ne naujas egzempliorius.
    public LibraryItem Clone() => (LibraryItem)MemberwiseClone();

    object ICloneable.Clone() => Clone();

    // Naudojama tik ikeliant is duomenu bazes, kad id ir statistika liktu tokie patys
    internal void Restore(int id, int timesBorrowed)
    {
        Id = id;
        TimesBorrowed = timesBorrowed;
        _nextId = Math.Max(_nextId, id + 1);
    }

    internal void RestoreAsBorrowed() => IsAvailable = false;   // be TimesBorrowed++

    internal static void ResetIds() => _nextId = 1;

    public int CompareTo(LibraryItem? other)
    {
        if (other is null) return 1;
        int result = string.Compare(Title, other.Title, LibraryConfig.Culture, CompareOptions.IgnoreCase);
        if (result == 0) result = Year.CompareTo(other.Year);
        return result != 0 ? result : Id.CompareTo(other.Id);
    }

    // Lygus, jei tos pacios rusies ir apraso ta pati kurini (pvz ISBN)
    public bool Equals(LibraryItem? other) =>
        other is not null && GetType() == other.GetType()
        && string.Equals(IdentityKey, other.IdentityKey, StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => obj is LibraryItem other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(GetType(), IdentityKey.ToUpperInvariant());

    // Formatai S - trumpas, T - pavadinimas, C - katalogas, L - ilgas
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        var provider = formatProvider ?? LibraryConfig.Culture;
        return (format ?? "S").ToUpperInvariant() switch
        {
            "S" or "G" => $"#{Id} {Title} ({Year})",
            "T" => Title,
            "C" => string.Format(provider, RowFormat, Id, Kind, Shorten(Title, 32), Shorten(Creator, 20), Year,
                DailyFine.ToString("C", provider), IsAvailable ? "available" : "on loan"),
            "L" => string.Join(Environment.NewLine, LongLines(provider)),
            _ => throw new FormatException($"Unknown format '{format}'. Use S, T, C or L."),
        };
    }

    public override string ToString() => ToString("S", null);

    public static string CatalogHeader => string.Format(RowFormat, "Id", "Kind", "Title", "Creator", "Year", "Fine/day", "Status");

    public void Deconstruct(out string title, out int year, out Genre genres)
    {
        title = Title;
        year = Year;
        genres = Genres;
    }

    private IEnumerable<string> LongLines(IFormatProvider provider)
    {
        yield return $"{Kind} #{Id}: {Title}";
        yield return $"  Year:        {Year}";
        yield return $"  Genres:      {Genres.ToDisplay()}";
        foreach (var line in DetailLines(provider))
            yield return "  " + line;
        yield return $"  Loan period: {LoanPeriod.TotalDays} days";
        yield return $"  Daily fine:  {DailyFine.ToString("C", provider)}";
        yield return $"  Status:      {(IsAvailable ? "available" : "on loan")}, borrowed {TimesBorrowed} time(s)";
    }

    private static string Shorten(string text, int max) => text.Length <= max ? text : text[..(max - 3)] + "...";
}
