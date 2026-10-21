using System.Text;
using Library.ConsoleApp;
using Library.ConsoleApp.UI;
using Library.Core.Models;
using Library.Core.Services;

Console.OutputEncoding = Encoding.UTF8;

var catalog = new Catalog();
var loans = new LoanService(catalog);
SeedData.Populate(catalog, loans);

// Prenumeruojame po pradiniu duomenu ikelimo, kad jie nesukeltu pranesimu
catalog.ItemAdded += item => Notify($"Added to catalog: {item}");
loans.LoanClosed += (loan, fine) =>
{
    if (fine > Money.Zero)
        Notify($"{loan.Member.Name} now owes {loan.Member.OutstandingFines} in total.");
};
loans.ItemReservedFor += (member, item) => Notify($"Message to {member.Name}: '{item.Title}' is waiting for you.");

var commands = new LibraryCommands(catalog, loans);

new ConsoleMenu("LIBRARY MANAGER")
    .Add('1', "List catalog", commands.ListCatalog)
    .Add('2', "Item details", commands.ShowItem)
    .Add('3', "Add item", commands.AddItem)
    .Add('4', "Search", commands.Search)
    .Add('5', "Edit genres", commands.EditGenres)
    .Add('6', "Statistics", commands.ShowStatistics)
    .Add('m', "Members", commands.ListMembers)
    .Add('n', "New member", commands.RegisterMember)
    .Add('b', "Borrow item", commands.Checkout)
    .Add('r', "Return item", commands.Return)
    .Add('f', "Pay fine", commands.PayFine)
    .Add('o', "Overdue report", commands.OverdueReport)
    .Add('t', "Move time forward", commands.MoveTime)
    .Add('s', "Settings (format, culture, sorting)", commands.ChangeSettings)
    .Run(() => $"Today {LibraryConfig.Today.ToString("d", LibraryConfig.Culture)} | {catalog.Count} items | " +
               $"{loans.Members.Count} members | {loans.ActiveLoans.Count} on loan | culture {LibraryConfig.Culture.Name}");

Console.WriteLine("Goodbye!");

static void Notify(string message)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"  * {message}");
    Console.ResetColor();
}
