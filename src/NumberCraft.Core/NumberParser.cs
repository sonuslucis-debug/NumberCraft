using System.Globalization;
using System.Numerics;

namespace NumberCraft.Core;

/// <summary>The outcome of parsing one of the converter fields.</summary>
public readonly record struct ParseOutcome(
    bool IsEmpty,
    bool IsValid,
    BigInteger Value,
    string? Error,
    int ErrorPosition)
{
    public static ParseOutcome Empty => new(true, false, BigInteger.Zero, null, 0);

    public static ParseOutcome Success(BigInteger value) => new(false, true, value, null, 0);

    public static ParseOutcome Invalid(string error, int position) => new(false, false, BigInteger.Zero, error, position);
}

/// <summary>
/// Parses integers written in any base from 2 to 36. Accepts an optional sign,
/// the conventional 0b / 0o / 0x prefix when it matches the base, and visual
/// grouping separators (spaces, underscores, apostrophes and commas).
/// </summary>
public static class NumberParser
{
    /// <summary>Guards the UI against pathological input while still allowing enormous numbers.</summary>
    public const int MaxInputLength = 8192;

    private static readonly char[] Separators = { ' ', '_', '\'', ',' };

    public static ParseOutcome Parse(string? text, int radix, bool allowPrefix = true)
    {
        if (radix is < Bases.MinRadix or > Bases.MaxRadix)
        {
            return ParseOutcome.Invalid($"Base must be between {Bases.MinRadix} and {Bases.MaxRadix}.", 0);
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return ParseOutcome.Empty;
        }

        if (text.Length > MaxInputLength)
        {
            return ParseOutcome.Invalid($"Input is too long. The limit is {MaxInputLength:N0} characters.", MaxInputLength);
        }

        var s = text.Trim();
        var i = 0;
        var negative = false;

        if (s[i] is '+' or '-')
        {
            negative = s[i] == '-';
            i++;

            if (i >= s.Length)
            {
                return ParseOutcome.Invalid("Add at least one digit after the sign.", i);
            }
        }

        if (allowPrefix && i + 1 < s.Length && s[i] == '0')
        {
            var prefixRadix = char.ToLowerInvariant(s[i + 1]) switch
            {
                'b' => 2,
                'o' => 8,
                'x' => 16,
                'd' => 10,
                _ => 0
            };

            // Only strip a prefix that matches the field's base. In base 16 a
            // leading "0b" is a legitimate hex value, not a binary prefix.
            if (prefixRadix == radix)
            {
                i += 2;
            }
        }

        var value = BigInteger.Zero;
        var sawDigit = false;

        for (; i < s.Length; i++)
        {
            var c = s[i];

            if (char.IsWhiteSpace(c) || Array.IndexOf(Separators, c) >= 0)
            {
                continue;
            }

            var digit = Bases.DigitValue(c);

            if (digit < 0)
            {
                return ParseOutcome.Invalid($"'{c}' is not a digit.", i);
            }

            if (digit >= radix)
            {
                return ParseOutcome.Invalid(
                    $"'{c}' is not valid in base {radix}. Digits are {Bases.DigitRange(radix)}.",
                    i);
            }

            value = (value * radix) + digit;
            sawDigit = true;
        }

        if (!sawDigit)
        {
            return ParseOutcome.Invalid("Enter at least one digit.", i);
        }

        if (negative)
        {
            value = -value;
        }

        return ParseOutcome.Success(value);
    }

    /// <summary>Parses a plain decimal string using the invariant culture.</summary>
    public static bool TryParseDecimal(string? text, out BigInteger value)
    {
        value = BigInteger.Zero;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return BigInteger.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }
}
