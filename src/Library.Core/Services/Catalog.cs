using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Library.Core.Exceptions;
using Library.Core.Interfaces;
using Library.Core.Models;

namespace Library.Core.Services;

// Leidiniu saugykla. Paieska ir rikiavimas yra Catalog.Queries.cs faile.
public partial class Catalog : ISearchable<LibraryItem>, IEnumerable<LibraryItem>
{
    private readonly Dictionary<int, LibraryItem> _items = new();
    private readonly HashSet<LibraryItem> _unique = new();   // dublikatus atmeta pagal LibraryItem.Equals

    public event Action<LibraryItem>? ItemAdded;

    public int Count => _items.Count;

    public bool TryGet(int id, [NotNullWhen(true)] out LibraryItem? item) => _items.TryGetValue(id, out item);

    public LibraryItem Get(int id) => _items.GetValueOrDefault(id) ?? throw new ItemNotFoundException(id);

    public void Add(LibraryItem item)
    {
        if (!TryAdd(item, out _))
            throw new DuplicateItemException(item);
    }

    public bool TryAdd(LibraryItem item, out string? error)
    {
        error = _unique.Add(item) ? null : $"The catalog already contains '{item.Title}' ({item.Kind}).";
        if (error is not null)
            return false;

        _items[item.Id] = item;
        ItemAdded?.Invoke(item);
        return true;
    }

    // Prideda bet kiek leidiniu, grazina kiek is ju priimta
    public int AddRange(params LibraryItem[] items) => items.Count(item => TryAdd(item, out _));

    // Iteratorius: leidiniai grazinami id didejimo tvarka, nepriklausomai nuo zodyno vidines tvarkos
    public IEnumerator<LibraryItem> GetEnumerator()
    {
        foreach (var id in _items.Keys.Order())
            yield return _items[id];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
