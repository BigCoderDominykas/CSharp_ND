using Library.Core.Models;

namespace Library.Core.Interfaces;

public interface ILoanable
{
    bool IsAvailable { get; }
    TimeSpan LoanPeriod { get; }
    Money DailyFine { get; }   // bauda uz kiekviena veluojama diena
    void MarkBorrowed();
    void MarkReturned();
}
