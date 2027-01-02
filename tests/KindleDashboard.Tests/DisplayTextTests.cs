using KindleDashboard.Rendering;
using SixLabors.Fonts;

namespace KindleDashboard.Tests;

public class DisplayTextTests
{
    private static readonly Font Font = LoadFont();

    [Theory]
    [InlineData("Zwykły tekst: żółć, €5 – „test”…", "Zwykły tekst: żółć, €5 – „test”…")]
    [InlineData("Weź udział w [quizie](https://todoist.com/a-b)", "Weź udział w quizie")]
    [InlineData("[a](http://x) i [b](http://y \"tytuł\")", "a i b")]
    [InlineData("[Mgła (film)](https://pl.wikipedia.org/wiki/Mg%C5%82a_(film)) wieczorem", "Mgła (film) wieczorem")]
    [InlineData("[lista [1]](https://x.pl)", "lista [1]")]
    [InlineData("[pilne] zadanie (dom)", "[pilne] zadanie (dom)")]
    [InlineData("Dom \U0001F3E1", "Dom")]
    [InlineData("\u2764\uFE0F Zdrowie \U0001F468\u200D\U0001F469\u200D\U0001F467 rodzina", "Zdrowie rodzina")]
    [InlineData("dwa\n wiersze", "dwa wiersze")]
    [InlineData("\U0001F3E1", "")]
    [InlineData(null, "")]
    public void Clean_KeepsOnlyReadableText(string? text, string expected)
        => Assert.Equal(expected, DisplayText.Clean(text, Font));

    private static Font LoadFont()
    {
        using var stream = typeof(DisplayText).Assembly.GetManifestResourceStream("KindleDashboard.Fonts.NotoSans-Regular.ttf")!;
        return new FontCollection().Add(stream).CreateFont(15);
    }
}