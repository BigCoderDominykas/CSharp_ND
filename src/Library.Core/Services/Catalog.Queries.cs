using Library.Core.Models;

namespace Library.Core.Services;

public partial class Catalog
{
    public static readonly Dictionary<string, Comparison<LibraryItem>> SortOrders = new()
    {
        ["title"] = (a, b) => a.CompareTo(b),
        ["year"] = (a, b) => a.Year != b.Year ? a.Year.CompareTo(b.Year) : a.CompareTo(b),
        ["creator"] = (a, b) => string.Compare(a.Creator, b.Creator, StringComparison.CurrentCultureIgnoreCase),
        ["popularity"] = (a, b) => b.TimesBorrowed.CompareTo(a.TimesBorrowed),
    };

    public IEnumerable<LibraryItem> Search(Predicate<LibraryItem> match) => _items.Values.Where(item => match(item));

    public IEnumerable<LibraryItem> ByGenres(Genre genres, bool matchAll = false) =>
        Search(item => matchAll ? item.Genres.HasAll(genres) : item.Genres.HasAny(genres));

    // Sujungia kelias salygas i viena, kuri reikalauja visu
    public static Predicate<LibraryItem> AllOf(params Predicate<LibraryItem>[] conditions) =>
        item => conditions.All(condition => condition(item));

    // Be palyginimo funkcijos naudojama IComparable tvarka (pagal pavadinima)
    public LibraryItem[] Sorted(Comparison<LibraryItem>? comparison = null)
    {
        var list = new List<LibraryItem>(_items.Values);
        if (comparison is null) list.Sort(); else list.Sort(comparison);
        return list.ToArray();
    }

    public static Range PageRange(int page, int pageSize) => (page * pageSize)..((page + 1) * pageSize);

    public int PageCount(int pageSize) => Math.Max(1, (Count + pageSize - 1) / pageSize);

    public LibraryItem[] GetPage(Range range, Comparison<LibraryItem>? order = null)
    {
        var all = Sorted(order);
        int start = Math.Clamp(range.Start.GetOffset(all.Length), 0, all.Length);
        int end = Math.Clamp(range.End.GetOffset(all.Length), start, all.Length);
        return all[start..end];
    }

    public IEnumerable<LibraryItem> Newest(int count)
    {
        var byYear = Sorted(SortOrders["year"]);
        return byYear[^Math.Min(count, byYear.Length)..].Reverse();
    }

    public Genre GenresInUse() => _items.Values.Aggregate(Genre.None, (acc, item) => acc | item.Genres);

    // Trumpas aprasymas, parenkamas pagal sablonus
    public static string Describe(LibraryItem item) => item switch
    {
        Book { Pages: > 800 } b => $"A huge book by {b.Author} ({b.Pages} pages) - you get extra time to read it.",
        Book { Year: < 1950 } b => $"A classic by {b.Author}, first published in {b.Year}.",
        Book b when b.Genres.HasAny(Genre.Kids) => $"A children's book by {b.Author}.",
        Book b => $"A book by {b.Author}.",
        Dvd { AgeRating: >= 18 } d => $"An adults-only film by {d.Director}.",
        Dvd d when d.Minutes > 150 => $"A long film ({d.Minutes} min) - plan an evening for it.",
        Dvd d => $"A film by {d.Director}.",
        Magazine { IssueNumber: 1 } m => $"The very first issue of {m.Title}!",
        Magazine m => $"Issue {m.IssueNumber} of {m.Title} from {m.Publisher}.",
        _ => "An item of unknown kind.",
    };
}
