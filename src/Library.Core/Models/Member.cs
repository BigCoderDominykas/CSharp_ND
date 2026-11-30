using Library.Core.Services;

namespace Library.Core.Models;

public enum MembershipTier { Basic, Student, Premium }

public class Member
{
    private static int _nextId = 1;

    public int Id { get; private set; } = _nextId++;
    public string Name { get; }
    public MembershipTier Tier { get; }
    public int MaxLoans { get; }
    public int Age { get; }
    public Money OutstandingFines { get; private set; } = Money.Zero;
    public List<Loan> ActiveLoans { get; } = new();
    public List<Loan> History { get; } = new();   // grazintu dalyku istorija

    // Jei maxLoans nenurodytas, imamas pagal nario lygi is LibraryConfig
    public Member(string name, MembershipTier tier = MembershipTier.Basic, int? maxLoans = null, int age = 18)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Name is required.") : name.Trim();
        Tier = tier;
        Age = age;
        MaxLoans = maxLoans ?? LibraryConfig.MaxLoansFor(tier);
    }

    // Baudos uz dar negrazintus veluojancius leidinius (jei butu grazinti siandien)
    public Money PendingFines => ActiveLoans.Aggregate(Money.Zero, (sum, loan) => sum + loan.CalculateFine());

    // Skolintis neleidziama, kai neapmoketos ir busimos baudos kartu pasiekia riba
    public bool HasUnpaidFines => OutstandingFines + PendingFines >= LibraryConfig.FineBlockLimit;
    public bool CanBorrow => ActiveLoans.Count < MaxLoans && !HasUnpaidFines;

    public void AddFine(Money amount) => OutstandingFines += amount;

    internal void RestoreId(int id)
    {
        Id = id;
        _nextId = Math.Max(_nextId, id + 1);
    }

    internal static void ResetIds() => _nextId = 1;

    // Negalima sumoket daugiau nei esi skolingas
    public Money PayFine(Money amount)
    {
        var paid = Money.Min(amount, OutstandingFines);
        OutstandingFines -= paid;
        return paid;
    }

    public override string ToString() =>
        $"#{Id} {Name} [{Tier}] loans {ActiveLoans.Count}/{MaxLoans}, fines {OutstandingFines}" +
        (PendingFines > Money.Zero ? $" (+{PendingFines} for overdue items)" : "");
}
