namespace Library.Core.Models;

public sealed class Book : LibraryItem
{
    public string Author { get; }
    public Isbn Isbn { get; }
    public int Pages { get; }

    public Book(string title, string author, Isbn isbn, int year, int pages, Genre genres = Genre.None)
        : base(title, year, genres)
    {
        Author = author;
        Isbn = isbn;
        Pages = pages;
    }

    public override string Kind => "Book";
    public override string Creator => Author;
    protected override string IdentityKey => Isbn.Digits ?? Title;

    // ilgas knygas galima laikyti savaite ilgiau
    public override TimeSpan LoanPeriod => Pages > 800 ? base.LoanPeriod + TimeSpan.FromDays(7) : base.LoanPeriod;

    protected override IEnumerable<string> DetailLines(IFormatProvider provider) =>
    [
        $"Author:      {Author}",
        $"ISBN:        {Isbn}",
        string.Format(provider, "Pages:       {0:N0}", Pages),
    ];
}
