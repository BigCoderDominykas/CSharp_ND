using Library.Core.Models;

namespace Library.Data.Records;

// Lenteliu eilutes. Domeno klases (Book, Member...) lieka nepriklausomos nuo EF,
// o cia aprasyta tik tai, kas saugoma duomenu bazeje.

public interface IRecord
{
    int Id { get; }
}

// Visi leidiniai vienoje lenteleje (TPH), rusis saugoma stulpelyje 'kind'
public abstract class ItemRecord : IRecord
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int Year { get; set; }
    public Genre Genres { get; set; }
    public int TimesBorrowed { get; set; }
    public List<LoanRecord> Loans { get; set; } = [];
}

public class BookRecord : ItemRecord
{
    public string Author { get; set; } = "";
    public string Isbn { get; set; } = "";
    public int Pages { get; set; }
}

public class MagazineRecord : ItemRecord
{
    public string Publisher { get; set; } = "";
    public int IssueNumber { get; set; }
}

public class DvdRecord : ItemRecord
{
    public string Director { get; set; } = "";
    public int Minutes { get; set; }
    public int AgeRating { get; set; }
}

public class MemberRecord : IRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public MembershipTier Tier { get; set; }
    public int MaxLoans { get; set; }
    public int Age { get; set; }
    public long OutstandingFinesCents { get; set; }
    public List<LoanRecord> Loans { get; set; } = [];
}

public class LoanRecord : IRecord
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public ItemRecord? Item { get; set; }
    public int MemberId { get; set; }
    public MemberRecord? Member { get; set; }
    public DateTime BorrowedOn { get; set; }
    public DateTime DueOn { get; set; }
    public DateTime? ReturnedOn { get; set; }
    public long FineCents { get; set; }   // bauda, paskaiciuota grazinant
}

public class WaitlistRecord
{
    public int ItemId { get; set; }
    public int MemberId { get; set; }
    public int Position { get; set; }
}

public class SettingRecord
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}

public enum ActivityType { ItemAdded, Borrowed, Returned }

public class ActivityRecord
{
    public int Id { get; set; }
    public DateTime LoggedAt { get; set; }      // tikras laikas
    public DateTime LibraryDate { get; set; }   // bibliotekos data (gali buti "prasukta")
    public ActivityType Type { get; set; }
    public string Message { get; set; } = "";
}
