using Library.Core.Services;

namespace Library.Core.Models;

public sealed class Loan(LibraryItem item, Member member, DateTime borrowedOn)
{
    private static int _nextId = 1;

    public int Id { get; private set; } = _nextId++;
    public LibraryItem Item { get; } = item;
    public Member Member { get; } = member;
    public DateTime BorrowedOn { get; } = borrowedOn;
    public DateTime DueOn { get; } = borrowedOn + item.LoanPeriod;
    public DateTime? ReturnedOn { get; internal set; }

    internal void RestoreId(int id)
    {
        Id = id;
        _nextId = Math.Max(_nextId, id + 1);
    }

    internal static void ResetIds() => _nextId = 1;

    public int DaysOverdue() => Math.Max(0, ((ReturnedOn ?? LibraryConfig.Today) - DueOn).Days);

    public Money CalculateFine()
    {
        int days = DaysOverdue();
        Money fine;

        switch (Item)
        {
            case var _ when days == 0:
                fine = Money.Zero;
                break;
            case Book { Pages: > 500 } when days <= LibraryConfig.GraceDays:
                fine = Money.Zero;   // keliu dienu buferis ilgoms knygoms
                break;
            case Book { Pages: > 500 }:
                fine = Item.DailyFine * (days - LibraryConfig.GraceDays);
                break;
            case Magazine when days > 30:
                fine = Money.FromDecimal(5m);   // menesi negrazintas zurnalas laikomas pamestu
                break;
            case Dvd when days > 7:
                fine = Item.DailyFine * 7 + Item.DailyFine * 2 * (days - 7);   // Po savaites bauda padvigubeja
                break;
            default:
                fine = Item.DailyFine * days;
                break;
        }

        fine = Member.Tier switch
        {
            MembershipTier.Premium => fine * 0.5m,
            MembershipTier.Student => fine * 0.75m,
            _ => fine,
        };
        return Money.Min(fine, LibraryConfig.MaxFine);
    }

    public override string ToString()
    {
        var text = $"{Item} -> {Member.Name}, " + (ReturnedOn is { } returned ? $"returned {returned:yyyy-MM-dd}" : $"due {DueOn:yyyy-MM-dd}");
        int overdue = DaysOverdue();
        return overdue > 0 ? $"{text}, {overdue} day(s) late, fine {CalculateFine()}" : text;
    }
}
