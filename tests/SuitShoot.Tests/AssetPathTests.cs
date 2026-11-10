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
