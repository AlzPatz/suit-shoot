using System.Numerics;
using SuitShoot.Engine;

namespace SuitShoot.Graphics;

/// <summary>
/// The 2009 GDI+ draw calls the port needs, in 300×510 game pixels (top-left origin, y down, rects anchored top-left
/// like <c>Graphics.DrawImage</c>). Implemented by <see cref="SpriteBatch"/> and recorded by <see cref="StepDrawList"/>.
/// </summary>
public interface ISpriteDraw
{
    void DrawImage(string tex, float x, float y, float w, float h);

    void DrawImage(string tex, Rect dest, Rect src);

    void DrawFrame(string strip, int frame, float x, float y);

    void FillRectangle(Argb colour, float x, float y, float w, float h);

    void DrawLine(Argb colour, float x1, float y1, float x2, float y2);

    void FillGradientEllipse(Argb centre, Argb surround, Rect rect);

    /// <summary>
    /// A vertical two-colour <c>LinearGradientBrush</c> fill (the ship's engine, frmSuitShoot.cs:5459-5466):
    /// <paramref name="top"/> along the rect's top edge blending to <paramref name="bottom"/> along its bottom edge.
    /// </summary>
    void FillGradientRectangle(Argb top, Argb bottom, Rect rect);

    /// <summary>
    /// <c>Graphics.DrawString(string, Font, Brush, Point)</c> (e.g. frmSuitShoot.cs:5961-5962), anchored top-left at
    /// (x, y): every 2009 call passes a <c>Point</c>. The glyphs are white and take <paramref name="colour"/> (the
    /// brush) as their tint.
    /// </summary>
    void DrawString(GameFont font, string text, Argb colour, float x, float y);
}

/// <summary>One flushed draw; <see cref="Depth"/> is the assigned yak2d depth, unique and strictly decreasing.</summary>
public abstract record DrawItem(float Depth);

/// <summary>
/// A textured quad. <see cref="Texture"/> is the yak2d texture name (<see cref="TextureTable.YakName"/>).
/// Corners in the order 0 = TL, 1 = TR, 2 = BL, 3 = BR (indices 0,1,2,2,1,3), positions in yak2d screen units,
/// UVs top-left origin.
/// </summary>
public sealed record SpriteQuad(string Texture, Vector2[] Positions, Vector2[] TexCoords, Tint Tint, float Depth)
    : DrawItem(Depth);

/// <summary>An untextured shape with per-vertex colour (FillType.Coloured), positions in yak2d screen units.</summary>
public sealed record ColouredShape(Vector2[] Positions, Tint[] Colours, int[] Indices, float Depth) : DrawItem(Depth);

/// <summary>
/// Collects one frame's draws and turns them into <see cref="DrawItem"/>s. Pure: no yak2d types. Every vertex
/// position goes through <see cref="CoordinateHelper.GameToScreen(float, float)"/>. Text needs the fonts of
/// <see cref="GameFonts.Load"/>; a batch built without them draws everything but text.
/// </summary>
public sealed class SpriteBatch(TextureTable textures, IReadOnlyDictionary<string, BitmapFont>? fonts = null)
    : ISpriteDraw
{
    /// <summary>Rim vertices of the <see cref="FillGradientEllipse"/> triangle fan.</summary>
    public const int RimVertices = 36;

    private static readonly int[] QuadIndices = [0, 1, 2, 2, 1, 3];

    private readonly List<DrawItem> _pending = [];

    private int _textScale = 1;

    /// <summary>
    /// <c>Graphics.DrawImage(Image, x, y, w, h)</c> (e.g. frmSuitShoot.cs:5501-5525, :5788, :5868): the resource's
    /// region stretched into the rect. <paramref name="tex"/> is a resource name or a png name.
    /// </summary>
    public void DrawImage(string tex, float x, float y, float w, float h)
    {
        var region = textures.Resolve(tex);
        AddQuad(region.Png, new Rect(x, y, w, h), new Rect(region.X, region.Y, region.W, region.H));
    }

    /// <summary>
    /// <c>Graphics.DrawImage(Image, Rectangle dest, srcX, srcY, srcW, srcH, GraphicsUnit.Pixel)</c>, the background's
    /// two-part blit (frmSuitShoot.cs:5145-5166). <paramref name="src"/> is in the resource's own pixels.
    /// </summary>
    public void DrawImage(string tex, Rect dest, Rect src)
    {
        var region = textures.Resolve(tex);
        AddQuad(region.Png, dest, new Rect(region.X + src.X, region.Y + src.Y, src.W, src.H));
    }

    /// <summary>
    /// Frame <paramref name="frame"/> of a horizontal strip (png path or base name), drawn 1:1 with its top-left at
    /// (x, y): source rect (frame·frameWidth, 0, frameWidth, frameHeight).
    /// </summary>
    public void DrawFrame(string strip, int frame, float x, float y)
    {
        var image = textures.Image(strip);
        AddQuad(
            image.Png,
            new Rect(x, y, image.FrameWidth, image.FrameHeight),
            new Rect(frame * image.FrameWidth, 0, image.FrameWidth, image.FrameHeight));
    }

    /// <summary>
    /// <c>Graphics.FillRectangle(SolidBrush, x, y, w, h)</c>: gauges, particles (frmSuitShoot.cs:7615, :7769) and fades
    /// (:5035, :5116, :6054). Straight alpha.
    /// </summary>
    public void FillRectangle(Argb colour, float x, float y, float w, float h)
    {
        var tint = colour.ToTint();
        _pending.Add(new ColouredShape(
            [
                CoordinateHelper.GameToScreen(x, y),
                CoordinateHelper.GameToScreen(x + w, y),
                CoordinateHelper.GameToScreen(x, y + h),
                CoordinateHelper.GameToScreen(x + w, y + h),
            ],
            [tint, tint, tint, tint],
            QuadIndices,
            0f));
    }

    /// <summary>
    /// <c>Graphics.DrawLine(Pen, x1, y1, x2, y2)</c> with a 1-px pen: a quad along the segment, its sides offset ±0.5
    /// along the unit normal. A zero-length line draws nothing.
    /// </summary>
    public void DrawLine(Argb colour, float x1, float y1, float x2, float y2)
    {
        var dx = x2 - x1;
        var dy = y2 - y1;
        var length = MathF.Sqrt((dx * dx) + (dy * dy));
        if (!(length > 0f))
        {
            return;
        }

        var nx = -dy / length * 0.5f;
        var ny = dx / length * 0.5f;
        var tint = colour.ToTint();
        _pending.Add(new ColouredShape(
            [
                CoordinateHelper.GameToScreen(x1 + nx, y1 + ny),
                CoordinateHelper.GameToScreen(x2 + nx, y2 + ny),
                CoordinateHelper.GameToScreen(x1 - nx, y1 - ny),
                CoordinateHelper.GameToScreen(x2 - nx, y2 - ny),
            ],
            [tint, tint, tint, tint],
            QuadIndices,
            0f));
    }

    /// <summary>
    /// The shield's <c>PathGradientBrush</c> (frmSuitShoot.cs:5568) over the ellipse path of :5566-5567, filled at
    /// :5602 (the 2009 brush also had a 5-stop ColorBlend, :902-914 / :5588-5600; this is its two-colour form): a
    /// triangle fan, vertex 0 at the rect centre in <paramref name="centre"/>, then <see cref="RimVertices"/> vertices
    /// at angle 2πi/N on the ellipse (rx = W/2, ry = H/2) in <paramref name="surround"/>; triangle i is
    /// (0, 1+i, 1+((i+1) mod N)). Colours interpolate per vertex (FillType.Coloured).
    /// </summary>
    public void FillGradientEllipse(Argb centre, Argb surround, Rect rect)
    {
        var rx = rect.W / 2f;
        var ry = rect.H / 2f;
        var cx = rect.X + rx;
        var cy = rect.Y + ry;
        var centreTint = centre.ToTint();
        var surroundTint = surround.ToTint();

        var positions = new Vector2[RimVertices + 1];
        var colours = new Tint[RimVertices + 1];
        positions[0] = CoordinateHelper.GameToScreen(cx, cy);
        colours[0] = centreTint;
        for (var i = 0; i < RimVertices; i++)
        {
            var angle = 2f * MathF.PI * i / RimVertices;
            positions[1 + i] = CoordinateHelper.GameToScreen(cx + (rx * MathF.Cos(angle)), cy + (ry * MathF.Sin(angle)));
            colours[1 + i] = surroundTint;
        }

        var indices = new int[3 * RimVertices];
        for (var i = 0; i < RimVertices; i++)
        {
            indices[3 * i] = 0;
            indices[(3 * i) + 1] = 1 + i;
            indices[(3 * i) + 2] = 1 + ((i + 1) % RimVertices);
        }

        _pending.Add(new ColouredShape(positions, colours, indices, 0f));
    }

    /// <summary>
    /// The engine's <c>LinearGradientBrush</c> fill (frmSuitShoot.cs:5459-5466) as one quad: corners TL, TR, BL, BR
    /// (as <see cref="FillRectangle"/>) tinted [top, top, bottom, bottom], so the colour blends top → bottom per
    /// vertex (FillType.Coloured). The 2009 brush tiled its blend every 5 or 32 px with a moving phase; this is a
    /// single blend over the rect.
    /// </summary>
    public void FillGradientRectangle(Argb top, Argb bottom, Rect rect)
    {
        var topTint = top.ToTint();
        var bottomTint = bottom.ToTint();
        _pending.Add(new ColouredShape(
            [
                CoordinateHelper.GameToScreen(rect.X, rect.Y),
                CoordinateHelper.GameToScreen(rect.X + rect.W, rect.Y),
                CoordinateHelper.GameToScreen(rect.X, rect.Y + rect.H),
                CoordinateHelper.GameToScreen(rect.X + rect.W, rect.Y + rect.H),
            ],
            [topTint, topTint, bottomTint, bottomTint],
            QuadIndices,
            0f));
    }

    /// <summary>
    /// <c>Graphics.DrawString(string, Font, Brush, Point)</c> (frmSuitShoot.cs:5961-5962): one quad per character on
    /// the font's page "fonts/&lt;name&gt;_0", at the game rect (x + xoffset, y + yoffset, width, height) from the line
    /// top, then x advances by xadvance. No scaling (each font is baked at its game size) and no rounding (2009 passed
    /// whole <c>Point</c>s and glyph metrics are whole, so glyphs land on whole pixels). A character the font lacks
    /// draws as '#'; a space draws its transparent 1×1 glyph, so the quad count is the text length. Glyphs are white
    /// and take the brush colour as tint (fonts asset index.md "Pixels").
    /// <para>
    /// At <see cref="TextScale"/> K &gt; 1 (the stage is rendered at K×) the glyphs come from the window-resolution set
    /// <see cref="GameFonts.ScaledName"/>(<see cref="GameFonts.FileFor"/>(font), K), page "fonts/&lt;name&gt;_x&lt;K&gt;_0",
    /// laid out by the fonts asset's index.md "Window-resolution sets" rule so the string keeps the game-size set's
    /// layout: with W1 = the game-size width (<see cref="MeasureString"/>) and WK = the _x&lt;K&gt; set's, glyph i's pen
    /// is x·K + round(cum_i · W1·K / WK) in scene pixels (cum_i = the _x&lt;K&gt; advances before it; round half to
    /// even, as the asset's verify_scaled.py), and its quad is (pen_i + xoffset, y·K + yoffset, width, height) / K in
    /// game pixels. With whole x and y every glyph lands on whole scene pixels, one texel per pixel.
    /// </para>
    /// </summary>
    public void DrawString(GameFont font, string text, Argb colour, float x, float y)
    {
        var baseFont = Font(font);
        var tint = colour.ToTint();
        var k = TextScale;
        if (k == 1)
        {
            var texture1 = GameFonts.PageYakName(baseFont);
            var xCur = x;
            foreach (var c in text)
            {
                var g = baseFont.TryGetGlyph(c, out var glyph) ? glyph : baseFont.Fallback;
                AddQuad(
                    texture1,
                    new Rect(xCur + g.XOffset, y + g.YOffset, g.Width, g.Height),
                    [new(g.U0, g.V0), new(g.U1, g.V0), new(g.U0, g.V1), new(g.U1, g.V1)],
                    tint);
                xCur += g.XAdvance;
            }

            return;
        }

        var f = FontByName(GameFonts.ScaledName(GameFonts.FileFor(font), k));
        var texture = GameFonts.PageYakName(f);
        var w1 = baseFont.MeasureString(text);
        var wk = f.MeasureString(text);
        // Same order as verify_scaled.py: stretch = W1·K / WK first, then cum · stretch, in double.
        var stretch = wk > 0 ? w1 * k / (double)wk : 1.0;
        var x0 = (double)x * k;
        var yTop = (double)y * k;
        var cum = 0;
        foreach (var c in text)
        {
            var g = f.TryGetGlyph(c, out var glyph) ? glyph : f.Fallback;
            // Math.Round(double) rounds half to even, as Python's round() in verify_scaled.py.
            var pen = x0 + Math.Round(cum * stretch);
            AddQuad(
                texture,
                new Rect(
                    (float)((pen + g.XOffset) / k),
                    (float)((yTop + g.YOffset) / k),
                    g.Width / (float)k,
                    g.Height / (float)k),
                [new(g.U0, g.V0), new(g.U1, g.V0), new(g.U0, g.V1), new(g.U1, g.V1)],
                tint);
            cum += g.XAdvance;
        }
    }

    /// <summary>
    /// The K the stage is rendered at (<see cref="WindowLayout.TextScale"/>, 1..<see cref="WindowLayout.MaxTextScale"/>):
    /// <see cref="DrawString"/> draws with the <c>_x&lt;K&gt;</c> font set at K &gt; 1. Default 1 (the game-size sets).
    /// The app sets it before replaying a step's requests.
    /// </summary>
    public int TextScale
    {
        get => _textScale;
        set => _textScale = value >= 1
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), value, "the text scale is at least 1");
    }

    /// <summary>
    /// The width of <paramref name="text"/> in <paramref name="font"/>: the plain sum of xadvances, with no GDI+
    /// <c>MeasureString</c> pad (fonts asset index.md "MeasureString offset"), so text centred as
    /// frmSuitShoot.cs:5962 does may sit 1–3 px off 2009. Always the game-size set, in game pixels, whatever the
    /// <see cref="TextScale"/>.
    /// </summary>
    public int MeasureString(GameFont font, string text) => Font(font).MeasureString(text);

    /// <summary>
    /// Ends the frame: items in submission order (painter's, the 2009 call order; no sort). Item i of n gets yak2d
    /// Depth (n − i) / (n + 1): unique, strictly decreasing, strictly inside (0, 1), all on layer 0. Clears the
    /// pending list.
    /// </summary>
    public IReadOnlyList<DrawItem> Flush()
    {
        var n = _pending.Count;
        var items = new DrawItem[n];
        for (var i = 0; i < n; i++)
        {
            items[i] = _pending[i] with { Depth = (n - i) / (n + 1f) };
        }

        _pending.Clear();
        return items;
    }

    private BitmapFont Font(GameFont font) => FontByName(GameFonts.FileFor(font));

    // A loaded font by file name; no fallback to another set when it is missing.
    private BitmapFont FontByName(string name)
    {
        if (fonts is null)
        {
            throw new InvalidOperationException("this SpriteBatch has no fonts");
        }

        return fonts.TryGetValue(name, out var f)
            ? f
            : throw new KeyNotFoundException($"font '{name}' is not loaded");
    }

    // dest in game pixels; src in png pixels. UVs = src / png size (top-left origin, unflipped). Images are untinted.
    private void AddQuad(string png, Rect dest, Rect src)
    {
        var image = textures.Image(png);
        var u0 = src.X / image.Width;
        var v0 = src.Y / image.Height;
        var u1 = (src.X + src.W) / image.Width;
        var v1 = (src.Y + src.H) / image.Height;

        AddQuad(
            TextureTable.YakName(png),
            dest,
            [new(u0, v0), new(u1, v0), new(u0, v1), new(u1, v1)],
            new Tint(1f, 1f, 1f, 1f));
    }

    // dest in game pixels; uvs in the corner order TL, TR, BL, BR; texture is the yak2d texture name.
    private void AddQuad(string texture, Rect dest, Vector2[] uvs, Tint tint)
    {
        _pending.Add(new SpriteQuad(
            texture,
            [
                CoordinateHelper.GameToScreen(dest.X, dest.Y),
                CoordinateHelper.GameToScreen(dest.X + dest.W, dest.Y),
                CoordinateHelper.GameToScreen(dest.X, dest.Y + dest.H),
                CoordinateHelper.GameToScreen(dest.X + dest.W, dest.Y + dest.H),
            ],
            uvs,
            tint,
            0f));
    }
}
