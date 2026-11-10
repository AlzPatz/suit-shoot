namespace SuitShoot.Graphics;

/// <summary>
/// A GDI+ <c>Color</c> as the 2009 code builds it with <c>Color.FromArgb</c>: straight (not premultiplied) alpha,
/// 0..255 per channel. Ported lines read the same, e.g. <c>Argb.FromArgb(60, 0, 255, 0)</c>.
/// </summary>
public readonly record struct Argb(byte A, byte R, byte G, byte B)
{
    /// <summary><c>Color.FromArgb(a, r, g, b)</c>.</summary>
    public static Argb FromArgb(int a, int r, int g, int b) => new((byte)a, (byte)r, (byte)g, (byte)b);

    /// <summary><c>Color.FromArgb(r, g, b)</c>: fully opaque.</summary>
    public static Argb FromArgb(int r, int g, int b) => FromArgb(255, r, g, b);

    /// <summary>
    /// The 0..1 tint handed to yak2d: each channel / 255, straight alpha, with no premultiply or un-premultiply
    /// (GDI+ brushes were straight alpha).
    /// </summary>
    public Tint ToTint() => new(R / 255f, G / 255f, B / 255f, A / 255f);
}

/// <summary>A GDI+ <c>Rectangle</c>/<c>RectangleF</c>: top-left (X, Y) and size (W, H) in 300×510 game pixels.</summary>
public readonly record struct Rect(float X, float Y, float W, float H);

/// <summary>Straight-alpha colour handed to yak2d, 0..1 per channel.</summary>
public readonly record struct Tint(float R, float G, float B, float A);
