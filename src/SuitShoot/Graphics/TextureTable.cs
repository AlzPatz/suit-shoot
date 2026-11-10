using System.Text.Json;

namespace SuitShoot.Graphics;

/// <summary>One <c>images[]</c> entry of <c>assets/manifest.json</c>: a png, its size and its frame layout.</summary>
public sealed record ManifestImage(string Png, int Width, int Height, int FrameWidth, int FrameHeight, int Frames);

/// <summary>
/// Where a 2009 bitmap lives: the png (path relative to <c>assets/</c>, e.g. <c>images/Suits_4x19x22.png</c>), its
/// frame index and its pixel rect inside the png.
/// </summary>
public sealed record TextureRegion(string Png, int Frame, int X, int Y, int W, int H);

/// <summary>
/// The texture table, read at runtime from <c>assets/manifest.json</c> (art asset suit-shoot-2009-art-music v3; no
/// hard-coded entries). <c>resources{}</c> maps each 2009 resource name (<c>PatsPokerPal.Bitmaps.Hearts.bmp</c>, the
/// string frmSuitShoot.cs:984-1053 loads) to a region of a png. <c>images[]</c> entries marked <c>"extra": true</c>
/// (the <c>*_opaque.png</c> files, decision O4) are ignored. Strips are horizontal: frame i at x = i·frameWidth, y = 0.
/// </summary>
public sealed class TextureTable
{
    private const string PngExtension = ".png";

    private readonly Dictionary<string, TextureRegion> _resources;
    private readonly Dictionary<string, ManifestImage> _imagesByName;

    private TextureTable(List<ManifestImage> images, Dictionary<string, TextureRegion> resources)
    {
        Images = images;
        _resources = resources;
        _imagesByName = new Dictionary<string, ManifestImage>(StringComparer.Ordinal);
        foreach (var image in images)
        {
            _imagesByName[image.Png] = image;
            _imagesByName[YakName(image.Png)] = image;
        }
    }

    /// <summary>The non-extra <c>images[]</c> entries, in manifest order.</summary>
    public IReadOnlyList<ManifestImage> Images { get; }

    /// <summary>The keys of <c>resources{}</c>.</summary>
    public IReadOnlyCollection<string> ResourceNames => _resources.Keys;

    public static TextureTable Load(string manifestPath) => Parse(File.ReadAllText(manifestPath));

    public static TextureTable Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var images = new List<ManifestImage>();
        foreach (var e in root.GetProperty("images").EnumerateArray())
        {
            if (e.TryGetProperty("extra", out var extra) && extra.ValueKind == JsonValueKind.True)
            {
                continue;
            }

            images.Add(new ManifestImage(
                e.GetProperty("png").GetString()!,
                e.GetProperty("width").GetInt32(),
                e.GetProperty("height").GetInt32(),
                e.GetProperty("frameWidth").GetInt32(),
                e.GetProperty("frameHeight").GetInt32(),
                e.GetProperty("frames").GetInt32()));
        }

        var resources = new Dictionary<string, TextureRegion>(StringComparer.Ordinal);
        foreach (var p in root.GetProperty("resources").EnumerateObject())
        {
            // Each value is an array of regions; the first one is the bitmap the code loads.
            var r = p.Value.ValueKind == JsonValueKind.Array ? p.Value[0] : p.Value;
            resources[p.Name] = new TextureRegion(
                r.GetProperty("png").GetString()!,
                r.GetProperty("frame").GetInt32(),
                r.GetProperty("x").GetInt32(),
                r.GetProperty("y").GetInt32(),
                r.GetProperty("w").GetInt32(),
                r.GetProperty("h").GetInt32());
        }

        return new TextureTable(images, resources);
    }

    /// <summary>
    /// By resource name, else by png path (<c>images/TopBar.png</c>) or png base name (<c>TopBar</c>), which gives the
    /// whole image as frame 0. Unknown names and extra images throw <see cref="KeyNotFoundException"/>.
    /// </summary>
    public TextureRegion Resolve(string name) =>
        TryResolve(name, out var region) ? region : throw new KeyNotFoundException($"no texture '{name}' in the manifest");

    public bool TryResolve(string name, out TextureRegion region)
    {
        if (_resources.TryGetValue(name, out var r))
        {
            region = r;
            return true;
        }

        if (_imagesByName.TryGetValue(name, out var image))
        {
            region = new TextureRegion(image.Png, 0, 0, 0, image.Width, image.Height);
            return true;
        }

        region = null!;
        return false;
    }

    /// <summary>A non-extra image by png path or base name.</summary>
    public ManifestImage Image(string png) =>
        _imagesByName.TryGetValue(png, out var image) ? image : throw new KeyNotFoundException($"no image '{png}' in the manifest");

    /// <summary>
    /// The name yak2d loads a png by: the file name without folder or <c>.png</c>; yak2d reads
    /// <c>&lt;TextureFolderRootName&gt;/&lt;name&gt;.png</c>.
    /// </summary>
    public static string YakName(string png)
    {
        var file = png[(png.LastIndexOf('/') + 1)..];
        return file.EndsWith(PngExtension, StringComparison.Ordinal) ? file[..^PngExtension.Length] : file;
    }

    /// <summary>A manifest png path under the output folder: <c>assets/&lt;png&gt;</c>.</summary>
    public static string PathUnderOutput(string png) => "assets/" + png;
}
