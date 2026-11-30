using System.Text;
using Library.ConsoleApp;
using Library.ConsoleApp.UI;
using Library.Core.Models;
using Library.Core.Services;
using Library.Data;
using Library.Data.Records;

Console.OutputEncoding = Encoding.UTF8;

var catalog = new Catalog();
var loans = new LoanService(catalog);

// Duomenu baze laikoma salia exe failo. Paleidus su --reset viskas pradedama is naujo.
LibraryDatabase? database = new LibraryDatabase(Path.Combine(AppContext.BaseDirectory, "library.db"));
try
{
    if (args.Contains("--reset"))
        database.Reset();

    if (database.Load(catalog, loans))
    {
        Notify($"Loaded {catalog.Count} items, {loans.Members.Count} members and {loans.AllLoans().Count()} loans from the database.");
    }
    else
    {
        SeedData.Populate(catalog, loans);
        database.Save(catalog, loans);
        Notify($"Created a new database with sample data: {database.FilePath}");
    }
}
catch (StorageException ex)
{
    // Be duomenu bazes programa vis tiek veikia, tik niekas neissaugoma
    Warn($"{ex.Message}{Environment.NewLine}    Continuing with sample data. Changes will NOT be saved.");
    database = null;
    catalog = new Catalog();
    loans = new LoanService(catalog);
    SeedData.Populate(catalog, loans);
}

// subscribe po pradiniu duomenu ikelimo, kad jie nesukeltu pranesimu
catalog.ItemAdded += item => Notify($"Added to catalog: {item}");
loans.LoanClosed += (loan, fine) =>
{
    if (fine > Money.Zero)
        Notify($"{loan.Member.Name} now owes {loan.Member.OutstandingFines} in total.");
};
loans.ItemReservedFor += (member, item) => Notify($"Message to {member.Name}: '{item.Title}' is waiting for you.");

// Tie patys ivykiai irasomi ir i veiksmu zurnala duomenu bazeje
catalog.ItemAdded += item => LogActivity(ActivityType.ItemAdded, $"{item:S} ({item.Kind})");
loans.LoanOpened += loan => LogActivity(ActivityType.Borrowed, $"{loan.Item:S} by {loan.Member.Name}, due {loan.DueOn:yyyy-MM-dd}");
loans.LoanClosed += (loan, fine) =>
    LogActivity(ActivityType.Returned, $"{loan.Item:S} by {loan.Member.Name}" + (fine > Money.Zero ? $", fine {fine}" : ""));

var commands = new LibraryCommands(catalog, loans, database);

var menu = new ConsoleMenu("LIBRARY MANAGER")
    .Add('1', "List catalog", commands.ListCatalog)
    .Add('2', "Item details", commands.ShowItem)
    .Add('3', "Add item", commands.AddItem)
    .Add('4', "Search", commands.Search)
    .Add('5', "Edit genres", commands.EditGenres)
    .Add('6', "Statistics", commands.ShowStatistics)
    .Add('7', "Reports", commands.ShowReports)
    .Add('v', "Recently viewed", commands.ShowRecentlyViewed)
    .Add('m', "Members", commands.ListMembers)
    .Add('c', "Member card", commands.ShowMemberCard)
    .Add('n', "New member", commands.RegisterMember)
    .Add('b', "Borrow item", commands.Checkout)
    .Add('r', "Return item", commands.Return)
    .Add('f', "Pay fine", commands.PayFine)
    .Add('o', "Overdue report", commands.OverdueReport)
    .Add('t', "Move time forward", commands.MoveTime)
    .Add('h', "History from database", commands.ShowDatabaseHistory)
    .Add('e', "Export catalog to CSV", commands.ExportCsv)
    .Add('s', "Settings (format, culture, sorting)", commands.ChangeSettings);

// Po kiekvieno sekmingo veiksmo busena issaugoma, todel nieko neprarandama net uzdarius langa.
// Nepavykes veiksmas nutruksta su klaida pries pakeisdamas duomenis, todel saugoti nera ko
// (be to, iseinant viskas issaugoma dar karta).
menu.CommandExecuted += (_, e) =>
{
    if (!e.Failed)
        SaveChanges($"after '{e.Label}'");
};

menu.Run(() => $"Today {LibraryConfig.Today.ToString("d", LibraryConfig.Culture)} | {catalog.Count} items | " +
               $"{loans.Members.Count} members | {loans.ActiveLoans.Count} on loan | culture {LibraryConfig.Culture.Name}" +
               (database is null ? " | NOT SAVING" : ""));

SaveChanges("on exit");
Console.WriteLine("Goodbye!");

void SaveChanges(string when)
{
    if (database is null)
        return;
    try
    {
        database.Save(catalog, loans);
    }
    catch (StorageException ex)
    {
        Warn($"Changes were not saved {when}: {ex.Message}");
    }
}

void LogActivity(ActivityType type, string message)
{
    try
    {
        database?.Log(type, message);
    }
    catch (StorageException ex)
    {
        // zurnalo klaida neturi sugadinti paties veiksmo (pvz. grazinimo)
        Warn($"Activity log: {ex.Message}");
    }
}

static void Notify(string message)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"  * {message}");
    Console.ResetColor();
}

static void Warn(string message)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"  ! {message}");
    Console.ResetColor();
}
