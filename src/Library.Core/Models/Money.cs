using System.Globalization;
using Library.Core.Services;

namespace Library.Core.Models;

// Pinigu suma saugoma centais, kad nebutu apvalinimo klaidu
public readonly struct Money : IComparable<Money>, IEquatable<Money>, IFormattable
{
    public static readonly Money Zero = new(0);

    public long Cents { get; }

    private Money(long cents) => Cents = cents;

    public static Money FromCents(long cents) => new(cents);
    public static Money FromDecimal(decimal amount) => new((long)Math.Round(amount * 100m));
    public static Money Min(Money a, Money b) => a < b ? a : b;

    public static Money operator +(Money a, Money b) => new(a.Cents + b.Cents);
    public static Money operator -(Money a, Money b) => new(a.Cents - b.Cents);
    public static Money operator *(Money a, int factor) => new(a.Cents * factor);
    public static Money operator *(Money a, decimal factor) => new((long)Math.Round(a.Cents * factor));
    public static bool operator ==(Money a, Money b) => a.Equals(b);
    public static bool operator !=(Money a, Money b) => !a.Equals(b);
    public static bool operator <(Money a, Money b) => a.CompareTo(b) < 0;
    public static bool operator >(Money a, Money b) => a.CompareTo(b) > 0;
    public static bool operator <=(Money a, Money b) => a.CompareTo(b) <= 0;
    public static bool operator >=(Money a, Money b) => a.CompareTo(b) >= 0;

    public int CompareTo(Money other) => Cents.CompareTo(other.Cents);
    public bool Equals(Money other) => Cents == other.Cents;
    public override bool Equals(object? obj) => obj is Money other && Equals(other);
    public override int GetHashCode() => Cents.GetHashCode();

    // Kultura nusako skyriklius ir simbolio vieta, bet valiuta visada euras
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        var numberFormat = (NumberFormatInfo)NumberFormatInfo.GetInstance(formatProvider ?? LibraryConfig.Culture).Clone();
        numberFormat.CurrencySymbol = "€";
        return (Cents / 100m).ToString(format ?? "C", numberFormat);
    }

    public override string ToString() => ToString("C", null);
}
