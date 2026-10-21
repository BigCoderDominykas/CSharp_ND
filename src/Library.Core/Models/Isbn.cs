namespace Library.Core.Models;

public readonly struct Isbn
{
    public string Digits { get; }

    private Isbn(string digits) => Digits = digits;

    public static bool TryParse(string? text, out Isbn isbn)
    {
        isbn = default;
        var digits = new string((text ?? "").Where(c => c != '-' && c != ' ').ToArray()); // bruksniai ir tarpai ignoruojami
        if (digits.Length != 13 || !digits.All(char.IsDigit))
            return false;

        // Kontrolines sumos svoriai paeiliui 1 ir 3, suma turi dalintis is 10
        int sum = 0;
        for (int i = 0; i < 13; i++)
            sum += (digits[i] - '0') * ((i & 1) == 0 ? 1 : 3);
        if (sum % 10 != 0)
            return false;

        isbn = new Isbn(digits);
        return true;
    }

    public override string ToString() =>
        Digits is null ? "(nera)" : $"{Digits[..3]}-{Digits[3..12]}-{Digits[^1]}";
}
