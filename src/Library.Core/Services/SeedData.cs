using Library.Core.Models;

namespace Library.Core.Services;

// Pradiniai duomenys, kad programa turetu ka parodyti (kiekviena paleidima tie patys)
public static class SeedData
{
    public static void Populate(Catalog catalog, LoanService loans)
    {
        if (catalog.Count > 0 || loans.Members.Count > 0)
            throw new InvalidOperationException("Sample data can only be added to an empty library.");

        // Jei pries tai nepavyko ikelti duomenu bazes, skaitliukai jau pajudeje. Pavyzdines paskolos
        // zemiau naudoja konkrecius id (1, 3, 16), todel numeracija pradedama is naujo.
        LibraryItem.ResetIds();
        Member.ResetIds();
        Loan.ResetIds();

        catalog.AddRange(
            CreateBook("Dune", "Frank Herbert", "978-0-441-17271-9", 1965, 896, Genre.Fiction | Genre.Fantasy),
            CreateBook("The Hobbit", "J. R. R. Tolkien", "978-0-261-10221-7", 1937, 310, Genre.Fiction | Genre.Fantasy | Genre.Kids),
            CreateBook("Nineteen Eighty-Four", "George Orwell", "978-0-451-52493-5", 1949, 328, Genre.Fiction),
            CreateBook("A Brief History of Time", "Stephen Hawking", "978-0-553-38016-3", 1988, 212, Genre.Science),
            CreateBook("Harry Potter and the Philosopher's Stone", "J. K. Rowling", "978-0-7475-3269-9", 1997, 223, Genre.Fiction | Genre.Fantasy | Genre.Kids),
            CreateBook("Sapiens", "Yuval Noah Harari", "978-0-06-231609-7", 2011, 443, Genre.History | Genre.Science),
            CreateBook("Clean Code", "Robert C. Martin", "978-0-13-235088-4", 2008, 464, Genre.Technology),
            CreateBook("War and Peace", "Leo Tolstoy", "978-1-4000-7998-8", 1869, 1296, Genre.Fiction | Genre.History),
            CreateBook("The Name of the Rose", "Umberto Eco", "978-0-15-600131-1", 1980, 536, Genre.Fiction | Genre.Mystery | Genre.History),
            CreateBook("Murder on the Orient Express", "Agatha Christie", "978-0-06-269366-2", 1934, 256, Genre.Fiction | Genre.Mystery),
            CreateBook("Steve Jobs", "Walter Isaacson", "978-1-4516-4853-9", 2011, 656, Genre.Biography | Genre.Technology),
            new Magazine("National Geographic", "National Geographic Society", 1, 1888, Genre.Science | Genre.History),
            new Magazine("National Geographic", "National Geographic Society", 412, 2024, Genre.Science),
            new Magazine("Wired", "Conde Nast", 318, 2023, Genre.Technology),
            new Dvd("The Lord of the Rings: The Fellowship of the Ring", "Peter Jackson", 2001, 178, ageRating: 12, genres: Genre.Fantasy),
            new Dvd("Interstellar", "Christopher Nolan", 2014, 169, ageRating: 12, genres: Genre.Science | Genre.Fiction),
            new Dvd("Finding Nemo", "Andrew Stanton", 2003, 100, genres: Genre.Kids),
            new Dvd("The Silence of the Lambs", "Jonathan Demme", 1991, 118, ageRating: 18, genres: Genre.Mystery));

        loans.RegisterMember("Jonas Jonaitis");
        loans.RegisterMember("Ona Petraityte", MembershipTier.Student, age: 20);
        loans.RegisterMember("Tomas Kazlauskas", tier: MembershipTier.Premium, maxLoans: 15, age: 45);
        loans.RegisterMember("Vardenis Pavardenis", age: 10);

        // Kelios paskolos, kad sarasai nebutu tusti
        loans.TryCheckout(1, 3, out _, out _);
        loans.TryCheckout(2, 1, out _, out _);
        loans.TryCheckout(3, 16, out _, out _);
    }

    private static Book CreateBook(string title, string author, string isbnText, int year, int pages, Genre genres) =>
        Isbn.TryParse(isbnText, out var isbn)
            ? new Book(title, author, isbn, year, pages, genres)
            : throw new InvalidOperationException($"Seed data contains an invalid ISBN: {isbnText}");
}
