using Library.Core.Models;
using Library.Data.Records;

namespace Library.Data;

// Vercia domeno objektus i lenteliu eilutes ir atgal
internal static class RecordMapper
{
    public static ItemRecord ToRecord(LibraryItem item)
    {
        ItemRecord record = item switch
        {
            Book b => new BookRecord { Author = b.Author, Isbn = b.Isbn.Digits, Pages = b.Pages },
            Magazine m => new MagazineRecord { Publisher = m.Publisher, IssueNumber = m.IssueNumber },
            Dvd d => new DvdRecord { Director = d.Director, Minutes = d.Minutes, AgeRating = d.AgeRating },
            _ => throw new NotSupportedException($"Items of kind {item.Kind} cannot be saved."),
        };
        record.Id = item.Id;
        record.Title = item.Title;
        record.Year = item.Year;
        record.Genres = item.Genres;
        record.TimesBorrowed = item.TimesBorrowed;
        return record;
    }

    public static LibraryItem ToDomain(ItemRecord record)
    {
        LibraryItem item = record switch
        {
            BookRecord b when Isbn.TryParse(b.Isbn, out var isbn) => new Book(b.Title, b.Author, isbn, b.Year, b.Pages, b.Genres),
            BookRecord b => throw new StorageException($"Book #{b.Id} has an invalid ISBN '{b.Isbn}' in the database."),
            MagazineRecord m => new Magazine(m.Title, m.Publisher, m.IssueNumber, m.Year, m.Genres),
            DvdRecord d => new Dvd(d.Title, d.Director, d.Year, d.Minutes, d.AgeRating, d.Genres),
            _ => throw new StorageException($"Item #{record.Id} has an unknown kind."),
        };
        item.Restore(record.Id, record.TimesBorrowed);
        return item;
    }

    public static MemberRecord ToRecord(Member member) => new()
    {
        Id = member.Id,
        Name = member.Name,
        Tier = member.Tier,
        MaxLoans = member.MaxLoans,
        Age = member.Age,
        OutstandingFinesCents = member.OutstandingFines.Cents,
    };

    public static Member ToDomain(MemberRecord record)
    {
        var member = new Member(record.Name, record.Tier, record.MaxLoans, record.Age);
        member.AddFine(Money.FromCents(record.OutstandingFinesCents));
        member.RestoreId(record.Id);
        return member;
    }

    public static LoanRecord ToRecord(Loan loan) => new()
    {
        Id = loan.Id,
        ItemId = loan.Item.Id,
        MemberId = loan.Member.Id,
        BorrowedOn = loan.BorrowedOn,
        DueOn = loan.DueOn,
        ReturnedOn = loan.ReturnedOn,
        FineCents = loan.ReturnedOn is null ? 0 : loan.CalculateFine().Cents,
    };

    public static Loan ToDomain(LoanRecord record, LibraryItem item, Member member)
    {
        var loan = new Loan(item, member, record.BorrowedOn) { ReturnedOn = record.ReturnedOn };
        loan.RestoreId(record.Id);
        return loan;
    }
}
