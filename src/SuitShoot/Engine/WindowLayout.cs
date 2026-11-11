using System.Numerics;

namespace SuitShoot.Engine;

/// <summary>
/// How the 300×510 game picture sits in a window of <paramref name="WindowWidth"/>×<paramref name="WindowHeight"/>
/// pixels: a centred 300:510 viewport at (<paramref name="X"/>, <paramref name="Y"/>) of
/// <paramref name="W"/>×<paramref name="H"/>, with black bars on the extra axis only; <paramref name="N"/>, the
/// whole-number fit (floor of the scale, at least 1); and <paramref name="TextScale"/> K, the scale the stage is
/// rendered at: the scene target is 300K×510K (<see cref="SceneWidth"/>×<see cref="SceneHeight"/>), text is drawn
/// from the matching <c>_x&lt;K&gt;</c> font set, and the scene is copied bilinear into the viewport.
/// Pure: ints and <see cref="Vector2"/> only.
/// </summary>
public sealed record WindowLayout(int WindowWidth, int WindowHeight, int X, int Y, int W, int H, int N, int TextScale)
{
    /// <summary>The largest <see cref="TextScale"/>: the largest K with a baked font set (<c>&lt;name&gt;_x6</c>).</summary>
    public const int MaxTextScale = 6;

    /// <summary>Height kept free for the window's title bar when picking the default size.</summary>
    public const int TitleBarAllowance = 64;

    /// <summary>
    /// The smallest window width a drag can reach, in SDL window units: the game's own 300 px width (1×), so a corner
    /// drag can't collapse the window to nothing.
    /// </summary>
    public const int MinWindowWidth = GameWidth;

    /// <summary>The smallest window height a drag can reach: the game's own 510 px height (1×).</summary>
    public const int MinWindowHeight = GameHeight;

    private const int GameWidth = (int)CoordinateHelper.Width;
    private const int GameHeight = (int)CoordinateHelper.Height;

    /// <summary>Width of the scene target the stage is drawn into: 300 × <see cref="TextScale"/>.</summary>
    public int SceneWidth => GameWidth * TextScale;

    /// <summary>Height of the scene target the stage is drawn into: 510 × <see cref="TextScale"/>.</summary>
    public int SceneHeight => GameHeight * TextScale;

    /// <summary>
    /// The 300:510 fit of the game into a window; sizes below 1 are treated as 1. <see cref="TextScale"/> is the
    /// viewport's scale rounded up, clamp(ceil(min(W/300, H/510) − 0.001), 1, <see cref="MaxTextScale"/>): the 0.001
    /// keeps an exact whole fit (e.g. 900×1530) at that whole number.
    /// </summary>
    public static WindowLayout Fit(int windowW, int windowH)
    {
        windowW = Math.Max(1, windowW);
        windowH = Math.Max(1, windowH);
        var scale = Math.Min(windowW / (double)GameWidth, windowH / (double)GameHeight);
        var w = Math.Max(1, (int)Math.Round(GameWidth * scale, MidpointRounding.AwayFromZero));
        var h = Math.Max(1, (int)Math.Round(GameHeight * scale, MidpointRounding.AwayFromZero));
        var n = Math.Max(1, (int)Math.Floor(scale));
        var k = Math.Clamp(
            (int)Math.Ceiling(Math.Min(w / (double)GameWidth, h / (double)GameHeight) - 0.001), 1, MaxTextScale);
        return new WindowLayout(windowW, windowH, (windowW - w) / 2, (windowH - h) / 2, w, h, n, k);
    }

    /// <summary>
    /// A window pixel (top-left origin) to a game pixel (300×510, top-left origin). <c>Inside</c> is false in the bars
    /// and anywhere outside the viewport.
    /// </summary>
    public (Vector2 Game, bool Inside) WindowToGame(Vector2 windowPx)
    {
        var game = new Vector2(
            (windowPx.X - X) * CoordinateHelper.Width / W,
            (windowPx.Y - Y) * CoordinateHelper.Height / H);
        var inside = game.X >= 0f && game.X < CoordinateHelper.Width && game.Y >= 0f && game.Y < CoordinateHelper.Height;
        return (game, inside);
    }

    /// <summary>
    /// The default window scale: the largest whole multiple of 300×510 that fits a monitor's usable area, with
    /// <see cref="TitleBarAllowance"/> taken off the usable height; at least 1. No upper cap (as the runny and yappy
    /// ports).
    /// </summary>
    public static int DefaultScale(int usableW, int usableH) =>
        Math.Max(1, (int)Math.Floor(Math.Min(
            usableW / (double)GameWidth,
            (usableH - TitleBarAllowance) / (double)GameHeight)));

    /// <summary>
    /// The default window size in SDL window units: 300×510 times <see cref="DefaultScale"/>, so at least
    /// <see cref="MinWindowWidth"/>×<see cref="MinWindowHeight"/>.
    /// </summary>
    public static (int W, int H) DefaultWindowSize(int usableW, int usableH)
    {
        var s = DefaultScale(usableW, usableH);
        return (GameWidth * s, GameHeight * s);
    }

    /// <summary>
    /// The intersection of a display's usable area with its full bounds (both X, Y, W, H), or the display bounds when
    /// they don't intersect. Under X11 the usable area is the _NET_WORKAREA, which can span every monitor.
    /// </summary>
    public static (int X, int Y, int W, int H) ClampToDisplay(
        (int X, int Y, int W, int H) usable, (int X, int Y, int W, int H) display)
    {
        var left = Math.Max(usable.X, display.X);
        var top = Math.Max(usable.Y, display.Y);
        var right = Math.Min((long)usable.X + usable.W, (long)display.X + display.W);
        var bottom = Math.Min((long)usable.Y + usable.H, (long)display.Y + display.H);
        if (right <= left || bottom <= top)
        {
            return display;
        }

        return (left, top, (int)(right - left), (int)(bottom - top));
    }
}
