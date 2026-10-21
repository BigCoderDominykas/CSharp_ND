using System.Globalization;
using Library.ConsoleApp.UI;
using Library.Core.Models;
using Library.Core.Services;

namespace Library.ConsoleApp;

// Veiksmai, kuriuos iskviecia meniu punktai
internal sealed class LibraryCommands(Catalog catalog, LoanService loans)
{
    private const int PageSize = 6;
    private string _format = "C";
    private string _orderName = "title";
    private LibraryItem[]? _lastResults;   // paskutines paieskos rezultatai

    private Comparison<LibraryItem> Order => Catalog.SortOrders[_orderName];
    private static CultureInfo Culture => LibraryConfig.Culture;

    public void ListCatalog()
    {
        int page = 0, pages = catalog.PageCount(PageSize);
        while (true)
        {
            PrintItems(catalog.GetPage(Catalog.PageRange(page, PageSize), Order));
            Console.WriteLine($"Page {page + 1}/{pages}, sorted by {_orderName}");

            switch (Input.ReadLine("[n]ext, [p]revious, page number or Enter to go back: ").ToLowerInvariant())
            {
                case "n" when page < pages - 1: page++; break;
                case "p" when page > 0: page--; break;
                case "n" or "p": Console.WriteLine("  There are no more pages in that direction."); break;
                case var text when int.TryParse(text, out int number) && number >= 1 && number <= pages: page = number - 1; break;
                default: return;
            }
        }
    }

    public void ShowItem()
    {
        // Po paieskos pirmas rezultatas pasiulomas kaip numatytasis
        int id = Input.ReadInt("Item id", min: 1, defaultValue: _lastResults?[0].Id);
        if (!catalog.TryGet(id, out var item))
        {
            Console.WriteLine($"No item with id {id}.");
            return;
        }

        Console.WriteLine(item.ToString("L", Culture));
        Console.WriteLine(Catalog.Describe(item));
        Console.WriteLine(loans.FindLoan(id)?.ToString() ?? "Not on loan right now.");
        var waiting = loans.WaitingFor(id).Select(m => m.Name).ToList();
        if (waiting.Count > 0)
            Console.WriteLine($"Waiting list: {string.Join(", ", waiting)}");
    }

    public void AddItem()
    {
        var kind = Input.Choose("Kind", "Book", "Magazine", "DVD");
        var title = Input.ReadText("Title");
        int year = Input.ReadInt("Year", min: 1450, max: LibraryConfig.Today.Year);
        var genres = Input.ReadGenres("Genres (comma separated, Enter for none)");

        LibraryItem item = kind switch
        {
            "Book" => new Book(title, Input.ReadText("Author"), ReadIsbn(), year, pages: Input.ReadInt("Pages", min: 1), genres: genres),
            "Magazine" => new Magazine(title, Input.ReadText("Publisher"), issueNumber: Input.ReadInt("Issue number", min: 1), year: year, genres: genres),
            _ => new Dvd(title, Input.ReadText("Director"), year, minutes: Input.ReadInt("Length in minutes", min: 1),
                ageRating: Input.ReadInt("Age rating", min: 0, max: 21, defaultValue: 0), genres: genres),
        };

        if (!catalog.TryAdd(item, out var error))
            Console.WriteLine(error);
    }

    public void Search()
    {
        var mode = Input.Choose("Search by", "Title or creator", "Genres", "Several conditions");
        var condition = mode switch
        {
            "Title or creator" => TextCondition(Input.ReadText("Text to find")),
            "Genres" => GenreCondition(Input.ReadGenres("Genres", allowNone: false), Input.Confirm("Must have ALL of these genres?")),
            _ => BuildCombinedCondition(),
        };

        var found = catalog.Search(condition).ToArray();
        Array.Sort(found, Order);
        PrintItems(found);
        Console.WriteLine($"{found.Length} item(s) found.");
        _lastResults = found.Length > 0 ? found : null;
    }

    public void EditGenres()
    {
        if (!catalog.TryGet(Input.ReadInt("Item id", min: 1), out var item))
        {
            Console.WriteLine("No such item.");
            return;
        }

        var before = item.Genres;
        Console.WriteLine($"Current: {before.ToBits()}  {before.ToDisplay()}");
        var action = Input.Choose("What to do", "Add", "Remove", "Toggle", "Replace");
        var genres = Input.ReadGenres("Genres");
        item.Genres = action switch
        {
            "Add" => before.With(genres),
            "Remove" => before.Without(genres),
            "Toggle" => before.Toggle(genres),
            _ => genres,
        };

        Console.WriteLine($"Before:  {before.ToBits()}  {before.ToDisplay()}");
        Console.WriteLine($"Change:  {genres.ToBits()}  ({action})");
        Console.WriteLine($"After:   {item.Genres.ToBits()}  {item.Genres.ToDisplay()}");
    }

    public void ShowStatistics()
    {
        var used = catalog.GenresInUse();
        Console.WriteLine($"Items in catalog: {catalog.Count}");
        Console.WriteLine($"Genres in use: {used.CountFlags()} of {Genre.All.CountFlags()} ({used.ToBits()})");
        foreach (var genre in Genre.All.Split())
        {
            int count = catalog.ByGenres(genre).Count();
            Console.WriteLine($"  {genre,-11} {new string('#', count)} {count}");
        }

        Console.WriteLine("Newest items:");
        foreach (var (title, year, genres) in catalog.Newest(3))
            Console.WriteLine($"  {year}  {title}  [{genres.ToDisplay()}]");

        Console.WriteLine("Most borrowed:");
        foreach (var item in catalog.GetPage(..3, Catalog.SortOrders["popularity"]).Where(i => i.TimesBorrowed > 0))
            Console.WriteLine($"  {item.TimesBorrowed}x  {item:S}");

        var totalFines = loans.Members.Aggregate(Money.Zero, (sum, m) => sum + m.OutstandingFines);
        Console.WriteLine($"Active loans: {loans.ActiveLoans.Count}, overdue: {loans.Overdue().Count}, unpaid fines: {totalFines}");
    }

    public void ListMembers()
    {
        foreach (var member in loans.Members)
        {
            Console.WriteLine(member);
            member.ActiveLoans.ForEach(loan => Console.WriteLine($"     {loan}"));
            if (member.History.Count > 0)
            {
                // paskutiniai trys grazinti leidiniai
                var recent = member.History.ToArray()[^Math.Min(3, member.History.Count)..];
                Console.WriteLine($"     recently returned: {string.Join(", ", recent.Select(l => l.Item.Title))}");
            }
        }
    }

    public void RegisterMember()
    {
        var name = Input.ReadText("Name");
        var tier = Input.Choose("Membership", Enum.GetValues<MembershipTier>());
        int age = Input.ReadInt("Age", min: 1, max: 120);
        int limit = Input.ReadInt($"Loan limit (0 = default for {tier})", min: 0, max: 50, defaultValue: 0);
        Console.WriteLine($"Registered {loans.RegisterMember(name, tier, maxLoans: limit == 0 ? null : limit, age: age)}");
    }

    public void Checkout()
    {
        loans.TryCheckout(Input.ReadInt("Member id", min: 1), Input.ReadInt("Item id", min: 1), out _, out var message);
        Console.WriteLine(message);
    }

    public void Return()
    {
        loans.TryReturn(Input.ReadInt("Item id", min: 1), out _, out var message);
        Console.WriteLine(message);
    }

    public void PayFine()
    {
        var member = loans.FindMember(Input.ReadInt("Member id", min: 1));
        if (member is not { OutstandingFines: var owed } || owed <= Money.Zero)
        {
            Console.WriteLine(member is null ? "No such member." : $"{member.Name} owes nothing.");
            return;
        }

        Console.WriteLine($"{member.Name} owes {owed}.");
        if (Input.TryReadMoney("Amount to pay", out var amount) && amount > Money.Zero)
            Console.WriteLine($"Paid {member.PayFine(amount)}. Still owed: {member.OutstandingFines}.");
        else
            Console.WriteLine("That is not a valid amount.");
    }

    public void OverdueReport()
    {
        var overdue = loans.Overdue();
        foreach (var loan in overdue)
            Console.WriteLine($"{loan.DaysOverdue(),3} days  {loan.CalculateFine().ToString("C", Culture),9}  " +
                              $"{loan.Item:T} ({loan.Item.Kind}) - {loan.Member.Name} [{loan.Member.Tier}]");

        Console.WriteLine(overdue.Count == 0
            ? "Nothing is overdue. Try 'Move time forward'."
            : $"Fines if everything was returned today: {overdue.Aggregate(Money.Zero, (sum, l) => sum + l.CalculateFine())}");
    }

    public void MoveTime()
    {
        LibraryConfig.DayOffset += Input.ReadInt("Days to move forward (negative goes back)", min: -365, max: 365, defaultValue: 7);
        loans.InvalidateCache();
        Console.WriteLine($"Today is now {LibraryConfig.Today.ToString("D", Culture)}.");
    }

    public void ChangeSettings()
    {
        _format = Input.Choose("List format (C = catalog table, S = short, L = long)", "C", "S", "L");
        LibraryConfig.Culture = CultureInfo.GetCultureInfo(Input.Choose("Culture for dates, money and sorting", "lt-LT", "en-US", "de-DE"));
        _orderName = Input.Choose("Sort catalog by", Catalog.SortOrders.Keys.ToArray());

        Console.WriteLine($"Sample date:  {LibraryConfig.Today.ToString("D", Culture)}");
        Console.WriteLine($"Sample money: {Money.FromDecimal(1234.5m).ToString("C", Culture)}");
        PrintItems(catalog.GetPage(..3, Order));
    }

    private static Predicate<LibraryItem> TextCondition(string text) => item =>
        item.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
        item.Creator.Contains(text, StringComparison.CurrentCultureIgnoreCase);

    private static Predicate<LibraryItem> GenreCondition(Genre genres, bool matchAll) =>
        item => matchAll ? item.Genres.HasAll(genres) : item.Genres.HasAny(genres);

    // Is pasirinktu salygu sudaroma viena bendra salyga
    private static Predicate<LibraryItem> BuildCombinedCondition()
    {
        var conditions = new List<Predicate<LibraryItem>>();
        if (Input.ReadText("Title or creator contains", required: false) is { Length: > 0 } text)
            conditions.Add(TextCondition(text));
        if (Input.ReadGenres("Has any of genres (Enter for any)") is var genres && genres != Genre.None)
            conditions.Add(GenreCondition(genres, matchAll: false));
        if (Input.ReadInt("Published in or after", defaultValue: 0) is var fromYear and > 0)
            conditions.Add(item => item.Year >= fromYear);
        if (Input.Choose("Kind", "Any", "Book", "Magazine", "DVD") is var kind && kind != "Any")
            conditions.Add(item => item.Kind == kind);
        if (Input.Confirm("Only available items?"))
            conditions.Add(item => item.IsAvailable);
        return Catalog.AllOf(conditions.ToArray());
    }

    private void PrintItems(IEnumerable<LibraryItem> items)
    {
        if (_format == "C")
            Console.WriteLine($"{LibraryItem.CatalogHeader}\n{new string('-', LibraryItem.CatalogHeader.Length + 6)}");
        foreach (var item in items)
            Console.WriteLine(item.ToString(_format, Culture) + (_format == "L" ? "\n" : ""));
    }

    private static Isbn ReadIsbn()
    {
        Isbn isbn;
        while (!Isbn.TryParse(Input.ReadText("ISBN-13 (e.g. 978-0-306-40615-7)"), out isbn))
            Console.WriteLine("  Invalid ISBN-13: it needs 13 digits and a correct check digit.");
        return isbn;
    }
}
