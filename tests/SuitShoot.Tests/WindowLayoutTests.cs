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
    // 600x1020 plus the 64 px title allowance fits exactly: 2x.
    [InlineData(600, 1084, 2)]
    // One pixel short in height: 1x.
    [InlineData(600, 1083, 1)]
    // One pixel short in width: 1x.
    [InlineData(599, 5000, 1)]
    // A 1080p monitor: 1016 / 510 < 2, so 1x.
    [InlineData(1920, 1080, 1)]
    // A 1440p monitor: 2x.
    [InlineData(2560, 1440, 2)]
    // A 4K monitor would fit 4x; the default is capped at 2x.
    [InlineData(3840, 2160, 2)]
    [InlineData(0, 0, 1)]
    [InlineData(299, 5000, 1)]
    public void DefaultScale_TwoWhenItFits_ElseLargestThatFits_AtLeastOne(int usableW, int usableH, int expected)
    {
        Assert.Equal(expected, WindowLayout.DefaultScale(usableW, usableH));
    }

    [Fact]
    public void DefaultScaleCap_IsTwo()
    {
        Assert.Equal(2, WindowLayout.DefaultScaleCap);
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
        Assert.Equal(1, WindowLayout.DefaultScale(clamped.W, clamped.H));

        // Unclamped, the union would give 2x: a 1020-high window plus its title bar on a 1080-high monitor.
        Assert.Equal(2, WindowLayout.DefaultScale(1920, 2160));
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
        var n = WindowLayout.DefaultScale(usableW, usableH);
        Assert.True(300 * n >= WindowLayout.MinWindowWidth);
        Assert.True(510 * n >= WindowLayout.MinWindowHeight);
    }
}
