using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>
/// The 14 Font fields of frmSuitShoot.cs:184-198 map to the files of the fonts asset's index.md table, and the eight
/// files and their 40 window-resolution sets load at their baked sizes, all required.
/// </summary>
public class GameFontsTests
{
    [Fact]
    public void GameFont_HasTheFourteen2009Fields()
    {
        Assert.Equal(14, Enum.GetValues<GameFont>().Length);
    }

    [Theory]
    [InlineData(GameFont.BottomBorderSetText, "arial5")]
    [InlineData(GameFont.BottomBorder, "arial7")]
    [InlineData(GameFont.LowWeapon, "arial7")]
    [InlineData(GameFont.TimeLeft, "arial7")]
    [InlineData(GameFont.TopBorder, "arial8")]
    [InlineData(GameFont.PowerUpCollected, "arial8")]
    [InlineData(GameFont.WeaponUpgrade, "arial8")]
    [InlineData(GameFont.LowShieldsAndHull, "arial8")]
    [InlineData(GameFont.LevelChange, "arial9")]
    [InlineData(GameFont.GameOver, "arial11")]
    [InlineData(GameFont.Retry, "xirod6")]
    [InlineData(GameFont.Pause, "xirod7")]
    [InlineData(GameFont.HighScoreTable, "xirod8")]
    [InlineData(GameFont.EnterName, "xirod8")]
    public void FileFor_MatchesTheFontAssetTable(GameFont font, string file)
    {
        Assert.Equal(file, GameFonts.FileFor(font));
    }

    [Fact]
    public void FileFor_EveryMember_IsOneOfTheEightFiles()
    {
        var names = GameFonts.All.Select(f => f.Name).ToHashSet();
        Assert.All(Enum.GetValues<GameFont>(), f => Assert.Contains(GameFonts.FileFor(f), names));
        Assert.Throws<ArgumentOutOfRangeException>(() => GameFonts.FileFor((GameFont)99));
    }

    [Fact]
    public void All_IsTheEightFilesAtTheirInfoSizes()
    {
        Assert.Equal(
            new (string, float)[]
            {
                ("arial5", 7f), ("arial7", 9f), ("arial8", 11f), ("arial9", 12f), ("arial11", 15f),
                ("xirod6", 8f), ("xirod7", 9f), ("xirod8", 11f),
            },
            GameFonts.All);
    }

    [Fact]
    public void Load_ReturnsFortyEightFonts_TheEightOfAll_AndTheirX2ToX6Sets()
    {
        var fonts = GameFonts.Load(AppContext.BaseDirectory);

        Assert.Equal(48, fonts.Count);
        foreach (var (name, size) in GameFonts.All)
        {
            Assert.Equal(name, fonts[name].Name);
            Assert.Equal(size, fonts[name].Size);
            Assert.Equal(256f, fonts[name].PageSide);
            for (var k = 2; k <= 6; k++)
            {
                var scaled = fonts[GameFonts.ScaledName(name, k)];
                Assert.Equal(name + "_x" + k, scaled.Name);
                Assert.Equal(size * k, scaled.Size);
                Assert.Contains(scaled.PageSide, new[] { 256f, 512f, 1024f });
            }
        }
    }

    [Fact]
    public void Load_WithoutTheWindowResolutionSets_Throws()
    {
        var root = Path.Combine(Path.GetTempPath(), "suitshoot-fonts-" + Guid.NewGuid().ToString("N"));
        try
        {
            var dir = Path.Combine(root, "assets", "fonts");
            Directory.CreateDirectory(dir);
            foreach (var (name, _) in GameFonts.All)
            {
                File.Copy(Path.Combine(AppContext.BaseDirectory, "assets", "fonts", name + ".fnt"), Path.Combine(dir, name + ".fnt"));
            }

            Assert.Throws<FileNotFoundException>(() => GameFonts.Load(root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ScaledName_AppendsXK()
    {
        Assert.Equal("arial8_x3", GameFonts.ScaledName("arial8", 3));
        Assert.Equal("xirod8_x6", GameFonts.ScaledName("xirod8", 6));
    }

    [Fact]
    public void Paths_AndYakName()
    {
        Assert.Equal("assets/fonts/xirod7.fnt", GameFonts.FntRelativePath("xirod7"));
        Assert.Equal("assets/fonts/xirod7_0.png", GameFonts.PageRelativePath("xirod7"));
        Assert.Equal("fonts/xirod7_0", GameFonts.PageYakName(BitmapFontTests.Fonts["xirod7"]));
    }
}
