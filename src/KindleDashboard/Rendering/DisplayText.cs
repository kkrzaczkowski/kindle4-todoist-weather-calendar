using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SixLabors.Fonts;
using SixLabors.Fonts.Unicode;

namespace KindleDashboard.Rendering;

internal static partial class DisplayText
{
    // Link text may hold one level of nested brackets, and the URL one level of parentheses.
    [GeneratedRegex("""\[((?:[^\[\]]|\[[^\[\]]*\])+)\]\((?:[^()\s]|\([^()\s]*\))+(?:\s+"[^"]*")?\)""")]
    private static partial Regex MarkdownLink();

    /// <summary>
    /// Reduces markdown links to their text, removes characters the font has no glyph for
    /// (emoji would render as empty boxes), and collapses whitespace to keep text on one line.
    /// </summary>
    public static string Clean(string? text, Font font)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var result = new StringBuilder(text.Length);
        foreach (var rune in MarkdownLink().Replace(text, "$1").EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune))
            {
                if (result.Length > 0 && result[^1] != ' ')
                {
                    result.Append(' ');
                }
            }
            else if (IsDrawable(rune, font))
            {
                result.Append(rune.ToString());
            }
        }

        return result.ToString().TrimEnd();
    }

    private static bool IsDrawable(Rune rune, Font font)
    {
        if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
            || rune.Value is >= 0xFE00 and <= 0xFE0F)
        {
            return false;
        }

        return font.TryGetGlyphs(new CodePoint(rune.Value), out var glyphs)
            && glyphs.All(glyph => glyph.GlyphMetrics.GlyphType != GlyphType.Fallback);
    }
}
