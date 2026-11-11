using System.Numerics;
using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Game;
using SuitShoot.Graphics;
using SuitShoot.Screens;
using SuitShoot.Tools;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="AppScreens.Create"/>: the app's screen stack (frmSuitShoot.cs:701, :1681-1731) driven step by step through
/// its real <see cref="ScreenManager{TStep}"/>: title → q → menu → Start, instructions, any key → game. Music on a
/// <see cref="FakeSoundBackend"/>, the quit hook a fake, the table a temp copy of tests/data/HScore.ppp.
/// </summary>
public class AppScreensTests
{
    private const int StepCap = 5000;

    private static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    private static StepInputState Idle => new(false, false, false, false, false, false, Vector2.Zero);

    /// <summary>A KeyDown: the named edges plus "any key" (frmSuitShoot.cs:6238).</summary>
    private static StepInputState Press(bool q = false, bool down = false, bool enter = false) =>
        Idle with { Keys = new KeyboardState() with { QPressed = q, DownPressed = down, EnterPressed = enter, AnyPressed = true } };

    private sealed class FakeAppControl : IAppControl
    {
        public int QuitCalls { get; private set; }

        public void Quit() => QuitCalls++;
    }

    private sealed class Rig
    {
        public FakeSoundBackend Fake { get; } = new();

        public FakeAppControl App { get; } = new();

        public SoundManager Sound { get; }

        public StepDrawList List { get; } = new();

        public ScreenManager<GameStep> Screens { get; }

        public string TableFile { get; }

        public int N { get; private set; }

        public Rig()
        {
            TableFile = Path.Combine(HighScoreTableTests.TempFolder(), "HScore.ppp");
            File.Copy(HighScoreTableTests.SamplePath, TableFile);
            var sound = new SoundManager(Fake);
            Sound = sound;
            SoundTable.LoadAll(sound, "/any", new StringWriter());
            Screens = AppScreens.Create(new FastRandom(7), Fonts, new MusicPlayer(sound), DebugSettings.Off, App, TableFile);
        }

        public void Step(StepInputState input)
        {
            List.Clear();
            Screens.Step(new GameStep(input, new StepTime(N), List));
            Sound.Update(FixedStepClock.StepSeconds); // after the screen, as SuitShootApp's step
            N++;
        }

        public void StepUntil(Func<bool> done)
        {
            while (!done())
            {
                Assert.True(N < StepCap, "never got there");
                Step(Idle);
            }
        }
    }

    /// <summary>Starts the stack and presses q on the title (frmSuitShoot.cs:6618-6622); returns the menu.</summary>
    private static MenuScreen ToMenu(Rig rig)
    {
        Assert.False(rig.Screens.Started);
        rig.Screens.Start();
        Assert.IsType<TitleScreen>(rig.Screens.Current);

        rig.Step(Idle);
        Assert.IsType<TitleScreen>(rig.Screens.Current);

        rig.Step(Press(q: true));
        var menu = Assert.IsType<MenuScreen>(rig.Screens.Current);
        Assert.Equal(rig.TableFile, menu.HighScoreFile);
        return menu;
    }

    [Fact]
    public void Stack_StartsOnTheTitle_QGoesToTheMenu_StartGoesThroughTheInstructionsToAGameScreen()
    {
        var rig = new Rig();
        var menu = ToMenu(rig);

        // The menu's Start path (as MenuScreenTests.RunStartToGame): options animation, Enter on Start (:6313-6318),
        // the fade out, the instruction screen (:2437-2455, :5085), any key (:6238), the fade out, the game (:2459-2467).
        rig.StepUntil(() => !menu.BoolMainMenuNeedsOptionsAnimation);
        Assert.Equal(0, menu.NumOptionSelected);
        rig.Step(Press(enter: true));
        Assert.Equal(OUT, menu.FadeDirection);
        rig.StepUntil(() => menu.NumCurrentMenu == MenuScreen.menuGAME);
        Assert.Contains(new ImageRequest("tempInstructionScreen", 0, 0, 300, 510), rig.List.Requests);
        rig.StepUntil(() => menu.FadeDirection == IN && menu.BoolFadeComplete);
        Assert.Same(menu, rig.Screens.Current);

        rig.Step(Press(enter: true)); // any key on the instructions
        rig.StepUntil(() => rig.Screens.Current is not MenuScreen);

        var game = Assert.IsType<GameScreen>(rig.Screens.Current);
        Assert.Equal(rig.TableFile, game.HighScoreFile);
        Assert.False(game.Game.GAME_Over);
        // :2466 HP.Stop() is a fade now (decision 3bd9959d): happy is still ramping down, not stopped.
        Assert.DoesNotContain("Stop:happy", rig.Fake.Calls);
        Assert.True(rig.Sound.IsFading(SoundTable.Happy));
        Assert.Equal(0, rig.App.QuitCalls);

        // The game's first Update is the next step: it starts git (:1736) at volume 0, fading in, without cutting
        // happy's fade short.
        int gitPlays = rig.Fake.PlayCount(SoundTable.Git);
        int gitVolumesBefore = rig.Fake.VolumeLog.Count(v => v.Name == SoundTable.Git);
        int callsBefore = rig.Fake.Calls.Count;
        rig.Step(Idle);
        Assert.Equal(gitPlays + 1, rig.Fake.PlayCount(SoundTable.Git));
        Assert.Equal(0f, rig.Fake.VolumeLog.Where(v => v.Name == SoundTable.Git).Skip(gitVolumesBefore).First().Volume);
        var stepCalls = rig.Fake.Calls.Skip(callsBefore).ToList();
        Assert.True(stepCalls.IndexOf("SetVolume:git") < stepCalls.IndexOf("Play:git"), string.Join(",", stepCalls));
        Assert.DoesNotContain("Stop:happy", rig.Fake.Calls);
        Assert.Same(game, rig.Screens.Current);

        // Happy stops once its fade has ended; git reaches its 0.5 target after 1000 ms.
        for (int i = 0; i < 60; i++) rig.Step(Idle);
        Assert.Equal(1, rig.Fake.Calls.Count(c => c == "Stop:happy"));
        Assert.Equal(0f, rig.Fake.Volumes[SoundTable.Happy]);
        Assert.Equal(SoundTable.GitTargetVolume, rig.Fake.Volumes[SoundTable.Git]);
    }

    [Fact]
    public void MenuExit_CallsIAppControlQuit()
    {
        var rig = new Rig();
        var menu = ToMenu(rig);
        rig.StepUntil(() => !menu.BoolMainMenuNeedsOptionsAnimation);

        rig.Step(Press(down: true));
        rig.Step(Press(down: true));
        Assert.Equal(2, menu.NumOptionSelected);
        rig.Step(Press(enter: true)); // :6329-6334

        Assert.Equal(1, rig.App.QuitCalls);
    }

    [Fact]
    public void SuitShootApp_IsTheAppControl_AndStartsOnAppScreens()
    {
        Assert.True(typeof(IAppControl).IsAssignableFrom(typeof(SuitShootApp)));

        // OnStartup needs a window and audio, so its wiring is checked in the source: the stack comes from
        // AppScreens.Create with the app itself as the quit hook, and Update ends the loop once Quit was called.
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find(), "src", "SuitShoot", "SuitShootApp.cs"));
        Assert.Contains("AppScreens.Create(new Game.FastRandom(), _fonts, _music, _debug, this)", text);
        Assert.Contains("return !_capture.ExitRequested && !_quitRequested;", text);
        Assert.Contains("_quitRequested = true;", text);
    }
}
