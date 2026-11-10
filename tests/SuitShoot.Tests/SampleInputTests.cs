using System.Numerics;
using SuitShoot.Engine;

namespace SuitShoot.Tests;

/// <summary><see cref="SuitShootApp.SampleInput"/>: yak2d's mouse members to a <see cref="FrameInput"/>, over <see cref="FakeInput"/>.</summary>
public class SampleInputTests
{
    // A 300x510 window: the letterbox mapping is the identity.
    private static readonly WindowLayout Identity = WindowLayout.Fit(300, 510);

    private static bool[] Buttons(FrameInput f) =>
        [f.LeftPressed, f.LeftReleased, f.LeftHeld, f.RightPressed, f.RightReleased, f.RightHeld];

    [Fact]
    public void NothingPressed_AllButtonsFalse_PositionAndOverWindowPassThrough()
    {
        var (input, fake) = FakeInput.Create();
        fake.Position = new Vector2(12f, 34f);
        fake.OverWindow = true;

        var f = SuitShootApp.SampleInput(input, Identity);

        Assert.All(Buttons(f), b => Assert.False(b));
        Assert.Equal(new Vector2(12f, 34f), f.MousePosition);
        Assert.True(f.MouseOverWindow);

        fake.OverWindow = false;
        Assert.False(SuitShootApp.SampleInput(input, Identity).MouseOverWindow);
    }

    [Fact]
    public void LeftPress_Held_Release_MapToLeftFields()
    {
        var (input, fake) = FakeInput.Create();

        fake.ClearButtons();
        fake.LeftPressed = true;
        Assert.Equal(new[] { true, false, false, false, false, false }, Buttons(SuitShootApp.SampleInput(input, Identity)));

        fake.ClearButtons();
        fake.LeftHeld = true;
        Assert.Equal(new[] { false, false, true, false, false, false }, Buttons(SuitShootApp.SampleInput(input, Identity)));

        fake.ClearButtons();
        fake.LeftReleased = true;
        Assert.Equal(new[] { false, true, false, false, false, false }, Buttons(SuitShootApp.SampleInput(input, Identity)));
    }

    [Fact]
    public void RightPress_Held_Release_MapToRightFields()
    {
        var (input, fake) = FakeInput.Create();

        fake.ClearButtons();
        fake.RightPressed = true;
        Assert.Equal(new[] { false, false, false, true, false, false }, Buttons(SuitShootApp.SampleInput(input, Identity)));

        fake.ClearButtons();
        fake.RightHeld = true;
        Assert.Equal(new[] { false, false, false, false, false, true }, Buttons(SuitShootApp.SampleInput(input, Identity)));

        fake.ClearButtons();
        fake.RightReleased = true;
        Assert.Equal(new[] { false, false, false, false, true, false }, Buttons(SuitShootApp.SampleInput(input, Identity)));
    }

    /// <summary>
    /// A 1920×1080 window: the viewport is x 642..1277 (635×1080, N = 2). The window centre (960, 540) maps to the
    /// game centre (150, 255); (100, 540) is in the left black bar, so "not over the window".
    /// </summary>
    [Fact]
    public void ScaledLayout_MapsMouseThroughLetterbox_BarIsNotOverWindow_ButtonsPassThrough()
    {
        var layout = WindowLayout.Fit(1920, 1080);
        var (input, fake) = FakeInput.Create();
        fake.OverWindow = true;
        fake.LeftPressed = true;
        fake.RightHeld = true;
        var expectedButtons = new[] { true, false, false, false, false, true };

        fake.Position = new Vector2(960f, 540f);
        var inside = SuitShootApp.SampleInput(input, layout);
        // 960 − 642 = 318 of a 635 px viewport: 318·300/635 = 150.236…, not exactly 150, because 635 is a rounded
        // width. 0.5 game px covers that rounding (at most half a window pixel, ×300/635 < 0.25 game px).
        Assert.InRange(inside.MousePosition.X, 149.5f, 150.5f);
        Assert.InRange(inside.MousePosition.Y, 254.5f, 255.5f);
        Assert.True(inside.MouseOverWindow);
        Assert.Equal(expectedButtons, Buttons(inside));

        fake.Position = new Vector2(100f, 540f);
        var bar = SuitShootApp.SampleInput(input, layout);
        Assert.False(bar.MouseOverWindow);
        Assert.Equal(expectedButtons, Buttons(bar));
    }
}
