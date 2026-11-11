using System.Numerics;
using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Graphics;
using SuitShoot.Screens;
using SuitShoot.Tools;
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
    public void RightLeftCtrlAndA_AreRightThrustSuperGun()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysHeld.Add(KeyCode.Right);
        fake.KeysHeld.Add(KeyCode.ControlLeft);
        fake.KeysPressed.Add(KeyCode.A);

        var game = GameScreen.ToInputState(OneStep(input, Identity), null);
        Assert.True(game.Right); // frmSuitShoot.cs:6244
        Assert.True(game.Thrust); // 2009's Up (frmSuitShoot.cs:6246-6248), Left Ctrl by decision 2026-11-11
        Assert.True(game.Thrusting);
        Assert.True(game.SuperGun); // frmSuitShoot.cs:6355
    }

    [Fact]
    public void UpHeld_IsNotThrust_LeftCtrl_IsNotUpOrAnyKey()
    {
        var (input, fake) = FakeInput.Create();
        fake.KeysPressed.Add(KeyCode.Up);
        fake.KeysHeld.Add(KeyCode.Up);
        var up = OneStep(input, Identity);
        Assert.True(up.Keys.UpPressed); // the menu still gets Up (frmSuitShoot.cs:6246)
        Assert.False(up.Keys.Thrust);
        var upGame = GameScreen.ToInputState(up, null);
        Assert.False(upGame.Thrust);
        Assert.False(upGame.Thrusting);

        fake.KeysPressed.Clear();
        fake.KeysHeld.Clear();
        fake.KeysPressed.Add(KeyCode.ControlLeft);
        fake.KeysHeld.Add(KeyCode.ControlLeft);
        var ctrl = OneStep(input, Identity).Keys;
        Assert.Equal(new KeyboardState() with { Thrust = true }, ctrl); // not Up, not any key, no typed character
    }

    [Fact]
    public void LeftCtrlReleased_ThrustOffOnThatStep()
    {
        var (input, fake) = FakeInput.Create();
        var latch = new StepInput();
        fake.KeysPressed.Add(KeyCode.ControlLeft);
        fake.KeysHeld.Add(KeyCode.ControlLeft);
        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        Assert.True(GameScreen.ToInputState(latch.Consume(1), null).Thrust); // key-down: on that step

        fake.KeysPressed.Clear();
        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        Assert.True(GameScreen.ToInputState(latch.Consume(2), null).Thrust); // held

        fake.KeysHeld.Clear();
        latch.Frame(SuitShootApp.SampleInput(input, Identity));
        Assert.False(GameScreen.ToInputState(latch.Consume(3), null).Thrusting); // key-up: off on that step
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

    // ---- One real key path per screen: FakeInput → SampleInput → StepInput → the screen's Update -----------------

    private static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    private sealed class StubScreen : Flow.IScreen<GameStep>
    {
        public string Name => "Stub";

        public void Enter()
        {
        }

        public void Update(GameStep step)
        {
        }

        public void Exit()
        {
        }
    }

    private sealed class NoQuit : IAppControl
    {
        public void Quit() => throw new InvalidOperationException("quit");
    }

    /// <summary>
    /// Steps a screen as the app does: each step samples the fake once (<see cref="SuitShootApp.SampleInput"/>), the
    /// latch takes that frame and the step consumes it.
    /// </summary>
    private sealed class RealPath(Flow.IScreen<GameStep> screen, WindowLayout? layout = null)
    {
        private readonly StepInput _latch = new();
        private readonly WindowLayout _layout = layout ?? Identity;

        public (IInput Input, FakeInput Fake) Keys { get; } = FakeInput.Create();

        public StepDrawList List { get; } = new();

        public int N { get; private set; }

        public void Step()
        {
            _latch.Frame(SuitShootApp.SampleInput(Keys.Input, _layout));
            List.Clear();
            screen.Update(new GameStep(_latch.Consume(N + 1), new StepTime(N), List));
            N++;
        }

        /// <summary>One step with <paramref name="key"/> going down that frame, then the key is up again.</summary>
        public void Press(KeyCode key)
        {
            Keys.Fake.KeysPressed.Add(key);
            Step();
            Keys.Fake.KeysPressed.Clear();
        }

        public void StepUntil(Func<bool> done)
        {
            while (!done())
            {
                Assert.True(N < 5000, "never got there");
                Step();
            }
        }
    }

    private static MusicPlayer Music()
    {
        var sound = new SoundManager(new FakeSoundBackend());
        SoundTable.LoadAll(sound, "/any", new StringWriter());
        return new MusicPlayer(sound);
    }

    private static Game.StageProperties[] NoSpawn()
    {
        var stages = Game.StageTable.SetUpGameProperties();
        for (var i = 0; i < stages.Length; i++) stages[i].MaxNumberOfEnemies = 0;
        return stages;
    }

    private static GameScreen MakeGame(string tableFile)
    {
        var rnd = new Game.FastRandom(7);
        return new GameScreen(
            new Game.GameModel(rnd, NoSpawn()), new Game.EffectsModel(rnd), Fonts, Music(), DebugSettings.Off,
            () => throw new InvalidOperationException("toTitle"), () => throw new InvalidOperationException("toGame"),
            _ => throw new InvalidOperationException("changeTo"), tableFile);
    }

    [Fact]
    public void Title_QKey_AsksForTheMenuOnThatStep()
    {
        var menu = new StubScreen();
        var changes = new List<Flow.IScreen<GameStep>>();
        var rnd = new Game.FastRandom(7);
        var title = new TitleScreen(rnd, new Game.EffectsModel(rnd), Music(), () => menu, changes.Add);
        title.Enter();
        var path = new RealPath(title);

        path.Step();
        Assert.Empty(changes);

        path.Press(KeyCode.Q); // frmSuitShoot.cs:6618
        Assert.Same(menu, Assert.Single(changes));
    }

    [Fact]
    public void Menu_DownThenEnter_SelectsHighScoresAndOpensThem()
    {
        var table = Path.Combine(HighScoreTableTests.TempFolder(), "HScore.ppp");
        File.Copy(HighScoreTableTests.SamplePath, table);
        var rnd = new Game.FastRandom(7);
        var menu = new MenuScreen(rnd, new Game.EffectsModel(rnd), Music(), () => throw new InvalidOperationException("toGame"),
            _ => throw new InvalidOperationException("changeTo"), new NoQuit(), table);
        menu.Enter();
        var path = new RealPath(menu);
        path.StepUntil(() => !menu.BoolMainMenuNeedsOptionsAnimation); // :2430
        Assert.Equal(0, menu.NumOptionSelected);

        path.Press(KeyCode.Down); // frmSuitShoot.cs:6273-6283
        Assert.Equal(1, menu.NumOptionSelected);

        path.Press(KeyCode.Enter); // frmSuitShoot.cs:6300, :6321-6325
        Assert.Equal(MenuScreen.menuHIGHSCORES, menu.NumCurrentMenu);
    }

    [Fact]
    public void Menu_UpMovesTheSelection_LeftCtrlDoesNot()
    {
        var table = Path.Combine(HighScoreTableTests.TempFolder(), "HScore.ppp");
        File.Copy(HighScoreTableTests.SamplePath, table);
        var rnd = new Game.FastRandom(7);
        var menu = new MenuScreen(rnd, new Game.EffectsModel(rnd), Music(), () => throw new InvalidOperationException("toGame"),
            _ => throw new InvalidOperationException("changeTo"), new NoQuit(), table);
        menu.Enter();
        var path = new RealPath(menu);
        path.StepUntil(() => !menu.BoolMainMenuNeedsOptionsAnimation); // :2430
        path.Press(KeyCode.Down);
        Assert.Equal(1, menu.NumOptionSelected);

        path.Press(KeyCode.ControlLeft); // thrust only (decision 2026-11-11): no menu move
        Assert.Equal(1, menu.NumOptionSelected);
        Assert.Equal(MenuScreen.menuMAIN, menu.NumCurrentMenu);

        path.Press(KeyCode.Up); // frmSuitShoot.cs:6246-6251
        Assert.Equal(0, menu.NumOptionSelected);
    }

    /// <summary>Steps a fresh no-spawn game <paramref name="steps"/> times; returns (PlayerYSpeed, PlayerY) after each.</summary>
    private static List<(double Speed, double Y)> PlayerTrack(int steps, Action<FakeInput> hold)
    {
        var game = MakeGame(Path.Combine(Path.GetTempPath(), "suitshoot-unused-" + Guid.NewGuid().ToString("N"), "HScore.ppp"));
        var path = new RealPath(game);
        var track = new List<(double Speed, double Y)>();
        hold(path.Keys.Fake);
        foreach (var k in path.Keys.Fake.KeysHeld) path.Keys.Fake.KeysPressed.Add(k); // the key-down frame
        for (var n = 0; n < steps; n++)
        {
            path.Step();
            path.Keys.Fake.KeysPressed.Clear();
            track.Add((game.Game.Player.PlayerYSpeed, game.Game.Player.PlayerY));
        }
        return track;
    }

    /// <summary>
    /// Left Ctrl held thrusts step for step as Up did before decision 2026-11-11. The reference is the old Up's
    /// numbers: the old path gave <c>InputState.Thrust</c> = true, and the game reads only <c>Thrusting</c>
    /// (Thrust || MouseRight), so a right-button twin from the same seed is that path; its speed is also checked
    /// against :6562-6564.
    /// </summary>
    [Fact]
    public void Game_LeftCtrlHeld_ThrustsStepForStepAsTheOldUp_UpHeldDoesNot()
    {
        const int N = 60;
        var ctrl = PlayerTrack(N, f => f.KeysHeld.Add(KeyCode.ControlLeft));
        var oldThrust = PlayerTrack(N, f => f.RightHeld = true);
        var up = PlayerTrack(N, f => f.KeysHeld.Add(KeyCode.Up));
        var none = PlayerTrack(N, _ => { });

        double ys = 0;
        for (var n = 0; n < N; n++)
        {
            ys += Game.GameConstants.YAcc * StepTime.Seconds; // frmSuitShoot.cs:6562
            if (ys > Game.GameConstants.MaxYSpeed) ys = Game.GameConstants.MaxYSpeed; // :6564
            Assert.Equal(oldThrust[n], ctrl[n]);
            Assert.Equal(ys, ctrl[n].Speed);
            Assert.Equal(none[n], up[n]); // Up: the no-thrust path (:6578-6581)
            Assert.Equal(0.0, up[n].Speed);
        }
        Assert.True(ctrl[N - 1].Speed > 0);
    }

    [Fact]
    public void Game_LeftCtrlReleased_SpeedFollowsTheNoThrustPathOnThatStep()
    {
        var game = MakeGame(Path.Combine(Path.GetTempPath(), "suitshoot-unused-" + Guid.NewGuid().ToString("N"), "HScore.ppp"));
        var path = new RealPath(game);
        path.Keys.Fake.KeysPressed.Add(KeyCode.ControlLeft);
        path.Keys.Fake.KeysHeld.Add(KeyCode.ControlLeft);
        path.Step();
        path.Keys.Fake.KeysPressed.Clear();
        for (var n = 0; n < 9; n++) path.Step();
        var held = game.Game.Player.PlayerYSpeed;
        Assert.True(held > 0);

        path.Keys.Fake.KeysHeld.Clear();
        path.Step();
        var expected = held - Game.GameConstants.YAcc * StepTime.Seconds; // frmSuitShoot.cs:6578
        if (expected < 0) expected = 0; // :6581
        Assert.Equal(expected, game.Game.Player.PlayerYSpeed);
    }

    [Fact]
    public void Game_SpaceHeld_FiresAPlayerBullet()
    {
        var game = MakeGame(Path.Combine(Path.GetTempPath(), "suitshoot-unused-" + Guid.NewGuid().ToString("N"), "HScore.ppp"));
        var path = new RealPath(game);
        path.Keys.Fake.KeysPressed.Add(KeyCode.Space);
        path.Keys.Fake.KeysHeld.Add(KeyCode.Space);
        path.Step();
        path.Keys.Fake.KeysPressed.Clear();

        // The first step cannot fire: bulletTImeCount starts at TimeBetweenBullets[BLUE] (:1471) and must exceed it
        // (SINGLE, :6538); held, the next steps do (frmSuitShoot.cs:6354, :6467).
        for (int i = 0; i < 4; i++) path.Step();
        Assert.True(game.Game.Pools.PlayerBullets.Count > 0);
    }

    /// <summary>
    /// The mouse reaches both walls through the letterbox (deviation, decision 2026-11-11). In a 1920×1080 window the
    /// viewport is x 642..1276 (W 635): the left column 642 maps to game x 0 exactly; the right column 1276 maps to
    /// 634·300/635 = 299.53 (x 300 itself is past the viewport), which <see cref="GameScreen.RightEdgeToWall"/> takes to
    /// the wall, 300. The bars either side (641, 1277) are not over the window, so they don't move the ship.
    /// </summary>
    [Fact]
    public void Game_MouseAtLetterboxEdges_PutsTheShipCentreOnBothWalls()
    {
        var layout = WindowLayout.Fit(1920, 1080);
        Assert.Equal(642, layout.X);
        Assert.Equal(635, layout.W);
        var game = MakeGame(Path.Combine(Path.GetTempPath(), "suitshoot-unused-" + Guid.NewGuid().ToString("N"), "HScore.ppp"));
        var path = new RealPath(game, layout);
        var fake = path.Keys.Fake;
        fake.OverWindow = true;

        fake.Position = new Vector2(960f, 540f);
        path.Step(); // the first position is not a MouseMove (frmSuitShoot.cs:6761)
        Assert.Equal(150.0, game.Game.Player.PlayerX);

        fake.Position = new Vector2(layout.X, 540f);
        path.Step();
        Assert.Equal(0.0, game.Game.Player.PlayerX); // frmSuitShoot.cs:6763, wall 0 (2009: 21)

        fake.Position = new Vector2(layout.X - 1, 540f); // left bar
        path.Step();
        Assert.Equal(0.0, game.Game.Player.PlayerX);

        fake.Position = new Vector2(layout.X + layout.W - 1, 540f);
        var right = SuitShootApp.SampleInput(path.Keys.Input, layout);
        Assert.True(right.MouseOverWindow);
        Assert.InRange(right.MousePosition.X, 299f, 300f);
        path.Step();
        Assert.Equal(300.0, game.Game.Player.PlayerX); // wall 300 (2009: 272)

        fake.Position = new Vector2(layout.X + layout.W, 540f); // right bar
        Assert.False(SuitShootApp.SampleInput(path.Keys.Input, layout).MouseOverWindow);
        path.Step();
        Assert.Equal(300.0, game.Game.Player.PlayerX);
    }

    [Fact]
    public void RightEdgeToWall_OnlyTheLastGamePixelSnapsTo300()
    {
        Assert.Equal(0.0, GameScreen.RightEdgeToWall(0));
        Assert.Equal(150.0, GameScreen.RightEdgeToWall(150));
        Assert.Equal(298.5, GameScreen.RightEdgeToWall(298.5));
        Assert.Equal(300.0, GameScreen.RightEdgeToWall(299)); // 1×: the last pixel column
        Assert.Equal(300.0, GameScreen.RightEdgeToWall(299.527));
    }

    [Fact]
    public void NameEntry_ALetterKey_AppendsToTheName()
    {
        var table = Path.Combine(HighScoreTableTests.TempFolder(), "HScore.ppp");
        File.Copy(HighScoreTableTests.SamplePath, table);
        var game = MakeGame(table);
        var path = new RealPath(game);
        path.Step();

        // As GameOverTests: a score that makes the table, the end of the game, the death pause, the Grating opening.
        game.Game.PlayerScore = 130000;
        game.Game.Player.EndOfGame();
        path.StepUntil(() => game.BoolFinishedGratingOpenAnitmation);
        Assert.True(game.BoolHaveHighScore);
        Assert.Equal("", game.HighscoreNAME);

        path.Press(KeyCode.A); // frmSuitShoot.cs:6604, :6644
        Assert.Equal("a", game.HighscoreNAME);
    }

    [Fact]
    public void NameEntry_LeftCtrl_AddsNoCharacter()
    {
        var table = Path.Combine(HighScoreTableTests.TempFolder(), "HScore.ppp");
        File.Copy(HighScoreTableTests.SamplePath, table);
        var game = MakeGame(table);
        var path = new RealPath(game);
        path.Step();

        game.Game.PlayerScore = 130000;
        game.Game.Player.EndOfGame();
        path.StepUntil(() => game.BoolFinishedGratingOpenAnitmation);
        Assert.True(game.BoolHaveHighScore);

        path.Press(KeyCode.ControlLeft); // thrust only (decision 2026-11-11)
        Assert.Equal("", game.HighscoreNAME);
        path.Press(KeyCode.B);
        Assert.Equal("b", game.HighscoreNAME);
    }
}
