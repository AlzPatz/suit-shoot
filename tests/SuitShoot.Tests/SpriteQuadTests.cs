using System.Numerics;
using SuitShoot.Engine;
using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>
/// Quads land on the right game pixels: rects are anchored top-left like GDI+ <c>Graphics.DrawImage(img, x, y, w, h)</c>
/// and every corner goes through <see cref="CoordinateHelper.GameToScreen(float, float)"/>.
/// </summary>
public class SpriteQuadTests
{
    private static readonly TextureTable Table = AssetPathTests.LoadTable();

    private static Vector2[] Corners(float x0, float y0, float x1, float y1) =>
    [
        CoordinateHelper.GameToScreen(x0, y0),
        CoordinateHelper.GameToScreen(x1, y0),
        CoordinateHelper.GameToScreen(x0, y1),
        CoordinateHelper.GameToScreen(x1, y1),
    ];

    private static readonly Vector2[] HeartsUvs =
    [
        new(19f / 76f, 0f), new(38f / 76f, 0f), new(19f / 76f, 1f), new(38f / 76f, 1f),
    ];

    [Fact]
    public void DrawImage_CoversGamePixels10_20To29_42()
    {
        var batch = new SpriteBatch(Table);
        batch.DrawImage("PatsPokerPal.Bitmaps.Hearts.bmp", 10, 20, 19, 22);

        var quad = Assert.IsType<SpriteQuad>(Assert.Single(batch.Flush()));

        Assert.Equal("Suits_4x19x22", quad.Texture);
        Assert.Equal(Corners(10, 20, 29, 42), quad.Positions);
        // Same numbers spelt out: GameToScreen(x, y) = (x − 150, 255 − y).
        Assert.Equal(new Vector2(-140f, 235f), quad.Positions[0]);
        Assert.Equal(new Vector2(-121f, 213f), quad.Positions[3]);
        Assert.Equal(HeartsUvs, quad.TexCoords);
        Assert.Equal(new Tint(1f, 1f, 1f, 1f), quad.Tint);
    }

    [Fact]
    public void DrawFrame_OfTheSuitsStrip_GivesTheSameQuad()
    {
        var batch = new SpriteBatch(Table);
        batch.DrawFrame("Suits_4x19x22", 1, 10, 20);

        var quad = Assert.IsType<SpriteQuad>(Assert.Single(batch.Flush()));

        Assert.Equal("Suits_4x19x22", quad.Texture);
        Assert.Equal(Corners(10, 20, 29, 42), quad.Positions);
        Assert.Equal(HeartsUvs, quad.TexCoords);
    }

    [Fact]
    public void FillRectangle_CornersAndStraightAlphaTint()
    {
        var batch = new SpriteBatch(Table);
        batch.FillRectangle(Argb.FromArgb(128, 0, 0, 0), 0, 0, 300, 510);
        batch.FillRectangle(Argb.FromArgb(255, 64, 32), 5, 6, 7, 8);

        var items = batch.Flush();
        var fade = Assert.IsType<ColouredShape>(items[0]);
        var box = Assert.IsType<ColouredShape>(items[1]);

        Assert.Equal(Corners(0, 0, 300, 510), fade.Positions);
        Assert.Equal(new[] { 0, 1, 2, 2, 1, 3 }, fade.Indices);
        // Straight alpha: rgb stays 0 and a = 128/255, no premultiply or un-premultiply.
        Assert.All(fade.Colours, c => Assert.Equal(new Tint(0f, 0f, 0f, 128f / 255f), c));

        Assert.Equal(Corners(5, 6, 12, 14), box.Positions);
        Assert.All(box.Colours, c => Assert.Equal(new Tint(1f, 64f / 255f, 32f / 255f, 1f), c));
    }

    [Fact]
    public void DrawLine_IsAOnePixelQuadAlongTheSegment()
    {
        var batch = new SpriteBatch(Table);
        batch.DrawLine(Argb.FromArgb(255, 255, 255), 10, 100, 50, 100);
        batch.DrawLine(Argb.FromArgb(255, 255, 255), 20, 20, 20, 20);

        // The zero-length line draws nothing.
        var line = Assert.IsType<ColouredShape>(Assert.Single(batch.Flush()));

        // Horizontal segment: sides at y ± 0.5.
        Assert.Equal(Corners(10, 100.5f, 50, 99.5f), line.Positions);
        Assert.Equal(new[] { 0, 1, 2, 2, 1, 3 }, line.Indices);
        Assert.All(line.Colours, c => Assert.Equal(new Tint(1f, 1f, 1f, 1f), c));

        // Width 1 across the segment, length 40 along it.
        Assert.Equal(1f, Vector2.Distance(line.Positions[0], line.Positions[2]), 1e-5f);
        Assert.Equal(40f, Vector2.Distance(line.Positions[0], line.Positions[1]), 1e-5f);
    }

    [Fact]
    public void Argb_ToTint_IsStraight()
    {
        Assert.Equal(new Tint(0f, 1f, 0f, 60f / 255f), Argb.FromArgb(60, 0, 255, 0).ToTint());
        Assert.Equal(new Argb(255, 1, 2, 3), Argb.FromArgb(1, 2, 3));
    }
}
