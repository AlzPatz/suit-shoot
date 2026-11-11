using System.Numerics;
using SuitShoot.Engine;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="WindowLayout"/> for the 300×510 game: the fit, the window→game mouse mapping and the default
/// whole-number size.
/// </summary>
public class WindowLayoutTests
{
    // Every expected value below is a whole number reached through exact float products of small integers; 1e-3 only
    // absorbs division rounding (none of these cases has any).
    private const float Tolerance = 1e-3f;

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.True(
            Math.Abs(expected.X - actual.X) <= Tolerance && Math.Abs(expected.Y - actual.Y) <= Tolerance,
            $"expected {expected}, got {actual}");
    }

    [Theory]
    [InlineData(300, 510, 0, 0, 300, 510, 1)]
    [InlineData(600, 1020, 0, 0, 600, 1020, 2)]
    [InlineData(900, 1530, 0, 0, 900, 1530, 3)]
    // scale = min(1920/300, 1080/510) = 2.1176…: W = round(635.29) = 635, X = (1920 − 635) / 2 = 642, N = 2.
    [InlineData(1920, 1080, 642, 0, 635, 1080, 2)]
    // scale = 1000/510 = 1.9607…: W = round(588.24) = 588, X = (1000 − 588) / 2 = 206, N = 1.
    [InlineData(1000, 1000, 206, 0, 588, 1000, 1)]
    // Width-bound: scale = 2, H = 1020, Y = (1200 − 1020) / 2 = 90.
    [InlineData(600, 1200, 0, 90, 600, 1020, 2)]
    public void Fit_GivesCentredViewport_AndWholePrescale(
        int windowW, int windowH, int x, int y, int w, int h, int n)
    {
        var layout = WindowLayout.Fit(windowW, windowH);

        Assert.Equal((x, y, w, h, n), (layout.X, layout.Y, layout.W, layout.H, layout.N));
        Assert.Equal((windowW, windowH), (layout.WindowWidth, layout.WindowHeight));
        Assert.Equal(300 * n, layout.IntermediateWidth);
        Assert.Equal(510 * n, layout.IntermediateHeight);
        // N = max(1, floor(min(w/300, h/510))).
        Assert.Equal(Math.Max(1, (int)Math.Floor(Math.Min(windowW / 300.0, windowH / 510.0))), layout.N);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(200, 300)]
    public void Fit_TinyOrZeroWindow_KeepsViewportAtLeastOnePixel_AndPrescaleOne(int windowW, int windowH)
    {
        var layout = WindowLayout.Fit(windowW, windowH);

        Assert.True(layout.W >= 1, $"W = {layout.W}");
        Assert.True(layout.H >= 1, $"H = {layout.H}");
        Assert.Equal(1, layout.N);
    }

    [Theory]
    [InlineData(300, 510)]
    [InlineData(600, 1020)]
    [InlineData(1920, 1080)]
    [InlineData(1000, 1000)]
    [InlineData(600, 1200)]
    public void WindowToGame_CornersAndCentre(int windowW, int windowH)
    {
        var l = WindowLayout.Fit(windowW, windowH);

        var (topLeft, topLeftInside) = l.WindowToGame(new Vector2(l.X, l.Y));
        AssertNear(Vector2.Zero, topLeft);
        Assert.True(topLeftInside);

        var (centre, centreInside) = l.WindowToGame(new Vector2(l.X + (l.W / 2f), l.Y + (l.H / 2f)));
        AssertNear(new Vector2(150f, 255f), centre);
        Assert.True(centreInside);

        Assert.False(l.WindowToGame(new Vector2(l.X + l.W, l.Y)).Inside);
        Assert.False(l.WindowToGame(new Vector2(l.X, l.Y + l.H)).Inside);
    }

    [Theory]
    // Left bar of a 1920x1080 window (the viewport starts at x 642).
    [InlineData(1920, 1080, 100f, 540f)]
    // Left bar of a 1000x1000 window (the viewport starts at x 206).
    [InlineData(1000, 1000, 50f, 500f)]
    // Top bar of a 600x1200 window (the viewport starts at y 90).
    [InlineData(600, 1200, 300f, 40f)]
    public void WindowToGame_PointInABar_IsNotInside(int windowW, int windowH, float px, float py)
    {
        Assert.False(WindowLayout.Fit(windowW, windowH).WindowToGame(new Vector2(px, py)).Inside);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(12f, 34f)]
    [InlineData(150f, 255f)]
    [InlineData(280f, 470f)]
    [InlineData(299f, 509f)]
    public void WindowToGame_At300x510_IsIdentity(float px, float py)
    {
        var (game, inside) = WindowLayout.Fit(300, 510).WindowToGame(new Vector2(px, py));

        Assert.Equal(new Vector2(px, py), game);
        Assert.True(inside);
    }

    [Theory]
    // 0.9 * (1080 - 64) = 914.4 high; width 914.4 * 300 / 510 = 537.88. Both floored.
    [InlineData(1920, 1080, 537, 914)]
    // 0.9 * (1440 - 64) = 1238.4 high; 728.47 wide.
    [InlineData(2560, 1440, 728, 1238)]
    // 4K: 0.9 * 2096 = 1886.4 high, no 2x cap any more.
    [InlineData(3840, 2160, 1109, 1886)]
    // Width-limited: a 600-wide area gives exactly 2x (600x1020) even though the height would allow more.
    [InlineData(600, 5000, 600, 1020)]
    // Too small for anything above 1x: the 300x510 minimum.
    [InlineData(0, 0, 300, 510)]
    [InlineData(299, 5000, 300, 510)]
    public void DefaultWindowSize_NinetyPercentOfUsableHeight_WidthFollowsAspect_AtLeastOne(
        int usableW, int usableH, int expectedW, int expectedH)
    {
        Assert.Equal((expectedW, expectedH), WindowLayout.DefaultWindowSize(usableW, usableH));
    }

    [Theory]
    // The operator's 2880x1800 panel at 166% (play-test 2026-11-11), usable 2880x1750: it opened at 600x1020.
    [InlineData(2880, 1750)]
    // A 1728x1048 usable area.
    [InlineData(1728, 1048)]
    public void DefaultWindowSize_HeightIsAtLeast85PercentOfUsableAfterTitleBar(int usableW, int usableH)
    {
        var (w, h) = WindowLayout.DefaultWindowSize(usableW, usableH);
        Assert.True(h >= 0.85 * (usableH - WindowLayout.TitleBarAllowance), $"height {h}");
        Assert.True(w <= usableW && h <= usableH, $"{w}x{h} exceeds {usableW}x{usableH}");
    }

    [Theory]
    // Wide-short: height-limited. 0.9 * (700 - 64) = 572.4 high, 336 wide.
    [InlineData(3840, 700, 336, 572)]
    // Tall-narrow: width-limited. 450 / 300 = 1.5x (exact in binary), 450x765.
    [InlineData(450, 3000, 450, 765)]
    public void DefaultWindowSize_NeverExceedsUsableArea(int usableW, int usableH, int expectedW, int expectedH)
    {
        var (w, h) = WindowLayout.DefaultWindowSize(usableW, usableH);
        Assert.Equal((expectedW, expectedH), (w, h));
        Assert.True(w <= usableW, $"width {w} > {usableW}");
        Assert.True(h + WindowLayout.TitleBarAllowance <= usableH, $"height {h} + title bar > {usableH}");
    }

    [Fact]
    public void DefaultScale_UsableOf300x510_IsOne()
    {
        Assert.Equal(1.0, WindowLayout.DefaultScale(300, 510));
        Assert.Equal((300, 510), WindowLayout.DefaultWindowSize(300, 510));
    }

    [Fact]
    public void DefaultScale_IsFractional()
    {
        // 0.9 * (1080 - 64) / 510 = 1.7929...
        Assert.Equal(0.9 * 1016 / 510, WindowLayout.DefaultScale(1920, 1080), 9);
    }

    [Theory]
    // X11 _NET_WORKAREA spanning a 3440-wide and a 3840-wide monitor; the window is on the 4K one.
    [InlineData(0, 0, 7280, 2160, 3440, 0, 3840, 2160, 3440, 0, 3840, 2160)]
    // A 32 px top panel on a single 4K monitor: the usable area is already inside the display.
    [InlineData(0, 32, 3840, 2128, 0, 0, 3840, 2160, 0, 32, 3840, 2128)]
    // No overlap at all: fall back to the display bounds.
    [InlineData(5000, 0, 1000, 1000, 0, 0, 1920, 1080, 0, 0, 1920, 1080)]
    // Touching edges only (empty intersection): the display bounds.
    [InlineData(1920, 0, 1000, 1080, 0, 0, 1920, 1080, 0, 0, 1920, 1080)]
    public void ClampToDisplay_IntersectsUsableWithDisplay_ElseDisplay(
        int ux, int uy, int uw, int uh, int dx, int dy, int dw, int dh, int ex, int ey, int ew, int eh)
    {
        Assert.Equal((ex, ey, ew, eh), WindowLayout.ClampToDisplay((ux, uy, uw, uh), (dx, dy, dw, dh)));
    }

    [Fact]
    public void DefaultScale_OfClampedUsable_WhyTheClampMatters()
    {
        // A usable area spanning a 1080p monitor and a taller one below it; the window is on the 1080p one.
        var clamped = WindowLayout.ClampToDisplay((0, 0, 1920, 2160), (0, 0, 1920, 1080));
        Assert.Equal((0, 0, 1920, 1080), clamped);
        var (_, h) = WindowLayout.DefaultWindowSize(clamped.W, clamped.H);
        Assert.Equal(914, h);
        Assert.True(h + WindowLayout.TitleBarAllowance <= 1080);

        // Unclamped, the union would give a 1886-high window on a 1080-high monitor.
        Assert.Equal(1886, WindowLayout.DefaultWindowSize(1920, 2160).H);
    }

    [Fact]
    public void TitleBarAllowance_Is64()
    {
        Assert.Equal(64, WindowLayout.TitleBarAllowance);
    }

    [Fact]
    public void MinWindowSize_Is300x510_TheGameAt1x()
    {
        Assert.Equal(300, WindowLayout.MinWindowWidth);
        Assert.Equal(510, WindowLayout.MinWindowHeight);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1920, 1080)]
    [InlineData(3840, 2160)]
    public void DefaultSize_NeverBelowMinimum(int usableW, int usableH)
    {
        var (w, h) = WindowLayout.DefaultWindowSize(usableW, usableH);
        Assert.True(w >= WindowLayout.MinWindowWidth);
        Assert.True(h >= WindowLayout.MinWindowHeight);
    }
}
