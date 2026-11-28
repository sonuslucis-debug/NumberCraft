using System.Numerics;
using System.Text;

namespace NumberCraft.Core;

/// <summary>Roman numeral conversion for the classical 1-3999 range.</summary>
public static class RomanNumerals
{
    private static readonly (int Value, string Symbol)[] Table =
    {
        (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"),
        (100, "C"), (90, "XC"), (50, "L"), (40, "XL"),
        (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")
    };

    /// <summary>
    /// Returns the Roman numeral for 1-3999, "N" for zero (nulla), or null
    /// when the value is outside the classical range.
    /// </summary>
    public static string? ToRoman(BigInteger value)
    {
        if (value < BigInteger.Zero || value > 3999)
        {
            return null;
        }

        var number = (int)value;

        if (number == 0)
        {
            return "N";
        }

        var builder = new StringBuilder(16);

        foreach (var (amount, symbol) in Table)
        {
            while (number >= amount)
            {
                builder.Append(symbol);
                number -= amount;
            }
        }

        return builder.ToString();
    }
}
