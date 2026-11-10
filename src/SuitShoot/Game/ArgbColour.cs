namespace SuitShoot.Game;

/// <summary>
/// A GDI+ <c>Color</c> as the 2009 code builds it with <c>Color.FromArgb</c>: straight alpha, 0..255 per channel. The
/// game-side twin of the drawing layer's Argb (same shape, so the drawing stage converts it field for field); game code
/// cannot reference the drawing namespace.
/// </summary>
public readonly record struct ArgbColour(byte A, byte R, byte G, byte B)
{
    /// <summary><c>Color.FromArgb(a, r, g, b)</c>.</summary>
    public static ArgbColour FromArgb(int a, int r, int g, int b) => new((byte)a, (byte)r, (byte)g, (byte)b);

    /// <summary><c>Color.FromArgb(r, g, b)</c>: fully opaque.</summary>
    public static ArgbColour FromArgb(int r, int g, int b) => FromArgb(255, r, g, b);

    // The GDI+ named colours used by the effects and messages (brushes frmSuitShoot.cs:234-240, Pens.WhiteSmoke :5179).
    // The values are the standard KnownColor values; they are not written in the 2009 files.

    /// <summary><c>Color.WhiteSmoke</c> (245, 245, 245).</summary>
    public static readonly ArgbColour WhiteSmoke = FromArgb(245, 245, 245);

    /// <summary><c>Color.Yellow</c> (255, 255, 0).</summary>
    public static readonly ArgbColour Yellow = FromArgb(255, 255, 0);

    /// <summary><c>Color.Red</c> (255, 0, 0).</summary>
    public static readonly ArgbColour Red = FromArgb(255, 0, 0);

    /// <summary><c>Color.Cyan</c> (0, 255, 255).</summary>
    public static readonly ArgbColour Cyan = FromArgb(0, 255, 255);
}
