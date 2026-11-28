using System.Globalization;

namespace NumberCraft.Core;

/// <summary>Friendly names for ASCII controls and Unicode blocks.</summary>
public static class UnicodeDetails
{
    private static readonly string[] AsciiControlNames =
    {
        "NUL", "SOH", "STX", "ETX", "EOT", "ENQ", "ACK", "BEL",
        "BS", "TAB", "LF", "VT", "FF", "CR", "SO", "SI",
        "DLE", "DC1", "DC2", "DC3", "DC4", "NAK", "SYN", "ETB",
        "CAN", "EM", "SUB", "ESC", "FS", "GS", "RS", "US"
    };

    private static readonly (int Start, int End, string Name)[] Blocks =
    {
        (0x0000, 0x007F, "Basic Latin"),
        (0x0080, 0x00FF, "Latin-1 Supplement"),
        (0x0100, 0x017F, "Latin Extended-A"),
        (0x0180, 0x024F, "Latin Extended-B"),
        (0x0250, 0x02AF, "IPA Extensions"),
        (0x02B0, 0x02FF, "Spacing Modifier Letters"),
        (0x0300, 0x036F, "Combining Diacritical Marks"),
        (0x0370, 0x03FF, "Greek and Coptic"),
        (0x0400, 0x04FF, "Cyrillic"),
        (0x0590, 0x05FF, "Hebrew"),
        (0x0600, 0x06FF, "Arabic"),
        (0x0900, 0x097F, "Devanagari"),
        (0x0E00, 0x0E7F, "Thai"),
        (0x10A0, 0x10FF, "Georgian"),
        (0x1E00, 0x1EFF, "Latin Extended Additional"),
        (0x1F00, 0x1FFF, "Greek Extended"),
        (0x2000, 0x206F, "General Punctuation"),
        (0x2070, 0x209F, "Superscripts and Subscripts"),
        (0x20A0, 0x20CF, "Currency Symbols"),
        (0x20D0, 0x20FF, "Combining Diacritical Marks for Symbols"),
        (0x2100, 0x214F, "Letterlike Symbols"),
        (0x2150, 0x218F, "Number Forms"),
        (0x2190, 0x21FF, "Arrows"),
        (0x2200, 0x22FF, "Mathematical Operators"),
        (0x2300, 0x23FF, "Miscellaneous Technical"),
        (0x2500, 0x257F, "Box Drawing"),
        (0x2580, 0x259F, "Block Elements"),
        (0x25A0, 0x25FF, "Geometric Shapes"),
        (0x2600, 0x26FF, "Miscellaneous Symbols"),
        (0x2700, 0x27BF, "Dingbats"),
        (0x3000, 0x303F, "CJK Symbols and Punctuation"),
        (0x3040, 0x309F, "Hiragana"),
        (0x30A0, 0x30FF, "Katakana"),
        (0x4E00, 0x9FFF, "CJK Unified Ideographs"),
        (0xAC00, 0xD7AF, "Hangul Syllables"),
        (0xFB00, 0xFB4F, "Alphabetic Presentation Forms"),
        (0xFE00, 0xFE0F, "Variation Selectors"),
        (0xFE30, 0xFE4F, "CJK Compatibility Forms"),
        (0x1F000, 0x1F02F, "Mahjong Tiles"),
        (0x1F300, 0x1F5FF, "Miscellaneous Symbols and Pictographs"),
        (0x1F600, 0x1F64F, "Emoticons"),
        (0x1F680, 0x1F6FF, "Transport and Map Symbols"),
        (0x1F900, 0x1F9FF, "Supplemental Symbols and Pictographs"),
        (0x20000, 0x2A6DF, "CJK Unified Ideographs Extension B")
    };

    public static string? AsciiName(int codePoint)
    {
        if (codePoint is >= 0 and <= 31)
        {
            return AsciiControlNames[codePoint];
        }

        return codePoint switch
        {
            32 => "SPACE",
            127 => "DEL",
            _ => null
        };
    }

    public static string? BlockName(int codePoint)
    {
        foreach (var (start, end, name) in Blocks)
        {
            if (codePoint >= start && codePoint <= end)
            {
                return name;
            }
        }

        return null;
    }

    public static string CategoryName(UnicodeCategory category) => category switch
    {
        UnicodeCategory.UppercaseLetter => "Uppercase letter",
        UnicodeCategory.LowercaseLetter => "Lowercase letter",
        UnicodeCategory.TitlecaseLetter => "Titlecase letter",
        UnicodeCategory.ModifierLetter => "Modifier letter",
        UnicodeCategory.OtherLetter => "Other letter",
        UnicodeCategory.NonSpacingMark => "Non-spacing mark",
        UnicodeCategory.SpacingCombiningMark => "Spacing combining mark",
        UnicodeCategory.EnclosingMark => "Enclosing mark",
        UnicodeCategory.DecimalDigitNumber => "Decimal digit",
        UnicodeCategory.LetterNumber => "Letter number",
        UnicodeCategory.OtherNumber => "Other number",
        UnicodeCategory.ConnectorPunctuation => "Connector punctuation",
        UnicodeCategory.DashPunctuation => "Dash punctuation",
        UnicodeCategory.OpenPunctuation => "Open punctuation",
        UnicodeCategory.ClosePunctuation => "Close punctuation",
        UnicodeCategory.InitialQuotePunctuation => "Initial quote",
        UnicodeCategory.FinalQuotePunctuation => "Final quote",
        UnicodeCategory.OtherPunctuation => "Other punctuation",
        UnicodeCategory.MathSymbol => "Math symbol",
        UnicodeCategory.CurrencySymbol => "Currency symbol",
        UnicodeCategory.ModifierSymbol => "Modifier symbol",
        UnicodeCategory.OtherSymbol => "Other symbol",
        UnicodeCategory.SpaceSeparator => "Space separator",
        UnicodeCategory.LineSeparator => "Line separator",
        UnicodeCategory.ParagraphSeparator => "Paragraph separator",
        UnicodeCategory.Control => "Control",
        UnicodeCategory.Format => "Format",
        UnicodeCategory.Surrogate => "Surrogate",
        UnicodeCategory.PrivateUse => "Private use",
        _ => "Unassigned"
    };
}
