using StbImageSharp;

namespace SuitShoot.Tests;

/// <summary>
/// The output pngs decode with StbImageSharp (Yak2D 1.2.x's loader) as straight-alpha RGBA with hard colour-key
/// edges (art asset index.md: key pixel → (0,0,0,0), every other pixel alpha 255).
/// </summary>
public class ImageDecodeTests
{
    private static ImageResult Decode(string name) =>
        ImageResult.FromMemory(
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", "images", name)),
            ColorComponents.RedGreenBlueAlpha);

    [Fact]
    public void Suits_DecodesAs76x22Rgba_WithHardAlpha()
    {
        var image = Decode("Suits_4x19x22.png");

        Assert.Equal(76, image.Width);
        Assert.Equal(22, image.Height);
        Assert.Equal(ColorComponents.RedGreenBlueAlpha, image.Comp);
        Assert.Equal(76 * 22 * 4, image.Data.Length);
        Assert.Equal(0, image.Data[3]);
        for (var i = 3; i < image.Data.Length; i += 4)
        {
            Assert.True(image.Data[i] is 0 or 255, $"alpha {image.Data[i]} at byte {i}");
        }
    }

    [Fact]
    public void TopBar_IsSeeThrough()
    {
        var image = Decode("TopBar.png");

        var transparent = false;
        for (var i = 3; i < image.Data.Length; i += 4)
        {
            transparent |= image.Data[i] == 0;
        }

        Assert.True(transparent, "TopBar.png has no alpha-0 pixel (decision O4: keyed)");
    }
}
