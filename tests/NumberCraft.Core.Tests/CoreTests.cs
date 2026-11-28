using System.Numerics;
using NumberCraft.Core;
using Xunit;

namespace NumberCraft.Core.Tests;

public class NumberParserTests
{
    [Theory]
    [InlineData("11111111", 2, 255)]
    [InlineData("377", 8, 255)]
    [InlineData("255", 10, 255)]
    [InlineData("FF", 16, 255)]
    [InlineData("ff", 16, 255)]
    [InlineData("ZZ", 36, 1295)]
    public void Parses_values_in_each_base(string text, int radix, int expected)
    {
        var result = NumberParser.Parse(text, radix);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(new BigInteger(expected), result.Value);
    }

    [Theory]
    [InlineData("0b1111", 2, 15)]
    [InlineData("0o17", 8, 15)]
    [InlineData("0xFF", 16, 255)]
    [InlineData("0d15", 10, 15)]
    public void Accepts_matching_prefixes(string text, int radix, int expected)
    {
        var result = NumberParser.Parse(text, radix);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(new BigInteger(expected), result.Value);
    }

    [Fact]
    public void Only_strips_a_prefix_that_matches_the_base()
    {
        // In base 16 this is a legitimate hex number, not a binary prefix.
        var hex = NumberParser.Parse("0b1f", 16);

        Assert.True(hex.IsValid, hex.Error);
        Assert.Equal(new BigInteger(0x0B1F), hex.Value);

        // In base 10 the x is not a digit, so the value is rejected.
        var dec = NumberParser.Parse("0x10", 10);

        Assert.False(dec.IsValid);
        Assert.Contains("not valid in base 10", dec.Error);
    }

    [Theory]
    [InlineData("1111 1111", 2, 255)]
    [InlineData("1_000", 10, 1000)]
    [InlineData("1'000", 10, 1000)]
    [InlineData("1,000", 10, 1000)]
    [InlineData("FF FF", 16, 65535)]
    public void Ignores_grouping_separators(string text, int radix, int expected)
    {
        var result = NumberParser.Parse(text, radix);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(new BigInteger(expected), result.Value);
    }

    [Theory]
    [InlineData("-FF", 16, -255)]
    [InlineData("+255", 10, 255)]
    [InlineData("-0b1010", 2, -10)]
    public void Handles_signs(string text, int radix, int expected)
    {
        var result = NumberParser.Parse(text, radix);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(new BigInteger(expected), result.Value);
    }

    [Theory]
    [InlineData("2", 2, 0)]
    [InlineData("8", 8, 0)]
    [InlineData("G", 16, 0)]
    [InlineData("1.5", 10, 1)]
    public void Rejects_digits_outside_the_base(string text, int radix, int errorPosition)
    {
        var result = NumberParser.Parse(text, radix);

        Assert.False(result.IsValid);
        Assert.False(result.IsEmpty);
        Assert.Equal(errorPosition, result.ErrorPosition);
        Assert.NotNull(result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Treats_blank_input_as_empty(string text)
    {
        var result = NumberParser.Parse(text, 10);

        Assert.True(result.IsEmpty);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("-")]
    [InlineData("+")]
    [InlineData("0x")]
    [InlineData("0b")]
    public void Rejects_input_without_digits(string text)
    {
        var radix = text.Contains('x') ? 16 : text.Contains('b') ? 2 : 10;
        var result = NumberParser.Parse(text, radix);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Parses_numbers_far_beyond_64_bits()
    {
        var expected = BigInteger.Pow(7, 200) + 12345;
        var text = NumberFormatter.Format(expected, 10);

        var result = NumberParser.Parse(text, 10);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void Rejects_input_over_the_length_limit()
    {
        var text = new string('1', NumberParser.MaxInputLength + 1);

        var result = NumberParser.Parse(text, 2);

        Assert.False(result.IsValid);
        Assert.Contains("too long", result.Error);
    }
}

public class NumberFormatterTests
{
    [Theory]
    [InlineData(255, 2, false, false, "11111111")]
    [InlineData(255, 2, false, true, "1111 1111")]
    [InlineData(255, 8, false, false, "377")]
    [InlineData(255, 10, false, true, "255")]
    [InlineData(255, 16, false, false, "FF")]
    [InlineData(255, 16, true, false, "0xFF")]
    [InlineData(-255, 16, true, false, "-0xFF")]
    [InlineData(0, 10, false, false, "0")]
    [InlineData(1295, 36, false, false, "ZZ")]
    public void Formats_values(int value, int radix, bool prefix, bool group, string expected)
    {
        var options = new FormatOptions(UpperCase: true, IncludePrefix: prefix, Group: group);

        Assert.Equal(expected, NumberFormatter.Format(new BigInteger(value), radix, options));
    }

    [Fact]
    public void Groups_from_the_right()
    {
        Assert.Equal("1 000", NumberFormatter.Format(1000, 10, new FormatOptions(Group: true)));
        Assert.Equal("7 777", NumberFormatter.Format(4095, 8, new FormatOptions(Group: true)));
        Assert.Equal("1111 1111 1111 1111", NumberFormatter.Format(65535, 2, new FormatOptions(Group: true)));
    }

    [Fact]
    public void Uses_lowercase_when_requested()
    {
        Assert.Equal("ff", NumberFormatter.Format(255, 16, new FormatOptions(UpperCase: false)));
        Assert.Equal("zz", NumberFormatter.Format(1295, 36, new FormatOptions(UpperCase: false)));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(32)]
    [InlineData(36)]
    public void Round_trips_with_prefixes_and_grouping(int radix)
    {
        var value = BigInteger.Pow(7, 40) + 12345;
        var text = NumberFormatter.Format(
            value,
            radix,
            new FormatOptions(UpperCase: true, IncludePrefix: true, Group: true));

        var parsed = NumberParser.Parse(text, radix);

        Assert.True(parsed.IsValid, parsed.Error);
        Assert.Equal(value, parsed.Value);
    }

    [Fact]
    public void Digit_count_ignores_sign_and_prefix()
    {
        Assert.Equal(3, NumberFormatter.DigitCount(new BigInteger(-255), 10));
        Assert.Equal(2, NumberFormatter.DigitCount(new BigInteger(255), 16));
        Assert.Equal(8, NumberFormatter.DigitCount(new BigInteger(255), 2));
    }
}

public class NumberAnalyzerTests
{
    [Fact]
    public void Describes_a_positive_value()
    {
        var analysis = NumberAnalyzer.Analyze(255);

        Assert.Equal("255", analysis.Decimal);
        Assert.Equal("Positive", analysis.Sign);
        Assert.Equal(8, analysis.BitLength);
        Assert.Equal(1, analysis.ByteLength);
        Assert.Equal(3, analysis.DecimalDigits);
        Assert.False(analysis.IsEven);
        Assert.False(analysis.IsPowerOfTwo);

        var eight = analysis.Widths.Single(w => w.Width == 8);
        Assert.True(eight.FitsUnsigned);
        Assert.False(eight.FitsSigned);
        Assert.Equal("1111 1111", eight.Binary);
        Assert.Equal("FF", eight.Hex);
        Assert.Equal("255", eight.UnsignedValue);
        Assert.Equal("-1", eight.SignedValue);

        var sixteen = analysis.Widths.Single(w => w.Width == 16);
        Assert.True(sixteen.FitsSigned);
        Assert.Equal("255", sixteen.SignedValue);
    }

    [Fact]
    public void Describes_negative_two_complement()
    {
        var analysis = NumberAnalyzer.Analyze(-1);

        Assert.Equal("Negative", analysis.Sign);

        var eight = analysis.Widths.Single(w => w.Width == 8);
        Assert.False(eight.FitsUnsigned);
        Assert.True(eight.FitsSigned);
        Assert.Equal("1111 1111", eight.Binary);
        Assert.Equal("255", eight.UnsignedValue);
        Assert.Equal("-1", eight.SignedValue);
    }

    [Fact]
    public void Describes_zero()
    {
        var analysis = NumberAnalyzer.Analyze(0);

        Assert.Equal("Zero", analysis.Sign);
        Assert.Equal(1, analysis.BitLength);
        Assert.Equal(1, analysis.ByteLength);
        Assert.True(analysis.IsEven);
        Assert.False(analysis.IsPowerOfTwo);
        Assert.Equal("N", analysis.Encodings.Roman);

        var eight = analysis.Widths.Single(w => w.Width == 8);
        Assert.Equal("0000 0000", eight.Binary);
        Assert.Equal("00", eight.Hex);
        Assert.True(eight.FitsSigned);
        Assert.True(eight.FitsUnsigned);
    }

    [Fact]
    public void Detects_powers_of_two()
    {
        Assert.True(NumberAnalyzer.Analyze(1).IsPowerOfTwo);
        Assert.True(NumberAnalyzer.Analyze(1024).IsPowerOfTwo);
        Assert.False(NumberAnalyzer.Analyze(1023).IsPowerOfTwo);
        Assert.False(NumberAnalyzer.Analyze(-1024).IsPowerOfTwo);
    }

    [Fact]
    public void Values_beyond_64_bits_overflow_every_fixed_width()
    {
        var analysis = NumberAnalyzer.Analyze(BigInteger.Pow(2, 64));

        Assert.Equal(65, analysis.BitLength);
        Assert.Equal(9, analysis.ByteLength);

        foreach (var width in analysis.Widths)
        {
            Assert.False(width.FitsUnsigned);
            Assert.False(width.FitsSigned);
        }
    }

    [Fact]
    public void Boundary_values_fit_their_widths()
    {
        Assert.True(NumberAnalyzer.Analyze(127).Widths.Single(w => w.Width == 8).FitsSigned);
        Assert.False(NumberAnalyzer.Analyze(128).Widths.Single(w => w.Width == 8).FitsSigned);
        Assert.True(NumberAnalyzer.Analyze(-128).Widths.Single(w => w.Width == 8).FitsSigned);
        Assert.False(NumberAnalyzer.Analyze(-129).Widths.Single(w => w.Width == 8).FitsSigned);
        Assert.True(NumberAnalyzer.Analyze(255).Widths.Single(w => w.Width == 8).FitsUnsigned);
        Assert.False(NumberAnalyzer.Analyze(256).Widths.Single(w => w.Width == 8).FitsUnsigned);
    }
}

public class RomanNumeralTests
{
    [Theory]
    [InlineData(0, "N")]
    [InlineData(1, "I")]
    [InlineData(4, "IV")]
    [InlineData(9, "IX")]
    [InlineData(40, "XL")]
    [InlineData(90, "XC")]
    [InlineData(400, "CD")]
    [InlineData(900, "CM")]
    [InlineData(1994, "MCMXCIV")]
    [InlineData(3999, "MMMCMXCIX")]
    public void Converts_classical_values(int value, string expected)
    {
        Assert.Equal(expected, RomanNumerals.ToRoman(value));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4000)]
    [InlineData(100000)]
    public void Returns_null_outside_the_classical_range(int value)
    {
        Assert.Null(RomanNumerals.ToRoman(value));
    }
}

public class EncodingTests
{
    [Fact]
    public void Describes_ascii()
    {
        var encodings = NumberAnalyzer.Analyze(65).Encodings;

        Assert.Equal("A", encodings.Character);
        Assert.True(encodings.IsPrintable);
        Assert.Equal("U+0041", encodings.CodePoint);
        Assert.Equal("Basic Latin", encodings.Block);
        Assert.Equal("Uppercase letter", encodings.Category);
        Assert.Equal("41", encodings.Utf8);
        Assert.Equal("0041", encodings.Utf16);
        Assert.Equal("00000041", encodings.Utf32);
        Assert.Equal("QQ==", encodings.Base64);
        Assert.Equal("&#x41;", encodings.HtmlEntity);
        Assert.Equal("0.0.0.65", encodings.Ipv4);
        Assert.Equal("#000041", encodings.CssColor);
        Assert.Equal("rgb(0, 0, 65)", encodings.CssRgb);
    }

    [Fact]
    public void Describes_an_emoji_outside_the_bmp()
    {
        var encodings = NumberAnalyzer.Analyze(0x1F600).Encodings;

        Assert.Equal("😀", encodings.Character);
        Assert.Equal("U+1F600", encodings.CodePoint);
        Assert.Equal("F0 9F 98 80", encodings.Utf8);
        Assert.Equal("D83D DE00", encodings.Utf16);
        Assert.Equal("8J+YgA==", encodings.Base64);
        Assert.Equal("Emoticons", encodings.Block);
    }

    [Fact]
    public void Describes_control_characters()
    {
        var encodings = NumberAnalyzer.Analyze(10).Encodings;

        Assert.Equal("LF", encodings.AsciiName);
        Assert.False(encodings.IsPrintable);
        Assert.Equal("0A", encodings.Utf8);
    }

    [Fact]
    public void Does_not_produce_a_character_for_a_surrogate_code_point()
    {
        var encodings = NumberAnalyzer.Analyze(0xD800).Encodings;

        Assert.Equal("U+D800", encodings.CodePoint);
        Assert.Null(encodings.Character);
        Assert.False(encodings.IsPrintable);
    }

    [Fact]
    public void Omits_unicode_details_above_the_scalar_range()
    {
        var encodings = NumberAnalyzer.Analyze(BigInteger.One << 32).Encodings;

        Assert.Null(encodings.CodePoint);
        Assert.Null(encodings.Character);
        Assert.Null(encodings.CssColor);
        Assert.Null(encodings.Ipv4);
        Assert.NotNull(encodings.Ipv6);
    }

    [Fact]
    public void Formats_ipv4_and_ipv6()
    {
        Assert.Equal("255.255.255.255", NumberAnalyzer.Analyze(uint.MaxValue).Encodings.Ipv4);
        Assert.Equal("1.2.3.4", NumberAnalyzer.Analyze(0x01020304).Encodings.Ipv4);
        Assert.Equal(
            "0000:0000:0000:0000:0000:0000:0000:0001",
            NumberAnalyzer.Analyze(1).Encodings.Ipv6);
        Assert.Equal(
            "ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff",
            NumberAnalyzer.Analyze((BigInteger.One << 128) - 1).Encodings.Ipv6);
    }

    [Fact]
    public void Formats_css_colours()
    {
        var encodings = NumberAnalyzer.Analyze(0xFF0000).Encodings;

        Assert.Equal("#FF0000", encodings.CssColor);
        Assert.Equal("rgb(255, 0, 0)", encodings.CssRgb);
    }

    [Fact]
    public void Negative_values_have_no_unicode_or_network_forms()
    {
        var encodings = NumberAnalyzer.Analyze(-1).Encodings;

        Assert.Null(encodings.CodePoint);
        Assert.Null(encodings.Ipv4);
        Assert.Null(encodings.Ipv6);
        Assert.Null(encodings.CssColor);
        Assert.Null(encodings.Roman);
    }
}
