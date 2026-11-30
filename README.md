# Library Manager

A console application for managing a small library: books, magazines and DVDs, members,
loans, waiting lists and overdue fines. Everything is saved in an SQLite database through Entity Framework Core.
On the first run the database is created and filled with sample data (`SeedData.cs`).

## Running

```
dotnet run --project src/Library.ConsoleApp
dotnet run --project src/Library.ConsoleApp -- --reset     # delete the database and start from sample data again
```

Requires the .NET 10 SDK (NuGet restores `Microsoft.EntityFrameworkCore.Sqlite`). The database file `library.db`
is created next to the executable (`src/Library.ConsoleApp/bin/Debug/net10.0/`); **h** shows the full path.
The state is saved after every menu command, so nothing is lost if the window is closed.
The culture (default `lt-LT`) controls how dates and money are formatted and how titles are sorted; change it
under **s** (Settings).

Try this to see most features: **4** (search by genres) → **b** (borrow an item that is on loan, you join
the waiting list) → **t** (move time forward 40 days) → **o** (overdue report) → **r** (return) → **f** (pay a fine)
→ **5** (edit genres, shows the bit pattern) → **s** (switch format / culture / sorting) → **1** (list).

For the second assignment: **2** (open a few items) → **v** (recently viewed) → **7** (LINQ reports) → **c** (member card)
→ **h** (statistics and activity log read from the database) → **e** (export to CSV) → quit and start again: the data is still there.

## Project structure

| Project | Type | Contents |
|---|---|---|
| `src/Library.Core` | Class library (DLL) | Domain model (`Models/`), interfaces (`Interfaces/`), services (`Services/`), exceptions (`Exceptions/`), generic collection (`Collections/`), extension methods (`Extensions/`) |
| `src/Library.Data` | Class library (DLL) | Entity Framework: `LibraryDbContext`, table classes (`Records/`), mapping and `LibraryDatabase`. References `Library.Core` |
| `src/Library.ConsoleApp` | Console application (EXE) | Menu, input helpers, command handlers. References `Library.Core` and `Library.Data` |

The domain classes do not know about EF. `Library.Data` has its own record classes for the tables and maps between
them (`RecordMapper`). To restore ids and loans on load, `Library.Core` exposes a few `internal` methods to
`Library.Data` (`InternalsVisibleTo` in `Library.Core.csproj`).

## Where each requirement is used (assignment 1)

| Requirement | Where |
|---|---|
| Own interface | `ILoanable` ([ILoanable.cs](src/Library.Core/Interfaces/ILoanable.cs)) implemented by `LibraryItem`; `ISearchable<T>` ([ISearchable.cs](src/Library.Core/Interfaces/ISearchable.cs)) implemented by `Catalog` |
| `IComparable<T>` | `LibraryItem.CompareTo`: title, then year, then id ([LibraryItem.cs:62](src/Library.Core/Models/LibraryItem.cs#L62)), used by `List.Sort()` in `Catalog.Sorted`; `Money.CompareTo` |
| `IEquatable<T>` | `LibraryItem.Equals`: same kind and same work, e.g. same ISBN ([LibraryItem.cs:71](src/Library.Core/Models/LibraryItem.cs#L71)); the `HashSet` in `Catalog` uses it to reject duplicates. Also `Money` |
| `IFormattable` | `LibraryItem.ToString(format, provider)` with formats `S`, `T`, `C`, `L` ([LibraryItem.cs:79](src/Library.Core/Models/LibraryItem.cs#L79)); `Money.ToString(format, provider)` ([Money.cs:36](src/Library.Core/Models/Money.cs#L36)). Used as `{item:S}` / `{item:T}` in interpolated strings and with the culture from Settings |
| `switch` with `when` | Fine rules in `Loan.CalculateFine` ([Loan.cs:31](src/Library.Core/Models/Loan.cs#L31)); checkout rules in `LoanService.TryCheckout`; page navigation in `LibraryCommands.ListCatalog` ([LibraryCommands.cs:32](src/Library.ConsoleApp/LibraryCommands.cs#L32)) |
| `Range` type | `Catalog.PageRange` returns a `Range` and `GetPage(Range)` slices with it ([Catalog.Queries.cs:32](src/Library.Core/Services/Catalog.Queries.cs#L32)); `byYear[^n..]` in `Newest`; `..3` in statistics and settings; `text[..(max - 3)]` in `LibraryItem.Shorten` |
| More than one assembly | `Library.Core` (DLL) + `Library.Data` (DLL) + `Library.ConsoleApp` (EXE), see `LibraryManager.sln` |
| `sealed` / `partial` class | `sealed`: `Book`, `Magazine`, `Dvd`, `Loan`, `ConsoleMenu`, `LibraryCommands`. `partial`: `Catalog` split into [Catalog.cs](src/Library.Core/Services/Catalog.cs) and [Catalog.Queries.cs](src/Library.Core/Services/Catalog.Queries.cs) |
| Abstract class | `LibraryItem` with abstract `Kind`, `Creator`, `IdentityKey`, `DetailLines` ([LibraryItem.cs:7](src/Library.Core/Models/LibraryItem.cs#L7)) |
| Static constructor | `static LibraryConfig()` sets culture, loan limits, loan periods and fines ([LibraryConfig.cs:18](src/Library.Core/Services/LibraryConfig.cs#L18)) |
| Deconstructor | `LibraryItem.Deconstruct(out title, out year, out genres)`, used in `foreach (var (title, year, genres) in catalog.Newest(3))` in statistics |
| Operator overloading | `Money`: `+ - * == != < > <= >=` ([Money.cs:19](src/Library.Core/Models/Money.cs#L19)) |
| `System.Collections.Generic` | `Dictionary`, `HashSet`, `List` in `Catalog`; `Queue<Member>` waiting lists in `LoanService` |
| `is` operator | `obj is Money other`, `member is null`, `FindMember(id) is not { } member`, `ReturnedOn is { } returned` |
| Default and named arguments | `Member(name, tier = Basic, maxLoans = null, age = 18)`, `Input.ReadInt(prompt, min, max, defaultValue = null)`; named calls like `RegisterMember("Tomas", tier: ..., maxLoans: 15, age: 45)` in [SeedData.cs](src/Library.Core/Services/SeedData.cs) |
| `params` | `Catalog.AddRange(params LibraryItem[])`, `Catalog.AllOf(params Predicate<LibraryItem>[])`, `Input.Choose<T>(prompt, params T[])` |
| Initialization with `out` | `Isbn.TryParse(text, out Isbn)` ([Isbn.cs:9](src/Library.Core/Models/Isbn.cs#L9)); `LoanService.TryCheckout(..., out Loan?, out string)`, `TryReturn(..., out Money fine, ...)`, `Catalog.TryAdd(item, out error)`, `Input.TryReadMoney(prompt, out amount)` |
| Delegates / lambdas | Menu actions (`Action`) in `ConsoleMenu`; sort orders as `Comparison<LibraryItem>` lambdas; search conditions as `Predicate<LibraryItem>` combined by `AllOf`; events `ItemAdded`, `LoanClosed`, `ItemReservedFor` handled with lambdas in `Program.cs` |
| Bitwise operations | `[Flags] enum Genre` with `|`, `&`, `^`, `~`, `<<`, `>>=` in [Genre.cs](src/Library.Core/Models/Genre.cs); genres combined with `|=` when parsing input; *Edit genres* prints the bits; `(i & 1)` in the ISBN checksum |
| `?.`, `?[]`, `??`, `??=` | `?.`: `ItemAdded?.Invoke`, `loans.FindLoan(id)?.ToString()`; `?[]`: `_lastResults?[0].Id` ([LibraryCommands.cs:46](src/Library.ConsoleApp/LibraryCommands.cs#L46)); `??`: `maxLoans ?? LibraryConfig.MaxLoansFor(tier)`; `??=`: `_overdueCache ??= ...`, `queue ??= ...` |
| Pattern matching | `Catalog.Describe` uses type, property and relational patterns like `Book { Pages: > 800 } b` ([Catalog.Queries.cs:55](src/Library.Core/Services/Catalog.Queries.cs#L55)); `Dvd { AgeRating: var rating } when ...` in checkout ([LoanService.cs:87](src/Library.Core/Services/LoanService.cs#L87)); `is "y" or "yes"` in `Input.Confirm`; `ex is ArgumentException or FormatException` |

## Where each requirement is used (assignment 2)

| Requirement | Where |
|---|---|
| `IEnumerable<T>` | `RecentList<T>` ([RecentList.cs:8](src/Library.Core/Collections/RecentList.cs#L8)), a fixed-size "most recent first" list used for recently viewed items and recent searches. `Catalog` is also `IEnumerable<LibraryItem>` ([Catalog.cs:44](src/Library.Core/Services/Catalog.cs#L44)), so LINQ works on it directly |
| `IEnumerator<T>` | `RecentList<T>.Enumerator` ([RecentList.cs:96](src/Library.Core/Collections/RecentList.cs#L96)): walks the ring buffer, `Current` throws before the start or after the end, `MoveNext`/`Reset` throw if the list was changed during the loop (version check), `Dispose` |
| Iterator (`yield`) | `Catalog.GetEnumerator()` returns items in id order; `LoanService.DueWithin(days)` with `yield return` and `yield break` ([LoanService.cs:28](src/Library.Core/Services/LoanService.cs#L28)); `LoanService.WaitlistEntries()` |
| Extending C# types | `string.ContainsIgnoreCase`, `string.ToCsvField`, `DateTime.ToIsoDate`, `DateTime.DaysUntil`, `int.Pluralize` in [BuiltInTypeExtensions.cs](src/Library.Core/Extensions/BuiltInTypeExtensions.cs) |
| Own exception types | `LibraryException` (base), `ItemNotFoundException`, `MemberNotFoundException`, `DuplicateItemException` in [LibraryExceptions.cs](src/Library.Core/Exceptions/LibraryExceptions.cs); `StorageException` in [StorageException.cs](src/Library.Data/StorageException.cs). Thrown by `Catalog.Get`, `Catalog.Add`, `LoanService.GetMember`, `LibraryDatabase`; caught in `ConsoleMenu` and `Program.cs` |
| `try`-`catch` where errors may occur | Database: every operation goes through `LibraryDatabase.Execute`, which turns SQLite/EF errors into `StorageException` ([LibraryDatabase.cs:120](src/Library.Data/LibraryDatabase.cs#L120)); while loading, `ItemNotFoundException` / `MemberNotFoundException` become a `StorageException` that names the missing id; loading the culture from settings (`CultureNotFoundException`). `Program.cs`: startup (falls back to sample data if the database is broken), autosave and activity log. File writing in `ExportCsv` ([LibraryCommands.cs:375](src/Library.ConsoleApp/LibraryCommands.cs#L375)). Menu commands in `ConsoleMenu` |
| Own generic type | `RecentList<T>` |
| Generic type with `where` | `RecentList<T> where T : IEquatable<T>`: needed to move an item that is added again to the front instead of storing it twice. Used as `RecentList<LibraryItem>` and `RecentList<string>`. Also `Upsert<TRecord>(...) where TRecord : class, IRecord` ([LibraryDatabase.cs:144](src/Library.Data/LibraryDatabase.cs#L144)) |
| Generic extension method | `WithAnyGenre<T>(...) where T : LibraryItem` (keeps the type, e.g. `IEnumerable<Book>`), `SumMoney<T>`, `JoinWith<T>` in [EnumerableExtensions.cs](src/Library.Core/Extensions/EnumerableExtensions.cs) |
| Extension deconstructor | In [DeconstructExtensions.cs](src/Library.Core/Extensions/DeconstructExtensions.cs). Main one: `Deconstruct(this DateTime, out year, out month, out day)` for a built-in type that cannot be changed, used in *Reports* to group loans by month (`var (year, month, _) = loan.BorrowedOn;`). Also `Deconstruct(this Loan, ...)` and `Deconstruct(this Member, ...)`, used as `foreach (var (item, member, dueOn) in loans.DueWithin(7))` and `var (name, tier, fines) = member;` |
| `ICloneable` | `RecentList<T>.Clone()` gives an independent copy of the list. *Recently viewed* ([LibraryCommands.cs:56](src/Library.ConsoleApp/LibraryCommands.cs#L56)) lets you open several items in a row; every opening moves that item to the front of the original list, so the menu numbers would shift. The menu therefore shows the copy, whose order stays fixed. `LibraryItem.Clone()` ([LibraryItem.cs:46](src/Library.Core/Models/LibraryItem.cs#L46)): *Edit genres* changes a copy first and shows a preview, the real item is changed only after confirming |
| Events | New `ConsoleMenu.CommandExecuted` (`EventHandler<MenuCommandEventArgs>`): after every command that did not fail (`e.Failed`), the state is saved to the database; new `LoanService.LoanOpened`. `ItemAdded`, `LoanOpened` and `LoanClosed` are also written to the activity log in the database ([Program.cs](src/Library.ConsoleApp/Program.cs)) |
| LINQ | *Reports* (`ShowReports`, [LibraryCommands.cs:256](src/Library.ConsoleApp/LibraryCommands.cs#L256)): query syntax `from ... group ... by ... into ... orderby ... select`, `OfType<Book>`, `GroupBy`, `Average`, `Take`; *Member card*: `Concat`, `SelectMany`, `GroupBy`; LINQ to Entities in `LibraryDatabase` (`GroupBy` by month, `Count`/`Sum` over navigation properties, `Any`) |
| Database and Entity Framework | SQLite + EF Core in `Library.Data`. [LibraryDbContext.cs](src/Library.Data/LibraryDbContext.cs): tables Items (TPH inheritance: `BookRecord`, `MagazineRecord`, `DvdRecord` with a `Kind` discriminator), Members, Loans (foreign keys to items and members), Waitlist (composite key), Settings, Activity; enums stored as text, unique index on ISBN. [LibraryDatabase.cs](src/Library.Data/LibraryDatabase.cs): load on startup, save with change tracking (`CurrentValues.SetValues`), activity log, report queries shown under **h** |
