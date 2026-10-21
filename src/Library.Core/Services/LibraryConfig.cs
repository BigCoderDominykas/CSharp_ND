using System.Globalization;
using Library.Core.Models;

namespace Library.Core.Services;

public static class LibraryConfig
{
    private static readonly Dictionary<MembershipTier, int> MaxLoansByTier;
    private static readonly Dictionary<string, (int Days, Money Fine)> RulesByKind;

    public static CultureInfo Culture { get; set; }
    public static int DayOffset { get; set; }   // leidzia "pasukti laika" i prieki
    public static DateTime Today => DateTime.Today.AddDays(DayOffset);
    public static Money MaxFine { get; }
    public static Money FineBlockLimit { get; }   // tiek skolingas skaitytojas negali skolintis
    public static int GraceDays { get; }

    static LibraryConfig()
    {
        Culture = CultureInfo.GetCultureInfo("lt-LT");
        MaxLoansByTier = new() { [MembershipTier.Basic] = 3, [MembershipTier.Student] = 5, [MembershipTier.Premium] = 10 };
        RulesByKind = new()
        {
            ["Book"] = (21, Money.FromCents(20)),
            ["Magazine"] = (7, Money.FromCents(10)),
            ["DVD"] = (3, Money.FromCents(100)),
        };
        MaxFine = Money.FromDecimal(25m);
        FineBlockLimit = Money.FromDecimal(10m);
        GraceDays = 3;
    }

    public static int MaxLoansFor(MembershipTier tier) => MaxLoansByTier.GetValueOrDefault(tier, 3);
    public static TimeSpan LoanPeriodFor(string kind) => TimeSpan.FromDays(RulesByKind[kind].Days);
    public static Money DailyFineFor(string kind) => RulesByKind[kind].Fine;
}
