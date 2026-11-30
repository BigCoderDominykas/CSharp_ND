using Library.Core.Models;

namespace Library.Core.Extensions;

// Isplestiniai dekonstruktoriai. DateTime yra standartinis tipas, jo pakeisti negalime,
// todel dekonstruktorius jam imanomas tik kaip isplestinis metodas.
// Loan ir Member versijos laikomos atskirai, kad modelio klases liktu paprastos.
public static class DeconstructExtensions
{
    public static void Deconstruct(this DateTime date, out int year, out int month, out int day)
    {
        year = date.Year;
        month = date.Month;
        day = date.Day;
    }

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
