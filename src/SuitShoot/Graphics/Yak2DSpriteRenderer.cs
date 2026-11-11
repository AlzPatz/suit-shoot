using Yak2D;

namespace SuitShoot.Graphics;

/// <summary>
/// The thin yak2d bridge: loads every non-extra <see cref="TextureTable"/> png and submits flushed
/// <see cref="DrawItem"/>s as draw requests. The only file in Graphics/ that references yak2d.
/// </summary>
public sealed class Yak2DSpriteRenderer
{
    // Two triangles per quad over the corner order TL, TR, BL, BR.
    private static readonly int[] QuadIndices = [0, 1, 2, 2, 1, 3];
    private static readonly Colour White = new(1f, 1f, 1f, 1f);

    private readonly Dictionary<string, ITexture> _textures = new(StringComparer.Ordinal);

    /// <summary>
    /// Loads every <see cref="TextureTable.Images"/> png. Its IHDR size is checked against the manifest first. Every
    /// texture is <b>point</b> sampled with no mipmaps (pixel art drawn 1:1; the art asset's index.md), and drawn with
    /// wrap <see cref="TextureCoordinateMode.None"/>. Names are relative to yak2d's TextureFolderRootName, which
    /// Program.cs resolves against the output folder.
    /// </summary>
    public void LoadTextures(ISurfaces surfaces, TextureTable table)
    {
        foreach (var image in table.Images)
        {
            var pngPath = Path.Combine(
                AppContext.BaseDirectory,
                TextureTable.PathUnderOutput(image.Png).Replace('/', Path.DirectorySeparatorChar));
            var (width, height) = PngHeader.ReadSize(pngPath);
            if (width != image.Width || height != image.Height)
            {
                throw new InvalidDataException(
                    $"{image.Png} is {width}x{height}, the manifest says {image.Width}x{image.Height}");
            }

            var name = TextureTable.YakName(image.Png);
            _textures[name] = surfaces.LoadTexture(name, AssetSourceEnum.File, ImageFormat.PNG, SamplerType.Point, false);
        }
    }

    /// <summary>
    /// Loads each font's page png as texture "fonts/&lt;name&gt;_0" (<see cref="GameFonts.PageYakName"/>; the csproj
    /// links the pages to assets/images/fonts/), after checking its IHDR is square with the side its .fnt declares
    /// (<see cref="BitmapFont.PageSide"/>, <c>common scaleW</c>: 256 for the game-size sets, 256–1024 for the
    /// <c>_x&lt;K&gt;</c> window-resolution sets). Every page is <b>point</b> sampled with no mipmaps: the fonts
    /// asset's index.md "Point sampling" rule, not the playbook's POT → linear + mips rule, which would blur 7–11 px
    /// text; the window-resolution sets are drawn at one texel per scene pixel, where point and linear agree.
    /// </summary>
    public void LoadFontPages(ISurfaces surfaces, IReadOnlyDictionary<string, BitmapFont> fonts)
    {
        foreach (var font in fonts.Values)
        {
            var pngPath = Path.Combine(
                AppContext.BaseDirectory,
                GameFonts.PageRelativePath(font.Name).Replace('/', Path.DirectorySeparatorChar));
            var (width, height) = PngHeader.ReadSize(pngPath);
            if (width != (int)font.PageSide || height != (int)font.PageSide)
            {
                throw new InvalidDataException(
                    $"{font.PageTextureName(0)}.png is {width}x{height}, its .fnt says {font.PageSide}x{font.PageSide}");
            }

            var name = GameFonts.PageYakName(font);
            _textures[name] = surfaces.LoadTexture(name, AssetSourceEnum.File, ImageFormat.PNG, SamplerType.Point, false);
        }
    }

    /// <summary>Submits the items of one <see cref="SpriteBatch.Flush"/> to the draw stage, all on layer 0.</summary>
    public void Submit(IDrawing drawing, IDrawStage stage, IReadOnlyList<DrawItem> items)
    {
        foreach (var item in items)
        {
            switch (item)
            {
                case SpriteQuad quad:
                    SubmitQuad(drawing, stage, quad);
                    break;
                case ColouredShape shape:
                    SubmitShape(drawing, stage, shape);
                    break;
            }
        }
    }

    private void SubmitQuad(IDrawing drawing, IDrawStage stage, SpriteQuad quad)
    {
        if (!_textures.TryGetValue(quad.Texture, out var texture))
        {
            throw new InvalidOperationException($"texture '{quad.Texture}' is not loaded");
        }

        var vertices = new Vertex2D[4];
        for (var i = 0; i < 4; i++)
        {
            vertices[i] = new Vertex2D
            {
                Position = quad.Positions[i],
                TexCoord0 = quad.TexCoords[i],
                TexCoord1 = quad.TexCoords[i],
                TexWeighting = 1f,
                Colour = White,
            };
        }

        // Straight alpha: the tint goes through unchanged.
        var request = new DrawRequest
        {
            CoordinateSpace = CoordinateSpace.Screen,
            FillType = FillType.Textured,
            Vertices = vertices,
            Indices = QuadIndices,
            Colour = new Colour(quad.Tint.R, quad.Tint.G, quad.Tint.B, quad.Tint.A),
            Texture0 = texture,
            TextureWrap0 = TextureCoordinateMode.None,
            Depth = quad.Depth,
            Layer = 0,
        };

        drawing.Draw(stage, ref request, false);
    }

    private static void SubmitShape(IDrawing drawing, IDrawStage stage, ColouredShape shape)
    {
        var vertices = new Vertex2D[shape.Positions.Length];
        for (var i = 0; i < vertices.Length; i++)
        {
            var c = shape.Colours[i];
            vertices[i] = new Vertex2D
            {
                Position = shape.Positions[i],
                TexWeighting = 1f,
                Colour = new Colour(c.R, c.G, c.B, c.A),
            };
        }

        var request = new DrawRequest
        {
            CoordinateSpace = CoordinateSpace.Screen,
            FillType = FillType.Coloured,
            Vertices = vertices,
            Indices = shape.Indices,
            Colour = White,
            Depth = shape.Depth,
            Layer = 0,
        };

        drawing.Draw(stage, ref request, false);
    }
}
