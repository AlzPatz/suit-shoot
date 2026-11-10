using System.Numerics;
using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="SpriteBatch.Flush"/> keeps the 2009 call order (painter's, no sort) with unique, strictly decreasing
/// depths, and the two-rect DrawImage maps its source rect to UVs = srcRect / texture size.
/// </summary>
public class SpriteOrderTests
{
    private static readonly TextureTable Table = AssetPathTests.LoadTable();

    [Fact]
    public void Flush_KeepsCallOrder_WithStrictlyDecreasingUniqueDepths()
    {
        var batch = new SpriteBatch(Table);
        batch.DrawImage("StarsMine3", new Rect(0, 0, 300, 450), new Rect(0, 0, 300, 450));
        batch.FillRectangle(Argb.FromArgb(255, 0, 0), 0, 0, 10, 10);
        batch.DrawImage("PatsPokerPal.Bitmaps.Hearts.bmp", 10, 20, 19, 22);
        batch.DrawLine(Argb.FromArgb(255, 255, 255), 0, 0, 10, 0);
        batch.DrawFrame("Suits_4x19x22", 2, 50, 50);
        batch.FillGradientEllipse(Argb.FromArgb(60, 0, 255, 0), Argb.FromArgb(0, 0, 255, 0), new Rect(0, 0, 60, 60));
        batch.DrawImage("Bullets_3x7x7", 5, 5, 21, 7);

        var items = batch.Flush();

        Assert.Equal(7, items.Count);
        Assert.Equal("StarsMine3", Assert.IsType<SpriteQuad>(items[0]).Texture);
        Assert.IsType<ColouredShape>(items[1]);
        Assert.Equal("Suits_4x19x22", Assert.IsType<SpriteQuad>(items[2]).Texture);
        Assert.Equal(4, Assert.IsType<ColouredShape>(items[3]).Positions.Length);
        Assert.Equal("Suits_4x19x22", Assert.IsType<SpriteQuad>(items[4]).Texture);
        Assert.Equal(1 + SpriteBatch.RimVertices, Assert.IsType<ColouredShape>(items[5]).Positions.Length);
        Assert.Equal("Bullets_3x7x7", Assert.IsType<SpriteQuad>(items[6]).Texture);

        var n = items.Count;
        for (var i = 0; i < n; i++)
        {
            Assert.Equal((n - i) / (n + 1f), items[i].Depth);
            Assert.InRange(items[i].Depth, float.Epsilon, 1f - 1e-6f);
            if (i > 0)
            {
                Assert.True(items[i].Depth < items[i - 1].Depth, $"depth {i} not below {i - 1}");
            }
        }

        Assert.Equal(n, items.Select(i => i.Depth).Distinct().Count());
    }

    [Fact]
    public void Flush_ClearsThePendingList()
    {
        var batch = new SpriteBatch(Table);
        batch.FillRectangle(Argb.FromArgb(255, 0, 0), 0, 0, 10, 10);

        Assert.Single(batch.Flush());
        Assert.Empty(batch.Flush());
    }

    [Fact]
    public void TwoRectDrawImage_UvsAreSrcRectOverTextureSize()
    {
        // The background's bottom-part blit shape (frmSuitShoot.cs:5151-5153): StarsMine3 is 300x1200.
        var batch = new SpriteBatch(Table);
        batch.DrawImage("StarsMine3", new Rect(0, 0, 300, 500), new Rect(0, 700, 300, 500));

        var quad = Assert.IsType<SpriteQuad>(Assert.Single(batch.Flush()));

        Assert.Equal(
            new[]
            {
                new Vector2(0f, 700f / 1200f), new Vector2(1f, 700f / 1200f),
                new Vector2(0f, 1200f / 1200f), new Vector2(1f, 1200f / 1200f),
            },
            quad.TexCoords);
    }

    [Fact]
    public void TwoRectDrawImage_OfAResource_OffsetsByItsRegion()
    {
        // Hearts is (19,0,19,22) in the 76x22 strip; its own pixels (2,3,5,4) are strip pixels (21,3,5,4).
        var batch = new SpriteBatch(Table);
        batch.DrawImage("PatsPokerPal.Bitmaps.Hearts.bmp", new Rect(0, 0, 5, 4), new Rect(2, 3, 5, 4));

        var quad = Assert.IsType<SpriteQuad>(Assert.Single(batch.Flush()));

        Assert.Equal(new Vector2(21f / 76f, 3f / 22f), quad.TexCoords[0]);
        Assert.Equal(new Vector2(26f / 76f, 7f / 22f), quad.TexCoords[3]);
    }

    [Fact]
    public void StepDrawList_ReplaysInRecordingOrder()
    {
        var list = new StepDrawList();
        list.FillRectangle(Argb.FromArgb(255, 0, 0), 0, 0, 10, 10);
        list.DrawImage("TopBar", 0, 0, 295, 63);
        list.DrawImage("StarsMine3", new Rect(0, 0, 300, 450), new Rect(0, 0, 300, 450));
        list.DrawFrame("Suits_4x19x22", 0, 0, 0);
        list.DrawLine(Argb.FromArgb(255, 255, 255), 0, 0, 5, 5);
        list.FillGradientEllipse(Argb.FromArgb(60, 0, 255, 0), Argb.FromArgb(0, 0, 255, 0), new Rect(0, 0, 60, 60));
        Assert.Equal(6, list.Requests.Count);

        var batch = new SpriteBatch(Table);
        list.ReplayInto(batch);
        var items = batch.Flush();

        Assert.Equal(6, items.Count);
        Assert.IsType<ColouredShape>(items[0]);
        Assert.Equal("TopBar", Assert.IsType<SpriteQuad>(items[1]).Texture);
        Assert.Equal("StarsMine3", Assert.IsType<SpriteQuad>(items[2]).Texture);
        Assert.Equal("Suits_4x19x22", Assert.IsType<SpriteQuad>(items[3]).Texture);
        Assert.IsType<ColouredShape>(items[4]);
        Assert.IsType<ColouredShape>(items[5]);

        list.Clear();
        Assert.Empty(list.Requests);
    }
}
