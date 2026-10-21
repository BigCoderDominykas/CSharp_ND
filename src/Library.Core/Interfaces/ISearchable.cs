namespace Library.Core.Interfaces;

public interface ISearchable<T>
{
    IEnumerable<T> Search(Predicate<T> match);
}
