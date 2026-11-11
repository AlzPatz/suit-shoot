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

    // The 2009 strings of the fonts asset's tools/verify_scaled.py (suit-shoot-fonts v2, a-af5ba3693c9d13cf), each file
    // drawn through one GameFont that maps to it (GameFonts.FileFor).
    private static readonly (string File, GameFont Font, string[] Strings)[] ScaledStrings =
    [
        ("arial8", GameFont.TopBorder,
            new[] { "DISTANCE TO CORE: 9,978mkm", "TIME TO DESTRUCT: 598s", "SCORE: 1,234,567", "WEAPON UPGRADED!" }),
        ("arial5", GameFont.BottomBorderSetText, new[] { "HULL STRENGTH -----", "SHIELD ENERGY --", "WEAPONS  +++" }),
        ("arial7", GameFont.BottomBorder,
            new[]
            {
                "S: 100% | H: 100%", "LOWPOWER", "HIPOWER", "SINGLE", "DOUBLE", "TRIPLE", "SUPER:10s",
                "WARNING - SHIP DESTRUCTION IMMINENT",
            }),
        ("arial9", GameFont.LevelChange, new[] { "Wave One: Outer Colony", "Warning...Entering Suit Space" }),
        ("arial11", GameFont.GameOver, new[] { "GAMEOVER - SCORE: 1,234,567" }),
        ("xirod6", GameFont.Retry,
            new[] { "Enter : Retry", "Escape : Return To Title", "Time Remaining: 9", "With Funky Fresh Tunes" }),
        ("xirod7", GameFont.Pause, new[] { "GAME PAUSED", "P TO CONTINUE" }),
        ("xirod8", GameFont.HighScoreTable,
            new[] { "New High Score!", "Enter Name", "SUPERNOOB", "158,800", new string('-', 36) }),
    ];

    private static SpriteQuad[] DrawAt(int textScale, GameFont font, string text, float x, float y)
    {
        var batch = Batch();
        batch.TextScale = textScale;
        batch.DrawString(font, text, Argb.FromArgb(255, 0, 0), x, y);
        return batch.Flush().Select(i => Assert.IsType<SpriteQuad>(i)).ToArray();
    }

    // The ink box (left, top, right, bottom) in game px, as verify_scaled.py's ink(): every quad but those whose glyph
    // in the set used is the empty 1×1 at xoffset 0, yoffset 0.
    private static (float L, float T, float R, float B) InkBox(SpriteQuad[] quads, BitmapFont set, string text)
    {
        Assert.Equal(text.Length, quads.Length);
        float l = float.MaxValue, t = float.MaxValue, r = float.MinValue, b = float.MinValue;
        for (var i = 0; i < text.Length; i++)
        {
            var g = set.TryGetGlyph(text[i], out var glyph) ? glyph : set.Fallback;
            if (g.Width == 1 && g.Height == 1 && g.XOffset == 0 && g.YOffset == 0)
            {
                continue;
            }

            foreach (var corner in quads[i].Positions)
            {
                var p = CoordinateHelper.ScreenToGame(corner);
                l = Math.Min(l, p.X);
                t = Math.Min(t, p.Y);
                r = Math.Max(r, p.X);
                b = Math.Max(b, p.Y);
            }
        }

        return (l, t, r, b);
    }

    [Fact]
    public void TextScale_DefaultsToOne()
    {
        Assert.Equal(1, Batch().TextScale);
    }

    [Fact]
    public void TextScale_BelowOne_Throws()
    {
        var batch = Batch();
        Assert.Throws<ArgumentOutOfRangeException>(() => { batch.TextScale = 0; });
    }

    [Fact]
    public void DrawString_AtTextScale3_TopBorderDistanceString_LandsOnWholeTargetPixels()
    {
        const string text = "DISTANCE TO CORE: 9,978mkm";
        var quads = DrawAt(3, GameFont.TopBorder, text, 14, 14);

        Assert.Equal(text.Length, quads.Length);
        Assert.All(quads, q => Assert.Equal("fonts/arial8_x3_0", q.Texture));
        foreach (var q in quads)
        {
            foreach (var corner in q.Positions)
            {
                var p = CoordinateHelper.ScreenToGame(corner);
                // Corners are (whole scene px) / 3 in float, then −150 / +150 through GameToScreen/ScreenToGame: at
                // |v| ≤ 300 each float op errs below 3e-5, so ×3 stays well inside 1e-3 of a whole number.
                Assert.True(Math.Abs((p.X * 3) - Math.Round(p.X * 3)) <= 1e-3, $"x {p.X} × 3 is not whole");
                Assert.True(Math.Abs((p.Y * 3) - Math.Round(p.Y * 3)) <= 1e-3, $"y {p.Y} × 3 is not whole");
            }
        }

        // The UVs are on the x3 page (arial8_x3 has a 256 page side; the corners divide by its PageSide).
        var g = BitmapFontTests.Fonts["arial8_x3"].Glyphs['D'];
        Assert.Equal(new Vector2(g.U0, g.V0), quads[0].TexCoords[0]);
        Assert.Equal(new Vector2(g.U1, g.V1), quads[0].TexCoords[3]);
    }

    [Fact]
    public void DrawString_AtEveryTextScale_InkEdgesStayWithinOneGamePixelOfTheGameSizeSet()
    {
        // verify_scaled.py's bound: every ink edge within 1.0 game px (its worst case is exactly 1.00, arial7 at x2/x3).
        // The extra 1e-3 only absorbs float error from the /K and the GameToScreen/ScreenToGame round trip (< 1e-4).
        const double Bound = 1.0 + 1e-3;
        foreach (var (file, font, strings) in ScaledStrings)
        {
            Assert.Equal(file, GameFonts.FileFor(font));
            foreach (var text in strings)
            {
                var b1 = InkBox(DrawAt(1, font, text, 14, 14), BitmapFontTests.Fonts[file], text);
                for (var k = 2; k <= 6; k++)
                {
                    var bk = InkBox(DrawAt(k, font, text, 14, 14), BitmapFontTests.Fonts[GameFonts.ScaledName(file, k)], text);
                    var drift = new[] { bk.L - b1.L, bk.T - b1.T, bk.R - b1.R, bk.B - b1.B }.Max(d => Math.Abs(d));
                    Assert.True(drift <= Bound, $"{file}_x{k} '{text}': ink-edge drift {drift} game px, {b1} vs {bk}");
                }
            }
        }
    }

    [Fact]
    public void MeasureString_IsTheSameAtEveryTextScale()
    {
        foreach (var (_, font, strings) in ScaledStrings)
        {
            foreach (var text in strings)
            {
                var batch = Batch();
                var at1 = batch.MeasureString(font, text);
                for (var k = 1; k <= 6; k++)
                {
                    batch.TextScale = k;
                    Assert.Equal(at1, batch.MeasureString(font, text));
                }
            }
        }
    }
}
