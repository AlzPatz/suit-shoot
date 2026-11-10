using System.Numerics;
using SuitShoot.Engine;
using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>
/// Text as GDI+ <c>DrawString(string, Font, Brush, Point)</c> placed it: glyph quads from the top-left point, advancing
/// by xadvance, tinted with the brush; and the pause text centred as frmSuitShoot.cs:5961-5962 does.
/// </summary>
public class TextLayoutTests
{
    private static readonly TextureTable Table = AssetPathTests.LoadTable();

    private static SpriteBatch Batch() => new(Table, BitmapFontTests.Fonts);

    private static Vector2[] Corners(float x0, float y0, float x1, float y1) =>
    [
        CoordinateHelper.GameToScreen(x0, y0),
        CoordinateHelper.GameToScreen(x1, y0),
        CoordinateHelper.GameToScreen(x0, y1),
        CoordinateHelper.GameToScreen(x1, y1),
    ];

    [Fact]
    public void MeasureString_GamePaused_InXirod7_Is96()
    {
        // G9 A9 M11 E9 space4 P9 A9 U9 S9 E9 D9: the plain xadvance sum, no GDI+ pad.
        Assert.Equal(96, Batch().MeasureString(GameFont.Pause, "GAME PAUSED"));
        Assert.Equal(96, BitmapFontTests.Fonts["xirod7"].MeasureString("GAME PAUSED"));
    }

    [Fact]
    public void GamePaused_CentredAs2009_Is102_225()
    {
        // frmSuitShoot.cs:5962: new Point((GAMEWIDTH / 2) - (int)(MeasureString(...).Width / 2), GAMEHEIGHT / 2).
        var batch = Batch();
        var x = ((int)CoordinateHelper.Width / 2) - (batch.MeasureString(GameFont.Pause, "GAME PAUSED") / 2);
        var y = (int)CoordinateHelper.GameHeight / 2;

        Assert.Equal(102, x);
        Assert.Equal(225, y);
    }

    [Fact]
    public void DrawString_PlacesGlyphQuadsFromTheTopLeftPoint_WithTheBrushTint()
    {
        var font = BitmapFontTests.Fonts["xirod7"];
        var g = font.Glyphs['G'];
        var a = font.Glyphs['A'];
        var batch = Batch();

        batch.DrawString(GameFont.Pause, "GA", Argb.FromArgb(255, 0, 0), 10, 20);
        var quads = batch.Flush().Select(i => Assert.IsType<SpriteQuad>(i)).ToList();

        Assert.Equal(2, quads.Count);
        Assert.All(quads, q => Assert.Equal("fonts/xirod7_0", q.Texture));
        Assert.All(quads, q => Assert.Equal(new Tint(1f, 0f, 0f, 1f), q.Tint));

        Assert.Equal(
            Corners(10 + g.XOffset, 20 + g.YOffset, 10 + g.XOffset + g.Width, 20 + g.YOffset + g.Height),
            quads[0].Positions);
        Assert.Equal(new Vector2(g.U0, g.V0), quads[0].TexCoords[0]);
        Assert.Equal(new Vector2(g.U1, g.V0), quads[0].TexCoords[1]);
        Assert.Equal(new Vector2(g.U0, g.V1), quads[0].TexCoords[2]);
        Assert.Equal(new Vector2(g.U1, g.V1), quads[0].TexCoords[3]);

        // The second glyph starts xadvance further right.
        var x1 = 10 + g.XAdvance;
        Assert.Equal(
            Corners(x1 + a.XOffset, 20 + a.YOffset, x1 + a.XOffset + a.Width, 20 + a.YOffset + a.Height),
            quads[1].Positions);
        Assert.Equal(new Vector2(a.U0, a.V0), quads[1].TexCoords[0]);
        Assert.Equal(new Vector2(a.U1, a.V1), quads[1].TexCoords[3]);

        // Painter's order: the later glyph is nearer.
        Assert.True(quads[1].Depth < quads[0].Depth);
    }

    [Fact]
    public void DrawString_ASpace_DrawsAQuad_AndAdvances4()
    {
        var batch = Batch();
        batch.DrawString(GameFont.Pause, "A B", Argb.FromArgb(255, 255, 255), 0, 0);

        Assert.Equal(3, batch.Flush().Count);
        Assert.Equal(4, batch.MeasureString(GameFont.Pause, " "));
    }

    [Fact]
    public void DrawString_AMissingCharacter_DrawsAndMeasuresAsHash()
    {
        var font = BitmapFontTests.Fonts["xirod7"];
        var hash = font.Fallback;
        var batch = Batch();

        batch.DrawString(GameFont.Pause, "é", Argb.FromArgb(255, 255, 255), 0, 0);
        var quad = Assert.IsType<SpriteQuad>(Assert.Single(batch.Flush()));

        Assert.Equal(35, hash.Id);
        Assert.Equal(new Vector2(hash.U0, hash.V0), quad.TexCoords[0]);
        Assert.Equal(new Vector2(hash.U1, hash.V1), quad.TexCoords[3]);
        Assert.Equal(hash.XAdvance, batch.MeasureString(GameFont.Pause, "é"));
    }

    [Fact]
    public void DrawString_OnABatchWithoutFonts_Throws()
    {
        var batch = new SpriteBatch(Table);

        Assert.Throws<InvalidOperationException>(
            () => batch.DrawString(GameFont.Pause, "A", Argb.FromArgb(255, 255, 255), 0, 0));
    }

    [Fact]
    public void StepDrawList_RecordsAStringRequest_AndReplaysOneQuadPerCharacter()
    {
        var list = new StepDrawList();
        list.DrawString(GameFont.GameOver, "GAME OVER", Argb.FromArgb(255, 255, 255), 30, 40);

        var request = Assert.IsType<StringRequest>(Assert.Single(list.Requests));
        Assert.Equal(new StringRequest(GameFont.GameOver, "GAME OVER", Argb.FromArgb(255, 255, 255), 30, 40), request);

        var batch = Batch();
        list.ReplayInto(batch);
        var items = batch.Flush();

        Assert.Equal("GAME OVER".Length, items.Count);
        Assert.All(items, i => Assert.Equal("fonts/arial11_0", Assert.IsType<SpriteQuad>(i).Texture));
    }
}
