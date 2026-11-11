using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace SuitShoot.Graphics;

/// <summary>
/// One BMFont character. Pixel values are as in the .fnt file; UVs are pixel / <paramref name="PageSide"/> (the
/// file's <c>common scaleW</c>), top-left origin (yak2d is top-left, so nothing is flipped). The fonts asset's
/// index.md "Format": <c>yoffset</c> is measured from the line top.
/// </summary>
public sealed record Glyph(
    int Id,
    int X,
    int Y,
    int Width,
    int Height,
    int XOffset,
    int YOffset,
    int XAdvance,
    int Page,
    float PageSide = BitmapFont.PageSize)
{
    public float U0 => X / PageSide;
    public float V0 => Y / PageSide;
    public float U1 => (X + Width) / PageSide;
    public float V1 => (Y + Height) / PageSide;
}

/// <summary>
/// A text BMFont, one of the 2009 GDI+ fonts (frmSuitShoot.cs:184-198) baked by the fonts asset (suit-shoot-fonts).
/// </summary>
public sealed class BitmapFont
{
    /// <summary>
    /// The page side of the game-size sets (index.md "Format": <c>common scaleW=scaleH=256</c>), and the default when a
    /// file has no <c>scaleW</c>. The window-resolution sets <c>&lt;name&gt;_x&lt;K&gt;</c> have 256–1024 px pages, so
    /// <see cref="Parse"/> reads <c>scaleW</c> per file into <see cref="PageSide"/>.
    /// </summary>
    public const float PageSize = 256f;

    /// <summary>Code point of the glyph drawn for characters the font lacks (index.md "Fallback": '#', id 35).</summary>
    public const int FallbackId = '#';

    private readonly Dictionary<int, Glyph> _glyphs;

    private BitmapFont(string name, float size, Dictionary<int, Glyph> glyphs)
    {
        Name = name;
        Size = size;
        _glyphs = glyphs;
        if (!glyphs.TryGetValue(FallbackId, out var fallback))
        {
            throw new FormatException($"font {name} has no '#' glyph for the missing-glyph fallback");
        }

        Fallback = fallback;
    }

    /// <summary>The file name without extension, e.g. "xirod7"; also the prefix of its page texture names.</summary>
    public string Name { get; }

    /// <summary>The px size the font was baked at (its <c>info size=</c>), so text draws at scale 1.</summary>
    public float Size { get; }

    /// <summary>Glyphs keyed by integer code point.</summary>
    public IReadOnlyDictionary<int, Glyph> Glyphs => _glyphs;

    /// <summary>The '#' glyph (id 35), drawn and measured in place of a missing glyph.</summary>
    public Glyph Fallback { get; }

    /// <summary>Number of page textures: the "page id=" lines before "chars count=".</summary>
    public int PageCount { get; private init; }

    /// <summary>The page's width and height in pixels: the file's <c>common scaleW</c> (pages are square).</summary>
    public float PageSide { get; private init; } = PageSize;

    public bool TryGetGlyph(char c, [MaybeNullWhen(false)] out Glyph glyph) => _glyphs.TryGetValue(c, out glyph);

    /// <summary>
    /// Texture name of a page: "&lt;font&gt;_&lt;page&gt;" (index.md: the page of <c>&lt;name&gt;.fnt</c> is
    /// <c>fonts/&lt;name&gt;_0.png</c>).
    /// </summary>
    public string PageTextureName(int page) => Name + "_" + page.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Width of <paramref name="text"/> in pixels: the plain sum of <c>xadvance</c>, a missing glyph counting the
    /// <see cref="Fallback"/>'s. No GDI+ pad (index.md "MeasureString offset"): 2009 centred text with
    /// <c>Graphics.MeasureString</c> (e.g. frmSuitShoot.cs:5962), which pads about 1/6 em on each side, so centred
    /// text may sit 1–3 px off 2009.
    /// </summary>
    public int MeasureString(string text)
    {
        var width = 0;
        foreach (var c in text)
        {
            width += TryGetGlyph(c, out var glyph) ? glyph.XAdvance : Fallback.XAdvance;
        }

        return width;
    }

    /// <summary>
    /// Parses BMFont text (index.md "Format"): everything up to the line containing "chars count=" is ignored (except
    /// that "page " lines are counted and the "common " line's <c>scaleW</c> is the page side, 256 if absent), then
    /// each "char " line is split on spaces and the id, x, y, width, height,
    /// xoffset, yoffset, xadvance and page tokens are read. Tolerates CRLF and runs of spaces; lineHeight, base and
    /// kerning lines are ignored (the asset's files have no kerning). Glyphs are keyed by integer code point.
    /// </summary>
    public static BitmapFont Parse(string name, float size, string text)
    {
        var glyphs = new Dictionary<int, Glyph>();
        var inChars = false;
        var pages = 0;
        var side = PageSize;

        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (!inChars)
            {
                const string ScaleW = "scaleW=";
                var sw = line.IndexOf(ScaleW, StringComparison.Ordinal);
                if (line.StartsWith("common ", StringComparison.Ordinal) && sw >= 0)
                {
                    var value = line.Substring(sw + ScaleW.Length).Split(' ', 2)[0];
                    side = int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
                }

                if (line.StartsWith("page ", StringComparison.Ordinal))
                {
                    pages++;
                }

                if (line.Contains("chars count=", StringComparison.Ordinal))
                {
                    inChars = true;
                }

                continue;
            }

            if (!line.StartsWith("char ", StringComparison.Ordinal))
            {
                continue;
            }

            var fields = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var token in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var eq = token.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                if (int.TryParse(token.AsSpan(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                {
                    fields[token.Substring(0, eq)] = value;
                }
            }

            int Get(string key) => fields.TryGetValue(key, out var v)
                ? v
                : throw new FormatException($"font {name}: char line without {key}=: {line}");

            var glyph = new Glyph(
                Get("id"),
                Get("x"),
                Get("y"),
                Get("width"),
                Get("height"),
                Get("xoffset"),
                Get("yoffset"),
                Get("xadvance"),
                Get("page"),
                side);
            glyphs[glyph.Id] = glyph;
        }

        return new BitmapFont(name, size, glyphs) { PageCount = pages, PageSide = side };
    }

    /// <summary>Reads and parses a .fnt file (see <see cref="Parse"/>).</summary>
    public static BitmapFont Load(string name, float size, string path) => Parse(name, size, File.ReadAllText(path));
}
