using System.Globalization;
using Library.ConsoleApp.UI;
using Library.Core.Collections;
using Library.Core.Extensions;
using Library.Core.Models;
using Library.Core.Services;
using Library.Data;

namespace Library.ConsoleApp;

// Veiksmai, kuriuos iskviecia meniu punktai. database == null, jei duomenu baze nepasiekiama.
internal sealed class LibraryCommands(Catalog catalog, LoanService loans, LibraryDatabase? database)
{
    private const int PageSize = 6;
    private string _format = "C";
    private string _orderName = "title";
    private LibraryItem[]? _lastResults;   // paskutines paieskos rezultatai
    private readonly RecentList<LibraryItem> _recentlyViewed = new(5);
    private readonly RecentList<string> _recentSearches = new(3);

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

        PrintDetails(item);
    }

    public void ShowRecentlyViewed()
    {
        if (_recentlyViewed.Count == 0)
        {
            Console.WriteLine("You have not opened any items yet. Use 'Item details' first.");
            return;
        }

        // Kiekvienas atidarymas perkelia leidini i originalaus saraso prieki. Jei rodytume originala,
        // numeriai po kiekvieno pasirinkimo pasislinktu, todel visa laika rodoma pradine kopija.
        var snapshot = _recentlyViewed.Clone();
        while (true)
        {
            int number = 1;
            foreach (var item in snapshot)
                Console.WriteLine($"  {number++}) {item:S}");

            int choice = Input.ReadInt("Open which one (0 = back)", min: 0, max: snapshot.Count, defaultValue: 0);
            if (choice == 0)
                return;
            PrintDetails(snapshot[choice - 1]);
            Console.WriteLine();
        }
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
            "Title or creator" => TextCondition(ReadSearchText()),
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
        var item = catalog.Get(Input.ReadInt("Item id", min: 1));   // ItemNotFoundException pagauna meniu

        var before = item.Genres;
        Console.WriteLine($"Current: {before.ToBits()}  {before.ToDisplay()}");
        var action = Input.Choose("What to do", "Add", "Remove", "Toggle", "Replace");
        var genres = Input.ReadGenres("Genres");

        // Pakeitimas pirma pritaikomas kopijai, originalas keiciamas tik patvirtinus
        var preview = item.Clone();
        preview.Genres = action switch
        {
            "Add" => before.With(genres),
            "Remove" => before.Without(genres),
            "Toggle" => before.Toggle(genres),
            _ => genres,
        };

        Console.WriteLine($"Before:  {before.ToBits()}  {before.ToDisplay()}");
        Console.WriteLine($"Change:  {genres.ToBits()}  ({action})");
        Console.WriteLine($"After:   {preview.Genres.ToBits()}  {preview.Genres.ToDisplay()}");

        if (Input.Confirm("Save this change?"))
        {
            item.Genres = preview.Genres;
            Console.WriteLine("Saved.");
        }
        else
        {
            Console.WriteLine($"Discarded, '{item.Title}' still has: {item.Genres.ToDisplay()}");
        }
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

    public void ShowReports()
    {
        Console.WriteLine("Items by kind:");
        var byKind = from item in catalog
                     group item by item.Kind into kindGroup
                     orderby kindGroup.Count() descending
                     select new { Kind = kindGroup.Key, Total = kindGroup.Count(), OnLoan = kindGroup.Count(i => !i.IsAvailable) };
        foreach (var row in byKind)
            Console.WriteLine($"  {row.Kind,-9} {row.Total,3} total, {row.OnLoan} on loan");

        Console.WriteLine("Average book length by genre:");
        var books = catalog.OfType<Book>().ToList();
        foreach (var genre in Genre.All.Split())
        {
            var matching = books.WithAnyGenre(genre).ToList();
            if (matching.Count > 0)
                Console.WriteLine($"  {genre,-11} {matching.Average(b => b.Pages),5:F0} pages  ({matching.Count.Pluralize("book")})");
        }

        Console.WriteLine("Most active members (all loans):");
        var mostActive = loans.AllLoans()
            .GroupBy(loan => loan.Member)
            .Select(g => new { Member = g.Key, Count = g.Count(), Fines = g.SumMoney(loan => loan.CalculateFine()) })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Member.Name)
            .Take(3);
        foreach (var row in mostActive)
        {
            var (name, tier, _) = row.Member;
            Console.WriteLine($"  {name} [{tier}]: {row.Count.Pluralize("loan")}, fines {row.Fines.ToString("C", Culture)}");
        }

        var idle = loans.Members.Where(m => m.ActiveLoans.Count == 0 && m.History.Count == 0).ToList();
        if (idle.Count > 0)
            Console.WriteLine($"Members who never borrowed: {idle.JoinWith(m => m.Name)}");

        Console.WriteLine("Loans and late returns by month:");
        var byMonth = loans.AllLoans()
            .GroupBy(loan =>
            {
                var (year, month, _) = loan.BorrowedOn;   // DateTime isplestinis dekonstruktorius
                return (Year: year, Month: month);
            })
            .OrderBy(g => g.Key)
            .Select(g => (g.Key, Count: g.Count(), Late: g.Count(loan => loan.DaysOverdue() > 0)));
        foreach (var ((year, month), count, late) in byMonth)
            Console.WriteLine($"  {year}-{month:D2}  {count.Pluralize("loan")}, {late} late");

        Console.WriteLine("Due in the next 7 days:");
        int shown = 0;
        foreach (var (item, member, dueOn) in loans.DueWithin(7))
        {
            Console.WriteLine($"  {dueOn.ToIsoDate()} (in {dueOn.DaysUntil().Pluralize("day")})  {item:T} - {member.Name}");
            shown++;
        }
        if (shown == 0)
            Console.WriteLine("  nothing");
    }

    public void ShowMemberCard()
    {
        var member = loans.GetMember(Input.ReadInt("Member id", min: 1));   // MemberNotFoundException pagauna meniu
        var (name, tier, fines) = member;
        Console.WriteLine($"{name}, {tier} member, age {member.Age}, owes {fines.ToString("C", Culture)}");

        var allLoans = member.ActiveLoans.Concat(member.History).OrderByDescending(l => l.BorrowedOn).ToList();
        if (allLoans.Count == 0)
        {
            Console.WriteLine("  Has not borrowed anything yet.");
            return;
        }

        foreach (var loan in allLoans)
            Console.WriteLine($"  {loan.BorrowedOn.ToIsoDate()}  {loan}");

        // Megstamiausi zanrai pagal visus pasiskolintus leidinius
        var favourites = allLoans
            .SelectMany(loan => loan.Item.Genres.Split())
            .GroupBy(genre => genre)
            .OrderByDescending(g => g.Count())
            .Take(3)
            .JoinWith(g => $"{g.Key} ({g.Count()})");
        Console.WriteLine($"Favourite genres: {(favourites.Length > 0 ? favourites : "-")}");

        var waitingFor = catalog.Where(item => loans.WaitingFor(item.Id).Contains(member)).ToList();
        if (waitingFor.Count > 0)
            Console.WriteLine($"Waiting for: {waitingFor.JoinWith(item => item.Title)}");
    }

    public void ShowDatabaseHistory()
    {
        if (database is null)
        {
            Console.WriteLine("The database is not available in this session.");
            return;
        }

        Console.WriteLine($"Database file: {database.FilePath}");
        Console.WriteLine($"Items stored: {database.ItemsByKind().JoinWith(pair => $"{pair.Key} {pair.Value}")}");

        Console.WriteLine("Loans per month:");
        foreach (var (year, month, count) in database.LoansPerMonth())
            Console.WriteLine($"  {year}-{month:D2}  {new string('#', count)} {count}");

        Console.WriteLine("Top borrowers:");
        foreach (var row in database.TopBorrowers(5))
            Console.WriteLine($"  {row.Name,-22} {row.Loans.Pluralize("loan"),-9} late {row.LateReturns}, fines {row.FinesCharged.ToString("C", Culture)}");

        var never = database.NeverBorrowed();
        Console.WriteLine($"Never borrowed ({never.Count}): {never.Take(5).JoinWith()}{(never.Count > 5 ? ", ..." : "")}");

        Console.WriteLine("Latest activity:");
        var activity = database.RecentActivity(10);
        foreach (var entry in activity)
            Console.WriteLine($"  {entry.LibraryDate.ToIsoDate()}  {entry.Type,-9}  {entry.Message}");
        if (activity.Count == 0)
            Console.WriteLine("  nothing yet - borrow, return or add something");
    }

    public void ExportCsv()
    {
        var name = Input.ReadText("File name", required: false);
        var lines = catalog
            .Select(item => string.Join(",", item.Id, item.Kind, item.Title.ToCsvField(), item.Creator.ToCsvField(),
                item.Year, item.Genres.ToDisplay().ToCsvField(), item.IsAvailable ? "yes" : "no"))
            .Prepend("Id,Kind,Title,Creator,Year,Genres,Available");

        try
        {
            var path = Path.GetFullPath(name.Length > 0 ? name : "catalog.csv");
            File.WriteAllLines(path, lines);
            Console.WriteLine($"Exported {catalog.Count.Pluralize("item")} to {path}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Console.WriteLine($"Could not write the file: {ex.Message}");
        }
    }

    private void PrintDetails(LibraryItem item)
    {
        Console.WriteLine(item.ToString("L", Culture));
        Console.WriteLine(Catalog.Describe(item));
        Console.WriteLine(loans.FindLoan(item.Id)?.ToString() ?? "Not on loan right now.");
        var waiting = loans.WaitingFor(item.Id).Select(m => m.Name).ToList();
        if (waiting.Count > 0)
            Console.WriteLine($"Waiting list: {string.Join(", ", waiting)}");
        _recentlyViewed.Add(item);
    }

    private string ReadSearchText()
    {
        if (_recentSearches.Count > 0)
            Console.WriteLine($"  Recent searches: {_recentSearches.JoinWith(text => $"\"{text}\"")}");
        var text = Input.ReadText("Text to find");
        _recentSearches.Add(text);
        return text;
    }

    private static Predicate<LibraryItem> TextCondition(string text) => item =>
        item.Title.ContainsIgnoreCase(text) || item.Creator.ContainsIgnoreCase(text);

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
