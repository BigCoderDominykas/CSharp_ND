namespace Library.Core.Models;

public sealed class Dvd(string title, string director, int year, int minutes, int ageRating = 0, Genre genres = Genre.None)
    : LibraryItem(title, year, genres)
{
    public string Director { get; } = director;
    public int Minutes { get; } = minutes;
    public int AgeRating { get; } = ageRating;

    public override string Kind => "DVD";
    public override string Creator => Director;
    protected override string IdentityKey => $"{Title}|{Year}";

    protected override IEnumerable<string> DetailLines(IFormatProvider provider) =>
    [
        $"Director:    {Director}",
        $"Length:      {Minutes / 60}h {Minutes % 60:D2}min",
        $"Age rating:  {(AgeRating > 0 ? AgeRating + "+" : "all ages")}",
    ];
}
