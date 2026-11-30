using Library.Core.Models;

namespace Library.Core.Extensions;

public static class EnumerableExtensions
{
    // Veikia su bet kuriuo leidinio tipu: IEnumerable<Book> lieka IEnumerable<Book>
    public static IEnumerable<T> WithAnyGenre<T>(this IEnumerable<T> items, Genre genres) where T : LibraryItem =>
        items.Where(item => item.Genres.HasAny(genres));

    // Money nera skaicius, todel iprastas LINQ Sum jam netinka
    public static Money SumMoney<T>(this IEnumerable<T> source, Func<T, Money> selector) =>
        source.Aggregate(Money.Zero, (sum, element) => sum + selector(element));

    public static string JoinWith<T>(this IEnumerable<T> source, Func<T, string>? selector = null, string separator = ", ")
    {
        selector ??= element => element?.ToString() ?? "";
        return string.Join(separator, source.Select(selector));
    }
}
