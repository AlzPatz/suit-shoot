using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>
/// Every asset the app loads exists in the build output (the csproj copies the repo's assets/** there; the
/// ProjectReference carries the copies into the test output too).
/// </summary>
public class AssetPathTests
{
    internal static TextureTable LoadTable() =>
        TextureTable.Load(Path.Combine(AppContext.BaseDirectory, SuitShootApp.ManifestPath));

    [Fact]
    public void Manifest_IsInTheBuildOutput()
    {
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "assets", "manifest.json")));
    }

    [Fact]
    public void EveryNonExtraPng_ExistsUnderAssets_AndWhereYak2DLoadsIt()
    {
        var table = LoadTable();
        Assert.NotEmpty(table.Images);

        foreach (var image in table.Images)
        {
            var underAssets = Path.Combine(AppContext.BaseDirectory, TextureTable.PathUnderOutput(image.Png));
            Assert.True(File.Exists(underAssets), $"missing {underAssets}");

            var yakPath = Path.Combine(
                AppContext.BaseDirectory, SuitShootApp.TextureFolderRoot, TextureTable.YakName(image.Png) + ".png");
            Assert.True(File.Exists(yakPath), $"missing {yakPath}");

            Assert.Equal((image.Width, image.Height), PngHeader.ReadSize(underAssets));
        }
    }

    [Fact]
    public void EveryFont_FntAndPage_AreInTheBuildOutput_WithThePageSideItsFntDeclares()
    {
        var fonts = BitmapFontTests.Fonts;
        Assert.Equal(48, fonts.Count);
        foreach (var (name, font) in fonts)
        {
            var fnt = Path.Combine(AppContext.BaseDirectory, "assets", "fonts", name + ".fnt");
            Assert.True(File.Exists(fnt), $"missing {fnt}");
            Assert.Contains($"file=\"{name}_0.png\"", File.ReadAllLines(fnt).Single(l => l.StartsWith("page ", StringComparison.Ordinal)));

            var side = (int)font.PageSide;
            var page = Path.Combine(AppContext.BaseDirectory, "assets", "fonts", name + "_0.png");
            Assert.True(File.Exists(page), $"missing {page}");
            Assert.Equal((side, side), PngHeader.ReadSize(page));

            // Where yak2d loads the page: <TextureFolderRoot>/fonts/<name>_0.png (GameFonts.PageYakName).
            var yakPath = Path.Combine(AppContext.BaseDirectory, SuitShootApp.TextureFolderRoot, "fonts", name + "_0.png");
            Assert.True(File.Exists(yakPath), $"missing {yakPath}");
            Assert.Equal((side, side), PngHeader.ReadSize(yakPath));
        }

        // The game-size sets keep their 256×256 pages (index.md "Format").
        foreach (var (name, _) in GameFonts.All)
        {
            Assert.Equal(256f, fonts[name].PageSide);
        }
    }

    [Theory]
    [InlineData("LiberationSans-LICENSE.txt")]
    [InlineData("Xirod-CC0.txt")]
    public void FontLicences_SitBesideTheBitmaps(string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "assets", "fonts", "licences", file);
        Assert.True(File.Exists(path), $"missing {path}");
    }

    /// <summary>The menu icon's source: the release copies assets/images/ShipLarge.png as suit-shoot.png (P4).</summary>
    [Fact]
    public void IconSource_ShipLarge_Exists()
    {
        var inRepo = Path.Combine(RepoRoot.Find(), "assets", "images", "ShipLarge.png");
        var inOutput = Path.Combine(AppContext.BaseDirectory, "assets", "images", "ShipLarge.png");

        foreach (var path in new[] { inRepo, inOutput })
        {
            Assert.True(File.Exists(path), $"missing {path}");
            Assert.Equal((240, 266), PngHeader.ReadSize(path));
        }
    }

    [Theory]
    [InlineData("happy.wav")]
    [InlineData("git.wav")]
    [InlineData("Test.wav")]
    public void EveryWav_IsInTheBuildOutput(string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "assets", "audio", file);
        Assert.True(File.Exists(path), $"missing {path}");
    }
}
