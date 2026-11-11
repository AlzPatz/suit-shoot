using System.Globalization;
using System.Text.RegularExpressions;
using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>
/// The 48 baked .fnt files of the fonts asset (suit-shoot-fonts v2: eight game-size sets and their _x2.._x6
/// window-resolution sets) parse as its index.md "Format" says: 95 chars (ASCII 32–126), one page, the '#' fallback,
/// sizes equal to <c>info size=</c>, and the page side read from <c>common scaleW</c>.
/// </summary>
public class BitmapFontTests
{
    internal static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    /// <summary>Every font file name: the eight of <see cref="GameFonts.All"/> and each one's _x2.._x6.</summary>
    internal static IEnumerable<string> AllNames()
    {
        foreach (var (name, _) in GameFonts.All)
        {
            yield return name;
            for (var k = 2; k <= 6; k++)
            {
                yield return GameFonts.ScaledName(name, k);
            }
        }
    }

    public static TheoryData<string> Names
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var name in AllNames())
            {
                data.Add(name);
            }

            return data;
        }
    }

    [Fact]
    public void Names_AreTheFortyEightFiles()
    {
        Assert.Equal(48, AllNames().Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryFile_Parses95Glyphs_OnePage_WithTheHashFallback(string name)
    {
        var font = Fonts[name];

        Assert.Equal(95, font.Glyphs.Count);
        for (var id = 32; id <= 126; id++)
        {
            Assert.True(font.Glyphs.ContainsKey(id), $"{name} lacks id {id}");
        }

        Assert.Equal(1, font.PageCount);
        Assert.Equal(name + "_0", font.PageTextureName(0));
        Assert.True(font.Glyphs.ContainsKey(35));
        Assert.Equal(35, font.Fallback.Id);

        // Size is the file's own info size= (px), so text draws at scale 1.
        var text = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, GameFonts.FntRelativePath(name).Replace('/', Path.DirectorySeparatorChar)));
        var infoSize = Regex.Match(text, "^info\\b[^\\n]*?\\bsize=(\\d+)", RegexOptions.Multiline);
        Assert.True(infoSize.Success, $"{name} has no info size=");
        Assert.Equal(float.Parse(infoSize.Groups[1].Value, CultureInfo.InvariantCulture), font.Size);
    }

    [Fact]
    public void KnownAdvances_FromTheFntFiles()
    {
        Assert.Equal(9, Fonts["xirod7"].Glyphs['A'].XAdvance);
        Assert.Equal(7, Fonts["arial8"].Glyphs['A'].XAdvance);
        Assert.Equal(4, Fonts["xirod7"].Glyphs[32].XAdvance);
    }

    [Fact]
    public void Parse_ToleratesCrlfAndRunsOfSpaces_IgnoresKerning()
    {
        const string text =
            "info face=\"T\" size=9\r\n" +
            "common lineHeight=12 base=9 scaleW=256 scaleH=256 pages=1\r\n" +
            "page id=0 file=\"t_0.png\"\r\n" +
            "chars count=2\r\n" +
            "char id=35   x=10    y=1     width=5     height=6     xoffset=0     yoffset=3     xadvance=5     page=0  chnl=15\r\n" +
            "char id=65  x=128 y=64  width=9 height=7 xoffset=1 yoffset=2 xadvance=9 page=0 chnl=15\r\n" +
            "kernings count=1\r\n" +
            "kerning first=65 second=65 amount=-1\r\n";

        var font = BitmapFont.Parse("t", 9f, text);

        Assert.Equal(2, font.Glyphs.Count);
        Assert.Equal(1, font.PageCount);
        Assert.Equal(256f, font.PageSide);
        Assert.Equal(new Glyph(65, 128, 64, 9, 7, 1, 2, 9, 0), font.Glyphs[65]);
        Assert.Equal(0.5f, font.Glyphs[65].U0);
        Assert.Equal(0.25f, font.Glyphs[65].V0);
        Assert.Equal(137f / 256f, font.Glyphs[65].U1);
        Assert.Equal(71f / 256f, font.Glyphs[65].V1);
        // Kerning is ignored: "AA" is the plain sum of advances.
        Assert.Equal(18, font.MeasureString("AA"));
    }

    [Fact]
    public void Parse_ReadsScaleW_AsThePageSide()
    {
        const string text =
            "info face=\"T\" size=36\n" +
            "common lineHeight=41 base=33 scaleW=512 scaleH=512 pages=1\n" +
            "page id=0 file=\"t_0.png\"\n" +
            "chars count=2\n" +
            "char id=35 x=10 y=1 width=5 height=6 xoffset=0 yoffset=3 xadvance=5 page=0 chnl=15\n" +
            "char id=65 x=128 y=64 width=9 height=7 xoffset=1 yoffset=2 xadvance=9 page=0 chnl=15\n";

        var font = BitmapFont.Parse("t", 36f, text);

        Assert.Equal(512f, font.PageSide);
        Assert.Equal(512f, font.Glyphs[65].PageSide);
        Assert.Equal(128f / 512f, font.Glyphs[65].U0);
        Assert.Equal(64f / 512f, font.Glyphs[65].V0);
        Assert.Equal((128 + 9) / 512f, font.Glyphs[65].U1);
        Assert.Equal((64 + 7) / 512f, font.Glyphs[65].V1);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryFile_PageSide_IsItsCommonScaleW(string name)
    {
        var text = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, GameFonts.FntRelativePath(name).Replace('/', Path.DirectorySeparatorChar)));
        var scaleW = Regex.Match(text, "^common\\b[^\\n]*?\\bscaleW=(\\d+)", RegexOptions.Multiline);
        Assert.True(scaleW.Success, $"{name} has no common scaleW=");

        Assert.Equal(float.Parse(scaleW.Groups[1].Value, CultureInfo.InvariantCulture), Fonts[name].PageSide);
    }

    [Fact]
    public void Parse_WithoutTheHashGlyph_Throws()
    {
        const string text =
            "chars count=1\n" +
            "char id=65 x=0 y=0 width=9 height=7 xoffset=0 yoffset=2 xadvance=9 page=0 chnl=15\n";

        Assert.Throws<FormatException>(() => BitmapFont.Parse("t", 9f, text));
    }
}
