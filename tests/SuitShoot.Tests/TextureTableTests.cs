using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>The texture table read from assets/manifest.json (art asset suit-shoot-2009-art-music v3).</summary>
public class TextureTableTests
{
    private static readonly TextureTable Table = AssetPathTests.LoadTable();

    [Fact]
    public void FiftyTwoResourceNames_AllResolve()
    {
        Assert.Equal(52, Table.ResourceNames.Count);
        foreach (var name in Table.ResourceNames)
        {
            Assert.StartsWith("PatsPokerPal.Bitmaps.", name);
            var region = Table.Resolve(name);
            var image = Table.Image(region.Png);
            Assert.InRange(region.X + region.W, 1, image.Width);
            Assert.InRange(region.Y + region.H, 1, image.Height);
        }
    }

    [Fact]
    public void Hearts_IsFrameOneOfTheSuitsStrip()
    {
        Assert.Equal(new TextureRegion("images/Suits_4x19x22.png", 1, 19, 0, 19, 22),
            Table.Resolve("PatsPokerPal.Bitmaps.Hearts.bmp"));
    }

    [Fact]
    public void ShipNewSmallestHit_IsFrameOneOfTheShipStrip()
    {
        Assert.Equal(new TextureRegion("images/ShipNewSmallest_2x41x45.png", 1, 41, 0, 41, 45),
            Table.Resolve("PatsPokerPal.Bitmaps.ShipNewSmallestHit.bmp"));
    }

    [Fact]
    public void TopBar_IsTheKeyedTopBarPng()
    {
        Assert.Equal("images/TopBar.png", Table.Resolve("PatsPokerPal.Bitmaps.TopBar.bmp").Png);
    }

    [Fact]
    public void Images_AreTheTwentySevenNonExtraEntries()
    {
        Assert.Equal(27, Table.Images.Count);
        Assert.DoesNotContain(Table.Images, i => i.Png.Contains("_opaque", StringComparison.Ordinal));
        Assert.False(Table.TryResolve("TopBar_opaque", out _));
        Assert.False(Table.TryResolve("images/TopBar_opaque.png", out _));
        Assert.Throws<KeyNotFoundException>(() => Table.Resolve("ExitRed_opaque"));
        Assert.Throws<KeyNotFoundException>(() => Table.Resolve("PatsPokerPal.Bitmaps.NoSuch.bmp"));
    }

    [Fact]
    public void PngName_ResolvesToTheWholeImage()
    {
        var whole = new TextureRegion("images/Suits_4x19x22.png", 0, 0, 0, 76, 22);
        Assert.Equal(whole, Table.Resolve("Suits_4x19x22"));
        Assert.Equal(whole, Table.Resolve("images/Suits_4x19x22.png"));
        Assert.Equal(new TextureRegion("images/TopBar.png", 0, 0, 0, 295, 63), Table.Resolve("TopBar"));

        var strip = Table.Image("Suits_4x19x22");
        Assert.Equal(new ManifestImage("images/Suits_4x19x22.png", 76, 22, 19, 22, 4), strip);
    }

    [Fact]
    public void YakName_AndOutputPath()
    {
        Assert.Equal("Suits_4x19x22", TextureTable.YakName("images/Suits_4x19x22.png"));
        Assert.Equal("assets/images/TopBar.png", TextureTable.PathUnderOutput("images/TopBar.png"));
    }

    [Fact]
    public void Parse_SkipsExtraEntries_AndTakesTheFirstRegion()
    {
        const string json = """
            {
              "images": [
                { "png": "images/A.png", "width": 4, "height": 2, "frameWidth": 2, "frameHeight": 2, "frames": 2, "extra": false },
                { "png": "images/A_opaque.png", "width": 4, "height": 2, "frameWidth": 4, "frameHeight": 2, "frames": 1, "extra": true },
                { "png": "images/B.png", "width": 1, "height": 1, "frameWidth": 1, "frameHeight": 1, "frames": 1 }
              ],
              "resources": {
                "X.bmp": [ { "png": "images/A.png", "frame": 1, "x": 2, "y": 0, "w": 2, "h": 2 } ]
              }
            }
            """;

        var table = TextureTable.Parse(json);

        Assert.Equal(new[] { "images/A.png", "images/B.png" }, table.Images.Select(i => i.Png));
        Assert.Equal(new TextureRegion("images/A.png", 1, 2, 0, 2, 2), table.Resolve("X.bmp"));
        Assert.False(table.TryResolve("A_opaque", out _));
    }
}
