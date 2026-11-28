using System.Globalization;
using System.Numerics;
using System.Text;

namespace NumberCraft.Core;

/// <summary>A fixed-width view of the value.</summary>
public sealed record WidthView(
    int Width,
    bool FitsUnsigned,
    bool FitsSigned,
    string Binary,
    string Hex,
    string UnsignedValue,
    string SignedValue);

/// <summary>Non-numeric representations of the value.</summary>
public sealed record EncodingView
{
    public string? Roman { get; init; }
    public string? CodePoint { get; init; }
    public string? Character { get; init; }
    public bool IsPrintable { get; init; }
    public string? Category { get; init; }
    public string? Block { get; init; }
    public string? AsciiName { get; init; }
    public string? Utf8 { get; init; }
    public string? Utf16 { get; init; }
    public string? Utf32 { get; init; }
    public string? Base64 { get; init; }
    public string? HtmlEntity { get; init; }
    public string? Ipv4 { get; init; }
    public string? Ipv6 { get; init; }
    public string? CssColor { get; init; }
    public string? CssRgb { get; init; }
}

/// <summary>Everything the interface needs to describe one integer value.</summary>
public sealed record NumberAnalysis(
    string Decimal,
    string Sign,
    long BitLength,
    long MagnitudeBits,
    long ByteLength,
    long DecimalDigits,
    bool IsEven,
    bool IsPowerOfTwo,
    string BinaryDigits,
    string HexDigits,
    IReadOnlyList<WidthView> Widths,
    EncodingView Encodings);

public static class NumberAnalyzer
{
    private static readonly int[] Widths = { 8, 16, 32, 64 };

    public static NumberAnalysis Analyze(BigInteger value)
    {
        var magnitudeBits = value.IsZero ? 0 : BigInteger.Abs(value).GetBitLength();
        var bitLength = value.IsZero ? 1 : magnitudeBits;
        var byteLength = Math.Max(1, (magnitudeBits + 7) / 8);

        var widths = new List<WidthView>(Widths.Length);
        foreach (var width in Widths)
        {
            widths.Add(BuildWidth(value, width));
        }

        return new NumberAnalysis(
            Decimal: value.ToString(CultureInfo.InvariantCulture),
            Sign: value.Sign switch { > 0 => "Positive", < 0 => "Negative", _ => "Zero" },
            BitLength: bitLength,
            MagnitudeBits: magnitudeBits,
            ByteLength: byteLength,
            DecimalDigits: NumberFormatter.DigitCount(value, 10),
            IsEven: value.IsEven,
            IsPowerOfTwo: value > 0 && (value & (value - 1)).IsZero,
            BinaryDigits: NumberFormatter.ToDigits(value, 2),
            HexDigits: NumberFormatter.ToDigits(value, 16),
            Widths: widths,
            Encodings: BuildEncodings(value));
    }

    private static WidthView BuildWidth(BigInteger value, int width)
    {
        var mask = (BigInteger.One << width) - 1;
        var unsigned = value & mask;
        var signBit = BigInteger.One << (width - 1);
        var signed = unsigned >= signBit ? unsigned - (BigInteger.One << width) : unsigned;

        var fitsUnsigned = value >= 0 && value <= mask;
        var signedMin = -signBit;
        var signedMax = signBit - 1;
        var fitsSigned = value >= signedMin && value <= signedMax;

        var bits = NumberFormatter.ToDigits(unsigned, 2).PadLeft(width, '0');
        var hex = NumberFormatter.ToDigits(unsigned, 16).PadLeft(width / 4, '0');

        return new WidthView(
            Width: width,
            FitsUnsigned: fitsUnsigned,
            FitsSigned: fitsSigned,
            Binary: NumberFormatter.GroupDigits(bits, 4),
            Hex: hex,
            UnsignedValue: unsigned.ToString(CultureInfo.InvariantCulture),
            SignedValue: signed.ToString(CultureInfo.InvariantCulture));
    }

    private static EncodingView BuildEncodings(BigInteger value)
    {
        var result = new EncodingView
        {
            Roman = RomanNumerals.ToRoman(value)
        };

        if (value >= 0 && value <= 0x10FFFF)
        {
            var codePoint = (int)value;
            result = result with
            {
                CodePoint = $"U+{codePoint:X4}",
                Block = UnicodeDetails.BlockName(codePoint),
                AsciiName = UnicodeDetails.AsciiName(codePoint),
                Utf32 = codePoint.ToString("X8"),
                HtmlEntity = $"&#x{codePoint:X};"
            };

            var isScalar = codePoint is < 0xD800 or > 0xDFFF;

            if (isScalar)
            {
                var character = char.ConvertFromUtf32(codePoint);
                var category = CharUnicodeInfo.GetUnicodeCategory(character, 0);
                var isPrintable = category is not (
                    UnicodeCategory.Control or
                    UnicodeCategory.Format or
                    UnicodeCategory.Surrogate or
                    UnicodeCategory.OtherNotAssigned or
                    UnicodeCategory.LineSeparator or
                    UnicodeCategory.ParagraphSeparator);

                var utf8 = Encoding.UTF8.GetBytes(character);
                var utf16 = Encoding.BigEndianUnicode.GetBytes(character);

                result = result with
                {
                    Character = character,
                    IsPrintable = isPrintable,
                    Category = UnicodeDetails.CategoryName(category),
                    Utf8 = ToHexBytes(utf8),
                    Utf16 = ToHexWords(utf16),
                    Base64 = Convert.ToBase64String(utf8)
                };
            }
        }

        if (value >= 0 && value <= uint.MaxValue)
        {
            var number = (uint)value;
            result = result with
            {
                Ipv4 = $"{(number >> 24) & 0xFF}.{(number >> 16) & 0xFF}.{(number >> 8) & 0xFF}.{number & 0xFF}"
            };
        }

        if (value >= 0 && value <= 0xFFFFFF)
        {
            var color = (uint)value;
            result = result with
            {
                CssColor = $"#{color:X6}",
                CssRgb = $"rgb({(color >> 16) & 0xFF}, {(color >> 8) & 0xFF}, {color & 0xFF})"
            };
        }

        result = result with
        {
            Ipv6 = ToIpv6(value)
        };

        return result;
    }

    private static string ToHexBytes(byte[] bytes)
    {
        var builder = new StringBuilder(bytes.Length * 3);

        for (var i = 0; i < bytes.Length; i++)
        {
            if (i > 0)
            {
                builder.Append(' ');
            }

            builder.Append(bytes[i].ToString("X2"));
        }

        return builder.ToString();
    }

    private static string ToHexWords(byte[] bytes)
    {
        var builder = new StringBuilder(bytes.Length * 2);

        for (var i = 0; i + 1 < bytes.Length; i += 2)
        {
            if (i > 0)
            {
                builder.Append(' ');
            }

            builder.Append(bytes[i].ToString("X2"));
            builder.Append(bytes[i + 1].ToString("X2"));
        }

        return builder.ToString();
    }

    /// <summary>Full 16-byte IPv6 form for values that fit in 128 bits.</summary>
    public static string? ToIpv6(BigInteger value)
    {
        if (value < 0 || value > ((BigInteger.One << 128) - 1))
        {
            return null;
        }

        var bytes = value.ToByteArray(isUnsigned: true, isBigEndian: true);
        if (bytes.Length < 16)
        {
            var padded = new byte[16];
            Array.Copy(bytes, 0, padded, 16 - bytes.Length, bytes.Length);
            bytes = padded;
        }

        var groups = new string[8];
        for (var i = 0; i < 8; i++)
        {
            groups[i] = ((bytes[i * 2] << 8) | bytes[i * 2 + 1]).ToString("x4", CultureInfo.InvariantCulture);
        }

        return string.Join(':', groups);
    }
}
