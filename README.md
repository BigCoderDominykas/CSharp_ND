# Library Manager

A console application for managing a small library: books, magazines and DVDs, members,
loans, waiting lists and overdue fines. Data is not saved; every run starts from the same sample data
(`SeedData.cs`).

## Running

```
dotnet run --project src/Library.ConsoleApp
```

Requires the .NET 10 SDK. The culture (default `lt-LT`) controls how dates and money are formatted and how
titles are sorted; change it under **s** (Settings).

Try this to see most features: **4** (search by genres) → **b** (borrow an item that is on loan, you join
the waiting list) → **t** (move time forward 40 days) → **o** (overdue report) → **r** (return) → **f** (pay a fine)
→ **5** (edit genres, shows the bit pattern) → **s** (switch format / culture / sorting) → **1** (list).

## Project structure

| Project | Type | Contents |
|---|---|---|
| `src/Library.Core` | Class library (DLL) | Domain model (`Models/`), interfaces (`Interfaces/`), services (`Services/`) |
| `src/Library.ConsoleApp` | Console application (EXE) | Menu, input helpers, command handlers. References `Library.Core` |

## Where each requirement is used

| Requirement | Where |
|---|---|
| Own interface | `ILoanable` ([ILoanable.cs](src/Library.Core/Interfaces/ILoanable.cs)) implemented by `LibraryItem`; `ISearchable<T>` ([ISearchable.cs](src/Library.Core/Interfaces/ISearchable.cs)) implemented by `Catalog` |
| `IComparable<T>` | `LibraryItem.CompareTo`: title, then year, then id ([LibraryItem.cs:46](src/Library.Core/Models/LibraryItem.cs#L46)), used by `List.Sort()` in `Catalog.Sorted`; `Money.CompareTo` |
| `IEquatable<T>` | `LibraryItem.Equals`: same kind and same work, e.g. same ISBN ([LibraryItem.cs:55](src/Library.Core/Models/LibraryItem.cs#L55)); the `HashSet` in `Catalog` uses it to reject duplicates. Also `Money` |
| `IFormattable` | `LibraryItem.ToString(format, provider)` with formats `S`, `T`, `C`, `L` ([LibraryItem.cs:63](src/Library.Core/Models/LibraryItem.cs#L63)); `Money.ToString(format, provider)` ([Money.cs:36](src/Library.Core/Models/Money.cs#L36)). Used as `{item:S}` / `{item:T}` in interpolated strings and with the culture from Settings |
| `switch` with `when` | Fine rules in `Loan.CalculateFine` ([Loan.cs:24](src/Library.Core/Models/Loan.cs#L24)); checkout rules in `LoanService.TryCheckout`; page navigation in `LibraryCommands.ListCatalog` ([LibraryCommands.cs:29](src/Library.ConsoleApp/LibraryCommands.cs#L29)) |
| `Range` type | `Catalog.PageRange` returns a `Range` and `GetPage(Range)` slices with it ([Catalog.Queries.cs:33](src/Library.Core/Services/Catalog.Queries.cs#L33)); `byYear[^n..]` in `Newest`; `..3` in statistics and settings; `text[..(max - 3)]` in `LibraryItem.Shorten` |
| More than one assembly | `Library.Core` (DLL) + `Library.ConsoleApp` (EXE), see `LibraryManager.sln` |
| `sealed` / `partial` class | `sealed`: `Book`, `Magazine`, `Dvd`, `Loan`, `ConsoleMenu`, `LibraryCommands`. `partial`: `Catalog` split into [Catalog.cs](src/Library.Core/Services/Catalog.cs) and [Catalog.Queries.cs](src/Library.Core/Services/Catalog.Queries.cs) |
| Abstract class | `LibraryItem` with abstract `Kind`, `Creator`, `IdentityKey`, `DetailLines` ([LibraryItem.cs:8](src/Library.Core/Models/LibraryItem.cs#L8)) |
| Static constructor | `static LibraryConfig()` sets culture, loan limits, loan periods and fines ([LibraryConfig.cs:19](src/Library.Core/Services/LibraryConfig.cs#L19)) |
| Deconstructor | `LibraryItem.Deconstruct(out title, out year, out genres)`, used in `foreach (var (title, year, genres) in catalog.Newest(3))` in statistics |
| Operator overloading | `Money`: `+ - * == != < > <= >=` ([Money.cs:19](src/Library.Core/Models/Money.cs#L19)) |
| `System.Collections.Generic` | `Dictionary`, `HashSet`, `List` in `Catalog`; `Queue<Member>` waiting lists in `LoanService` |
| `is` operator | `obj is Money other`, `member is null`, `FindMember(id) is not { } member`, `ReturnedOn is { } returned` |
| Default and named arguments | `Member(name, tier = Basic, maxLoans = null, age = 18)`, `Input.ReadInt(prompt, min, max, defaultValue = null)`; named calls like `RegisterMember("Tomas", tier: ..., maxLoans: 15, age: 45)` in [SeedData.cs](src/Library.Core/Services/SeedData.cs) |
| `params` | `Catalog.AddRange(params LibraryItem[])`, `Catalog.AllOf(params Predicate<LibraryItem>[])`, `Input.Choose<T>(prompt, params T[])` |
| Initialization with `out` | `Isbn.TryParse(text, out Isbn)` ([Isbn.cs:11](src/Library.Core/Models/Isbn.cs#L11)); `LoanService.TryCheckout(..., out Loan?, out string)`, `TryReturn(..., out Money fine, ...)`, `Catalog.TryAdd(item, out error)`, `Input.TryReadMoney(prompt, out amount)` |
| Delegates / lambdas | Menu actions (`Action`) in `ConsoleMenu`; sort orders as `Comparison<LibraryItem>` lambdas; search conditions as `Predicate<LibraryItem>` combined by `AllOf`; events `ItemAdded`, `LoanClosed`, `ItemReservedFor` handled with lambdas in `Program.cs` |
| Bitwise operations | `[Flags] enum Genre` with `|`, `&`, `^`, `~`, `<<`, `>>=` in [Genre.cs](src/Library.Core/Models/Genre.cs); genres combined with `|=` when parsing input; *Edit genres* prints the bits; `(i & 1)` in the ISBN checksum |
| `?.`, `?[]`, `??`, `??=` | `?.`: `ItemAdded?.Invoke`, `loans.FindLoan(id)?.ToString()`; `?[]`: `_lastResults?[0].Id` ([LibraryCommands.cs:41](src/Library.ConsoleApp/LibraryCommands.cs#L41)); `??`: `maxLoans ?? LibraryConfig.MaxLoansFor(tier)`; `??=`: `_overdueCache ??= ...`, `queue ??= ...` |
| Pattern matching | `Catalog.Describe` uses type, property and relational patterns like `Book { Pages: > 800 } b` ([Catalog.Queries.cs:56](src/Library.Core/Services/Catalog.Queries.cs#L56)); `Dvd { AgeRating: var rating } when ...` in checkout ([LoanService.cs:59](src/Library.Core/Services/LoanService.cs#L59)); `is "y" or "yes"` in `Input.Confirm`; `ex is ArgumentException or FormatException` |
