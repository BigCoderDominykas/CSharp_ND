using Library.Core.Models;

namespace Library.Core.Exceptions;

// Bazine visu bibliotekos klaidu klase, kad meniu galetu jas pagauti vienoje vietoje
public class LibraryException : Exception
{
    public LibraryException(string message) : base(message) { }
    public LibraryException(string message, Exception innerException) : base(message, innerException) { }
}

public sealed class ItemNotFoundException(int itemId)
    : LibraryException($"There is no item with id {itemId}.")
{
    public int ItemId { get; } = itemId;
}

public sealed class MemberNotFoundException(int memberId)
    : LibraryException($"There is no member with id {memberId}.")
{
    public int MemberId { get; } = memberId;
}

public sealed class DuplicateItemException(LibraryItem item)
    : LibraryException($"The catalog already contains '{item.Title}' ({item.Kind}).")
{
    public LibraryItem Item { get; } = item;
}
