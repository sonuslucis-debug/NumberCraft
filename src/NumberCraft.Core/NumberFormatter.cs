using System.Globalization;
using System.Numerics;
using System.Text;

namespace NumberCraft.Core;

/// <summary>Display preferences applied to every formatted value.</summary>
public readonly record struct FormatOptions(
    bool UpperCase = true,
    bool IncludePrefix = false,
    bool Group = false,
    int GroupSize = 0);

/// <summary>Formats integers in any base from 2 to 36.</summary>
public static class NumberFormatter
{
    private const string UpperDigits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public static string Format(BigInteger value, int radix, FormatOptions options = default)
    {
        if (radix is < Bases.MinRadix or > Bases.MaxRadix)
        {
            throw new ArgumentOutOfRangeException(nameof(radix), radix, "Radix must be between 2 and 36.");
        }

        var negative = value.Sign < 0;
        var digits = ToDigits(BigInteger.Abs(value), radix, options.UpperCase);

        if (options.Group)
        {
            var size = options.GroupSize > 0 ? options.GroupSize : Bases.GroupSize(radix);
            if (size > 1)
            {
                digits = GroupDigits(digits, size);
            }
        }

        var prefix = options.IncludePrefix ? Bases.Prefix(radix) : string.Empty;
        return negative ? $"-{prefix}{digits}" : $"{prefix}{digits}";
    }

    /// <summary>Converts a non-negative value to raw digits, without sign, prefix or grouping.</summary>
    public static string ToDigits(BigInteger value, int radix, bool upperCase = true)
    {
        if (value.IsZero)
        {
            return "0";
        }

        if (value.Sign < 0)
        {
            value = BigInteger.Abs(value);
        }

        var buffer = new StringBuilder(64);

        while (value > BigInteger.Zero)
        {
            value = BigInteger.DivRem(value, radix, out var remainder);
            var digit = (int)remainder;
            var c = upperCase ? UpperDigits[digit] : char.ToLowerInvariant(UpperDigits[digit]);
            buffer.Append(c);
        }

        var chars = buffer.ToString().ToCharArray();
        Array.Reverse(chars);
        return new string(chars);
    }

    public static string GroupDigits(string digits, int groupSize, char separator = ' ')
    {
        if (groupSize <= 0 || digits.Length <= groupSize)
        {
            return digits;
        }

        var groups = (digits.Length + groupSize - 1) / groupSize;
        var result = new StringBuilder(digits.Length + groups - 1);
        var firstGroup = digits.Length % groupSize;
        if (firstGroup == 0)
        {
            firstGroup = groupSize;
        }

        result.Append(digits, 0, firstGroup);

        for (var i = firstGroup; i < digits.Length; i += groupSize)
        {
            result.Append(separator);
            result.Append(digits, i, Math.Min(groupSize, digits.Length - i));
        }

        return result.ToString();
    }

    /// <summary>Number of digits the value uses in the given base, ignoring sign and separators.</summary>
    public static int DigitCount(BigInteger value, int radix)
    {
        return ToDigits(value, radix).Length;
    }

    public static string FormatDecimal(BigInteger value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
