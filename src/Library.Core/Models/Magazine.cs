namespace Library.Core.Models;

public sealed class Magazine(string title, string publisher, int issueNumber, int year, Genre genres = Genre.None)
    : LibraryItem(title, year, genres)
{
    public string Publisher { get; } = publisher;
    public int IssueNumber { get; } = issueNumber;

    public override string Kind => "Magazine";
    public override string Creator => Publisher;
    protected override string IdentityKey => $"{Title}|{Year}|{IssueNumber}";

    protected override IEnumerable<string> DetailLines(IFormatProvider provider) =>
        [$"Publisher:   {Publisher}", $"Issue:       no. {IssueNumber}"];
}
