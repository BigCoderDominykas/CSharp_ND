namespace Library.Core.Models;

// Zanrai saugomi kaip bitu veliaveles, todel vienas leidinys gali tureti kelis zanrus
[Flags]
public enum Genre
{
    None = 0,
    Fiction = 1 << 0,
    Science = 1 << 1,
    History = 1 << 2,
    Kids = 1 << 3,
    Fantasy = 1 << 4,
    Mystery = 1 << 5,
    Biography = 1 << 6,
    Technology = 1 << 7,
    All = (1 << 8) - 1
}

public static class GenreExtensions
{
    public static bool HasAll(this Genre value, Genre flags) => (value & flags) == flags;
    public static bool HasAny(this Genre value, Genre flags) => (value & flags) != Genre.None;
    public static Genre With(this Genre value, Genre flags) => value | flags;
    public static Genre Without(this Genre value, Genre flags) => value & ~flags;
    public static Genre Toggle(this Genre value, Genre flags) => value ^ flags;

    // Suskaiciuoja ijungtus bitus, stumdami reiksme po viena bita i desine
    public static int CountFlags(this Genre value)
    {
        int bits = (int)value, count = 0;
        for (; bits != 0; bits >>= 1)
            count += bits & 1;
        return count;
    }

    // Grazina tik pavienius zanrus (be None ir All)
    public static IEnumerable<Genre> Split(this Genre value)
    {
        for (int bit = 0; bit < 8; bit++)
            if (((int)value & (1 << bit)) != 0)
                yield return (Genre)(1 << bit);
    }

    public static string ToDisplay(this Genre value) =>
        value == Genre.None ? "-" : string.Join(", ", value.Split());

    public static string ToBits(this Genre value) => Convert.ToString((int)value, 2).PadLeft(8, '0');
}
