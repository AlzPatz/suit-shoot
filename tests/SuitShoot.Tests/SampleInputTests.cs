using System.Numerics;
using SuitShoot.Engine;
using SuitShoot.Screens;
using Yak2D;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="SuitShootApp.SampleInput"/>: yak2d's mouse and key members to a <see cref="FrameInput"/>, over
/// <see cref="FakeInput"/>, and on through <see cref="StepInput"/> and <see cref="GameScreen.ToInputState"/> to the
/// game's <see cref="Game.InputState"/>.
/// </summary>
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

    // ---- The real input path to the game's InputState (playbook gotcha 4) ----------------------------------------

    /// <summary>One frame sampled from the fake, latched and consumed by one step, as GameLoop does.</summary>
    private static StepInputState OneStep(IInput input, WindowLayout layout)
    {
        var latch = new StepInput();
        latch.Frame(SuitShootApp.SampleInput(input, layout));
        return latch.Consume(1);
    }

    [Fact]
    public void NoKeys_AllKeyFlagsFalse()
    {
        var (input, _) = FakeInput.Create();
        Assert.Equal(default(KeyboardFrame), SuitShootApp.SampleInput(input, Identity).Keys);
    }

    [Fact]
    public void SpaceHeld_IsFire()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysHeld.Add(KeyCode.Space);

        Assert.True(SuitShootApp.SampleInput(input, Identity).Keys.SpaceHeld);
        var state = OneStep(input, Identity);
        Assert.True(state.Keys.Space);
        var game = GameScreen.ToInputState(state, null);
        Assert.True(game.Fire); // frmSuitShoot.cs:6354
        Assert.True(game.Firing);
        Assert.False(game.Left || game.Right || game.Thrust || game.SuperGun || game.MouseLeft);
    }

    [Fact]
    public void LeftHeld_IsLeft()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysHeld.Add(KeyCode.Left);

        Assert.True(SuitShootApp.SampleInput(input, Identity).Keys.LeftHeld);
        var game = GameScreen.ToInputState(OneStep(input, Identity), null);
        Assert.True(game.Left); // frmSuitShoot.cs:6245
        Assert.False(game.Right || game.Firing);
    }

    [Fact]
    public void RightUpAndA_AreRightThrustSuperGun()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysHeld.Add(KeyCode.Right);
        fake.KeysHeld.Add(KeyCode.Up);
        fake.KeysPressed.Add(KeyCode.A);

        var game = GameScreen.ToInputState(OneStep(input, Identity), null);
        Assert.True(game.Right); // frmSuitShoot.cs:6244
        Assert.True(game.Thrust); // frmSuitShoot.cs:6246-6248
        Assert.True(game.Thrusting);
        Assert.True(game.SuperGun); // frmSuitShoot.cs:6355
    }

    /// <summary>
    /// A 600×1020 window is exactly 2× with no letterbox (X 0, W 600), so its centre (300, 510) maps to game X 150
    /// exactly: (300 − 0)·300/600.
    /// </summary>
    [Fact]
    public void MouseAtCentreOf600x1020Window_IsGameX150_AndMoves()
    {
        var layout = WindowLayout.Fit(600, 1020);
        Assert.Equal(0, layout.X);
        Assert.Equal(600, layout.W);
        var (input, fake) = FakeInput.Create();
        fake.Position = new Vector2(300f, 510f);
        fake.OverWindow = true;

        var state = OneStep(input, layout);
        Assert.Equal(150f, state.MousePosition.X);
        Assert.True(state.MouseOverWindow);

        var game = GameScreen.ToInputState(state, Vector2.Zero);
        Assert.True(game.MouseMoved); // frmSuitShoot.cs:6761
        Assert.Equal(150.0, game.MouseX); // frmSuitShoot.cs:6763

        // No previous position (the first step) or an unchanged one is not a MouseMove.
        Assert.False(GameScreen.ToInputState(state, null).MouseMoved);
        Assert.False(GameScreen.ToInputState(state, state.MousePosition).MouseMoved);
    }

    [Fact]
    public void LeftMousePressEdge_IsFire()
    {
        var (input, fake) = FakeInput.Create();
        fake.LeftPressed = true;

        var game = GameScreen.ToInputState(OneStep(input, Identity), null);
        Assert.True(game.MouseLeft); // frmSuitShoot.cs:6784
        Assert.True(game.Firing);
    }

    [Fact]
    public void RightMouseHeld_IsThrust()
    {
        var (input, fake) = FakeInput.Create();
        fake.RightHeld = true;

        var game = GameScreen.ToInputState(OneStep(input, Identity), null);
        Assert.True(game.MouseRight); // frmSuitShoot.cs:6785-6787
        Assert.True(game.Thrusting);
    }

    [Fact]
    public void PPressEdge_IsPausePressedForExactlyOneStep()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysPressed.Add(KeyCode.P);
        var latch = new StepInput();

        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        Assert.True(latch.Consume(1).Keys.PausePressed);
        Assert.False(latch.Consume(2).Keys.PausePressed);

        // Held without a new press edge does not pause again.
        fake.KeysPressed.Clear();
        fake.KeysHeld.Add(KeyCode.P);
        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        Assert.False(latch.Consume(3).Keys.PausePressed);
    }

    [Fact]
    public void QPressEdge_IsQPressedForExactlyOneStep()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysPressed.Add(KeyCode.Q);
        var latch = new StepInput();

        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        var first = latch.Consume(1).Keys;
        Assert.True(first.QPressed); // frmSuitShoot.cs:6618
        Assert.False(first.PausePressed);
        Assert.False(latch.Consume(2).Keys.QPressed);

        // Held without a new press edge does not skip again.
        fake.KeysPressed.Clear();
        fake.KeysHeld.Add(KeyCode.Q);
        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        Assert.False(latch.Consume(3).Keys.QPressed);
    }

    // ---- Name entry: typed characters, Backspace, Escape (frmSuitShoot.cs:6604, :6644, :6381, :6219, :6358) --------

    [Fact]
    public void LetterPressEdge_TypesTheLowerCaseLetter()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysPressed.Add(KeyCode.A);

        Assert.Equal("a", SuitShootApp.SampleInput(input, Identity).Keys.Typed);

        // Held without a new press edge types nothing.
        fake.KeysPressed.Clear();
        fake.KeysHeld.Add(KeyCode.A);
        Assert.Null(SuitShootApp.SampleInput(input, Identity).Keys.Typed);
    }

    [Fact]
    public void ShiftHeld_TypesUpperCase_EitherShift()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysPressed.Add(KeyCode.A);
        fake.KeysHeld.Add(KeyCode.ShiftLeft);
        Assert.Equal("A", SuitShootApp.SampleInput(input, Identity).Keys.Typed);

        fake.KeysHeld.Clear();
        fake.KeysHeld.Add(KeyCode.ShiftRight);
        fake.KeysPressed.Clear();
        fake.KeysPressed.Add(KeyCode.Z);
        Assert.Equal("Z", SuitShootApp.SampleInput(input, Identity).Keys.Typed);
    }

    [Fact]
    public void DigitAndPunctuation_TypeTheirCharacters()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysPressed.Add(KeyCode.Number1);
        Assert.Equal("1", SuitShootApp.SampleInput(input, Identity).Keys.Typed);

        fake.KeysPressed.Clear();
        fake.KeysPressed.Add(KeyCode.Minus);
        Assert.Equal("-", SuitShootApp.SampleInput(input, Identity).Keys.Typed);

        // Space types nothing (2009 removed a typed space again, frmSuitShoot.cs:6397-6401).
        fake.KeysPressed.Clear();
        fake.KeysPressed.Add(KeyCode.Space);
        Assert.Null(SuitShootApp.SampleInput(input, Identity).Keys.Typed);
    }

    [Fact]
    public void EscapeAndBackspaceEdges_ForExactlyOneStep_AndAreAnyKey()
    {
        var (input, fake) = FakeInput.Create();
        var latch = new StepInput();

        fake.KeysPressed.Add(KeyCode.Escape);
        var esc = SuitShootApp.SampleInput(input, Identity).Keys;
        Assert.True(esc.EscapePressed);
        Assert.False(esc.BackspacePressed);
        Assert.Null(esc.Typed);
        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        var step1 = latch.Consume(1).Keys;
        Assert.True(step1.EscapePressed);
        Assert.True(step1.AnyPressed);
        Assert.False(latch.Consume(2).Keys.EscapePressed);

        fake.KeysPressed.Clear();
        fake.KeysPressed.Add(KeyCode.BackSpace);
        var back = SuitShootApp.SampleInput(input, Identity).Keys;
        Assert.True(back.BackspacePressed);
        Assert.False(back.EscapePressed);
        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        var step3 = latch.Consume(3).Keys;
        Assert.True(step3.BackspacePressed);
        Assert.True(step3.AnyPressed);
        Assert.False(latch.Consume(4).Keys.BackspacePressed);
    }

    [Fact]
    public void Latch_JoinsTwoFramesTypedCharacters_ThenClears_AndATypedCharIsAnyKey()
    {
        var (input, fake) = FakeInput.Create();
        var latch = new StepInput();

        fake.KeysPressed.Add(KeyCode.A);
        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        fake.KeysPressed.Clear();
        fake.KeysPressed.Add(KeyCode.B);
        latch.Frame(SuitShootApp.SampleInput(input, Identity));

        var keys = latch.Consume(1).Keys;
        Assert.Equal("ab", keys.Typed);
        Assert.Null(latch.Consume(2).Keys.Typed);

        // A typed character alone (no named key) is a KeyDown (frmSuitShoot.cs:6238).
        var typedOnly = new StepInput();
        typedOnly.Frame(new FrameInput(false, false, false, false, false, false, Vector2.Zero,
            Keys: new KeyboardFrame(false, false, false, false, false, false, false, false, false, false, false, Typed: "x")));
        var k = typedOnly.Consume(1).Keys;
        Assert.Equal("x", k.Typed);
        Assert.True(k.AnyPressed);
    }

    [Fact]
    public void DownAndEnterEdges_ReachTheMenuKeys()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysPressed.Add(KeyCode.Down);
        fake.KeysPressed.Add(KeyCode.Enter);

        var keys = OneStep(input, Identity).Keys;
        Assert.True(keys.DownPressed); // frmSuitShoot.cs:6273
        Assert.True(keys.EnterPressed); // frmSuitShoot.cs:6300, :6227, :6390
        Assert.True(keys.AnyPressed);
    }
}
