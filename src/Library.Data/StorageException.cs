using Library.Core.Exceptions;

namespace Library.Data;

// Ismetama, kai nepavyksta nuskaityti ar irasyti duomenu bazes.
// Paveldi LibraryException, todel meniu ja pagauna kaip ir kitas bibliotekos klaidas.
public sealed class StorageException : LibraryException
{
    public StorageException(string message) : base(message) { }
    public StorageException(string message, Exception innerException) : base(message, innerException) { }
}
