namespace NumberCraft.Core;

/// <summary>
/// Describes the number bases NumberCraft understands. Every base between
/// <see cref="MinRadix"/> and <see cref="MaxRadix"/> is supported; the named
/// bases below are the ones the interface promotes.
/// </summary>
public static class Bases
{
    public const int MinRadix = 2;
    public const int MaxRadix = 36;

    /// <summary>The four bases shown in the main converter panel.</summary>
    public static readonly int[] Primary = { 10, 2, 8, 16 };

    /// <summary>Additional bases shown in the "more bases" panel.</summary>
    public static readonly int[] Extended = { 3, 4, 5, 6, 7, 12, 20, 32, 36 };

    private const string UpperDigits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public static string Name(int radix) => radix switch
    {
        2 => "Binary",
        3 => "Ternary",
        4 => "Quaternary",
        5 => "Quinary",
        6 => "Senary",
        7 => "Septenary",
        8 => "Octal",
        10 => "Decimal",
        12 => "Duodecimal",
        16 => "Hexadecimal",
        20 => "Vigesimal",
        32 => "Base 32",
        36 => "Base 36",
        _ => $"Base {radix}"
    };

    /// <summary>Prefix that is unambiguous for the base, or an empty string.</summary>
    public static string Prefix(int radix) => radix switch
    {
        2 => "0b",
        8 => "0o",
        16 => "0x",
        _ => ""
    };

    /// <summary>How many digits belong in a visual group for this base.</summary>
    public static int GroupSize(int radix) => radix switch
    {
        2 => 4,
        8 => 3,
        10 => 3,
        16 => 4,
        3 => 3,
        _ => 4
    };

    /// <summary>Human readable description of the digits a base accepts.</summary>
    public static string DigitRange(int radix)
    {
        if (radix <= 10)
        {
            return $"0-{radix - 1}";
        }

        var last = (char)('A' + radix - 11);
        return $"0-9, A-{last}";
    }

    public static string DigitSet(int radix, bool upperCase)
    {
        var set = UpperDigits[..radix];
        return upperCase ? set : set.ToLowerInvariant();
    }

    /// <summary>Digit value for 0-9 / A-Z, or -1 when the character is not a digit.</summary>
    public static int DigitValue(char c)
    {
        if (c is >= '0' and <= '9')
        {
            return c - '0';
        }

        if (c is >= 'a' and <= 'z')
        {
            return c - 'a' + 10;
        }

        if (c is >= 'A' and <= 'Z')
        {
            return c - 'A' + 10;
        }

        return -1;
    }
}
