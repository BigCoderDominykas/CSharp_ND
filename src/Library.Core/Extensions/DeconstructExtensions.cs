using Library.Core.Models;

namespace Library.Core.Extensions;

// Isplestiniai dekonstruktoriai: leidzia rasyti var (item, member, dueOn) = loan;
// nekeiciant pacios Loan ar Member klases
public static class DeconstructExtensions
{
    public static void Deconstruct(this Loan loan, out LibraryItem item, out Member member, out DateTime dueOn)
    {
        item = loan.Item;
        member = loan.Member;
        dueOn = loan.DueOn;
    }

    public static void Deconstruct(this Member member, out string name, out MembershipTier tier, out Money fines)
    {
        name = member.Name;
        tier = member.Tier;
        fines = member.OutstandingFines;
    }
}
