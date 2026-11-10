using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>
/// The 14 Font fields of frmSuitShoot.cs:184-198 map to the files of the fonts asset's index.md table, and the eight
/// files load at their baked sizes.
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
    public void Load_ReturnsEightFonts_WithTheSizesOfAll()
    {
        var fonts = GameFonts.Load(AppContext.BaseDirectory);

        Assert.Equal(8, fonts.Count);
        foreach (var (name, size) in GameFonts.All)
        {
            Assert.Equal(name, fonts[name].Name);
            Assert.Equal(size, fonts[name].Size);
        }
    }

    [Fact]
    public void Paths_AndYakName()
    {
        Assert.Equal("assets/fonts/xirod7.fnt", GameFonts.FntRelativePath("xirod7"));
        Assert.Equal("assets/fonts/xirod7_0.png", GameFonts.PageRelativePath("xirod7"));
        Assert.Equal("fonts/xirod7_0", GameFonts.PageYakName(BitmapFontTests.Fonts["xirod7"]));
    }
}
