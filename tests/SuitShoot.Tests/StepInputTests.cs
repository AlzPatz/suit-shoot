using System.Numerics;
using SuitShoot.Engine;
using SuitShoot.Tools;

namespace SuitShoot.Tests;

public class StepInputTests
{
    private static FrameInput Released(bool left = true) =>
        new(false, left, false, false, false, false, new Vector2(10f, 20f));

    private static readonly FrameInput Nothing = new(false, false, false, false, false, false, new Vector2(10f, 20f));

    [Fact]
    public void ReleaseInZeroStepFrame_SeenByNextStepOnce()
    {
        var input = new StepInput([]);

        input.Frame(Released());      // frame with no step
        input.Frame(Nothing);         // next frame, release not repeated

        Assert.True(input.Consume(1).LeftReleased);
        Assert.False(input.Consume(2).LeftReleased);
    }

    [Fact]
    public void ReleaseInTwoStepFrame_OnlyFirstStepSeesIt()
    {
        var input = new StepInput([]);

        input.Frame(Released());

        Assert.True(input.Consume(1).LeftReleased);
        Assert.False(input.Consume(2).LeftReleased);
    }

    [Fact]
    public void NoRelease_NoEvent()
    {
        var input = new StepInput([]);
        for (var tick = 1; tick <= 10; tick++)
        {
            input.Frame(Nothing);
            var s = input.Consume(tick);
            Assert.False(s.LeftReleased);
            Assert.False(s.RightReleased);
            Assert.False(s.LeftPressed);
            Assert.False(s.RightPressed);
        }
    }

    [Fact]
    public void AllEdges_AreLatchedAndCleared()
    {
        var input = new StepInput([]);
        input.Frame(new FrameInput(true, false, false, false, false, false, Vector2.Zero));
        input.Frame(new FrameInput(false, false, false, true, true, false, Vector2.Zero));

        var s = input.Consume(1);
        Assert.True(s.LeftPressed);
        Assert.False(s.LeftReleased);
        Assert.True(s.RightPressed);
        Assert.True(s.RightReleased);

        var next = input.Consume(2);
        Assert.False(next.LeftPressed || next.RightPressed || next.RightReleased);
    }

    [Fact]
    public void HeldAndPosition_PersistAcrossConsume()
    {
        var input = new StepInput([]);
        input.Frame(new FrameInput(false, false, true, false, false, true, new Vector2(100f, 50f)));

        var first = input.Consume(1);
        var second = input.Consume(2);

        Assert.True(second.LeftHeld);
        Assert.True(second.RightHeld);
        Assert.Equal(new Vector2(100f, 50f), first.MousePosition);
        Assert.Equal(new Vector2(100f, 50f), second.MousePosition);

        input.Frame(new FrameInput(false, false, false, false, false, false, new Vector2(7f, 8f)));
        var third = input.Consume(3);
        Assert.False(third.LeftHeld);
        Assert.Equal(new Vector2(7f, 8f), third.MousePosition);
    }

    [Fact]
    public void MouseOverWindow_LatchedFromFrame_PersistsAcrossConsume()
    {
        var input = new StepInput([]);
        Assert.False(input.Consume(1).MouseOverWindow);

        input.Frame(Nothing with { MouseOverWindow = true });
        Assert.True(input.Consume(2).MouseOverWindow);
        Assert.True(input.Consume(3).MouseOverWindow);

        input.Frame(Nothing);
        Assert.False(input.Consume(4).MouseOverWindow);

        // The seven-argument form defaults to not over the window.
        Assert.False(new FrameInput(false, false, false, false, false, false, Vector2.Zero).MouseOverWindow);
        Assert.False(new StepInputState(false, false, false, false, false, false, Vector2.Zero).MouseOverWindow);
    }

    // Space went down and up within one frame: the press edge without the held flag.
    private static readonly KeyboardFrame SpaceTap = new KeyboardFrame() with { SpacePressed = true };

    [Fact]
    public void SpacePressInZeroStepFrame_SeenByNextStep_ThenOnlyIfHeld()
    {
        var input = new StepInput([]);

        input.Frame(Nothing with { Keys = SpaceTap }); // a frame that runs no step: pressed and released within it
        input.Frame(Nothing);                          // next frame, the key is no longer down

        Assert.True(input.Consume(1).Keys.Space);
        Assert.False(input.Consume(2).Keys.Space);

        // Held: every step sees it while it is held.
        input.Frame(Nothing with { Keys = new KeyboardFrame() with { SpaceHeld = true } });
        Assert.True(input.Consume(3).Keys.Space);
        Assert.True(input.Consume(4).Keys.Space);
        input.Frame(Nothing);
        Assert.False(input.Consume(5).Keys.Space);
    }

    [Fact]
    public void EveryKeyEdge_IsLatchedAndCleared()
    {
        var input = new StepInput([]);
        input.Frame(Nothing with { Keys = new KeyboardFrame(true, false, true, false, true, false, true, false, true, false, true) });
        input.Frame(Nothing);

        // The Up edge is also reported on its own for the menu (frmSuitShoot.cs:6246), and any edge sets AnyPressed (:6238).
        Assert.Equal(new KeyboardState(true, true, true, true, true, true, UpPressed: true, AnyPressed: true), input.Consume(1).Keys);
        Assert.Equal(default(KeyboardState), input.Consume(2).Keys);
    }

    [Fact]
    public void MenuEdges_DownEnterAny_LiveForExactlyOneStep_AndAnyKeyEdgeSetsAnyPressed()
    {
        var input = new StepInput([]);

        // Down (frmSuitShoot.cs:6273) in a frame that runs no step, Enter (:6300) in the next: both seen by one step.
        input.Frame(Nothing with { Keys = new KeyboardFrame() with { DownPressed = true } });
        input.Frame(Nothing with { Keys = new KeyboardFrame() with { EnterPressed = true } });
        var first = input.Consume(1).Keys;
        Assert.True(first.DownPressed);
        Assert.True(first.EnterPressed);
        Assert.True(first.AnyPressed);
        Assert.False(first.UpPressed);
        Assert.Equal(default(KeyboardState), input.Consume(2).Keys);

        // The Up edge alone: UpPressed (the menu's KeyDown, :6246) and AnyPressed, for one step.
        input.Frame(Nothing with { Keys = new KeyboardFrame() with { UpPressed = true } });
        var up = input.Consume(3).Keys;
        Assert.True(up.UpPressed);
        Assert.True(up.AnyPressed);
        Assert.False(input.Consume(4).Keys.UpPressed);

        // A key the game does not name (the frame's own AnyPressed, :6238), and each named key edge, set AnyPressed.
        input.Frame(Nothing with { Keys = new KeyboardFrame() with { AnyPressed = true } });
        Assert.Equal(new KeyboardState(false, false, false, false, false, false, AnyPressed: true), input.Consume(5).Keys);
        Assert.False(input.Consume(6).Keys.AnyPressed);

        KeyboardFrame[] edges =
        [
            new KeyboardFrame() with { LeftPressed = true },
            new KeyboardFrame() with { RightPressed = true },
            new KeyboardFrame() with { SpacePressed = true },
            new KeyboardFrame() with { APressed = true },
            new KeyboardFrame() with { PPressed = true },
            new KeyboardFrame() with { QPressed = true },
        ];
        int tick = 7;
        foreach (var edge in edges)
        {
            input.Frame(Nothing with { Keys = edge });
            Assert.True(input.Consume(tick++).Keys.AnyPressed, edge.ToString());
            Assert.False(input.Consume(tick++).Keys.AnyPressed, edge.ToString());
        }

        // A held key with no new edge is not "any key pressed".
        input.Frame(Nothing with { Keys = new KeyboardFrame() with { SpaceHeld = true } });
        Assert.False(input.Consume(tick).Keys.AnyPressed);
    }

    [Fact]
    public void PausePressed_LivesForExactlyOneStep()
    {
        var input = new StepInput([]);
        input.Frame(Nothing with { Keys = new KeyboardFrame() with { PPressed = true } });

        Assert.True(input.Consume(1).Keys.PausePressed);
        Assert.False(input.Consume(2).Keys.PausePressed);
    }

    [Fact]
    public void Autoclick_FiresOnceOnItsTick_AtWindowCentre()
    {
        const int n = 42;
        var input = new StepInput([n]);

        input.Frame(Nothing);
        Assert.False(input.Consume(n - 1).LeftReleased);

        input.Frame(Nothing);
        var hit = input.Consume(n);
        Assert.True(hit.LeftReleased);
        // The centre of the 300x510 game picture, in game pixels.
        Assert.Equal(new Vector2(150f, 255f), hit.MousePosition);

        input.Frame(Nothing);
        var after = input.Consume(n + 1);
        Assert.False(after.LeftReleased);
        Assert.Equal(new Vector2(10f, 20f), after.MousePosition);
    }

    [Fact]
    public void EmptyAutoclick_ChangesNothing()
    {
        var plain = new StepInput([]);
        var none = new StepInput(AutoclickSettings.Parse(new System.Collections.Hashtable()).Ticks);
        for (var tick = 0; tick <= 400; tick++)
        {
            var frame = tick % 7 == 0 ? Released() : Nothing;
            plain.Frame(frame);
            none.Frame(frame);
            Assert.Equal(plain.Consume(tick), none.Consume(tick));
        }
    }
}
