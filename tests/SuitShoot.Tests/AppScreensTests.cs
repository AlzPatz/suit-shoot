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
    private static StepInputState Press(bool q = false, bool down = false, bool enter = false, bool escape = false) =>
        Idle with
        {
            Keys = new KeyboardState() with
            {
                QPressed = q, DownPressed = down, EnterPressed = enter, EscapePressed = escape, AnyPressed = true,
            },
        };

    /// <summary>The menu items' rest x (frmSuitShoot.cs:2322, :2361, :2399).</summary>
    private const int Rest = GAMEWIDTH / 2;

    /// <summary>
    /// The lowest x an item can judder to once it has reached <see cref="Rest"/>: each shake step adds intTemp in
    /// [−2, 2] (rnd.Next(2·maxMenuJudderStep + 1) − maxMenuJudderStep, frmSuitShoot.cs:2334) for at most 6 steps
    /// (menuItemShakeTime 90 ms over steps of 16/17 ms, :2340), so 150 − 12. <see cref="JudderCeiling"/> likewise.
    /// </summary>
    private const int JudderFloor = Rest - 12;

    private const int JudderCeiling = Rest + 12;

    /// <summary>menuBorderY as ResetTitleScreenVariables leaves it (frmSuitShoot.cs:757, :1439).</summary>
    private const int BorderOffScreen = GAMEHEIGHT + BOTTOMBARHEIGHT + 200;

    /// <summary>The main menu draw with Start selected (frmSuitShoot.cs:5065-5073): StartRed, the others white, at the
    /// items' current x (int division of the widths 120, 226, 79) and the Ys 205, 255, 305 (:768-770).</summary>
    private static void AssertStartRedOthersWhite(Rig rig, MenuScreen menu)
    {
        var requests = rig.List.Requests;
        Assert.Contains(new ImageRequest("StartRed", menu.StartXPosition - (120 / 2), 205, 120, 18), requests);
        Assert.Contains(new ImageRequest("HighScoresWhite", menu.HighScoreXPosition - (226 / 2), 255, 226, 18), requests);
        Assert.Contains(new ImageRequest("ExitWhite", menu.ExitXPosition - (79 / 2), 305, 79, 18), requests);
        Assert.DoesNotContain(requests, r => r is ImageRequest { Tex: "StartWhite" or "HighScoresRed" or "ExitRed" });
    }

    private static (int Start, int HighScore, int Exit, bool Flag, int BorderY, bool DoingStars) EntryState(MenuScreen m) =>
        (m.StartXPosition, m.HighScoreXPosition, m.ExitXPosition, m.BoolMainMenuNeedsOptionsAnimation,
            m.MenuBorderYPosition, m.BoolDoingStars);

    /// <summary>
    /// Steps a title-fed menu through its options animation (frmSuitShoot.cs:2308-2431) until the flag clears, checking
    /// every step: Start red and the others white; each item, once it has left −200, strictly rises until it first
    /// reaches <see cref="Rest"/> and afterwards stays within the judder; High Scores waits at −200 until Start has
    /// reached rest and Exit until High Scores has (the 2009 order, :2311-2423). Ends with all three at rest.
    /// </summary>
    private static void StepThroughOneSlideIn(Rig rig, MenuScreen menu, Action? eachStep = null)
    {
        var reached = new bool[3];
        var prev = new[] { menu.StartXPosition, menu.HighScoreXPosition, menu.ExitXPosition };
        for (int i = 0; i < 3; i++) reached[i] = prev[i] == Rest;

        while (menu.BoolMainMenuNeedsOptionsAnimation)
        {
            Assert.True(rig.N < StepCap, "never got there");
            rig.Step(Idle);
            Assert.Same(menu, rig.Screens.Current);
            AssertStartRedOthersWhite(rig, menu);
            Assert.Equal(0, menu.NumOptionSelected);
            eachStep?.Invoke();

            var x = new[] { menu.StartXPosition, menu.HighScoreXPosition, menu.ExitXPosition };
            for (int i = 0; i < 3; i++)
            {
                if (!reached[i])
                {
                    if (prev[i] > -200) Assert.True(x[i] > prev[i], $"item {i} went from {prev[i]} to {x[i]} at step {rig.N - 1}");
                    else Assert.True(x[i] >= prev[i], $"item {i} went from {prev[i]} to {x[i]} at step {rig.N - 1}");
                    Assert.True(x[i] <= Rest);
                    if (x[i] == Rest) reached[i] = true;
                }
                else
                {
                    Assert.InRange(x[i], JudderFloor, JudderCeiling);
                }

                if (i > 0 && !reached[i - 1]) Assert.Equal(-200, x[i]);
            }

            prev = x;
        }

        Assert.Equal(Rest, menu.StartXPosition);
        Assert.Equal(Rest, menu.HighScoreXPosition);
        Assert.Equal(Rest, menu.ExitXPosition);
    }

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
        // The instructions page keeps 2009's no-border (:5052); the dust is drawn on it (decision db94dbce).
        Assert.DoesNotContain(rig.List.Requests, r => r is ImageRequest { Tex: "ShootSuitBorder" });
        Assert.Contains(rig.List.Requests, IsDust);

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

    // ---- The title's shared menu fields carried into the menu (TitleMenuState) -----------------------------------------

    [Fact]
    public void NaturalEnd_TheMenuKeepsTheTitlesItemsInPlace_StartJustTurnsRed()
    {
        var rig = new Rig();
        rig.Screens.Start();
        rig.StepUntil(() => rig.Screens.Current is MenuScreen); // no q: the title runs to finishtitle (:1722)
        var menu = Assert.IsType<MenuScreen>(rig.Screens.Current);

        // On entry, before its first step: the items, border and dust are the title's (:2804, :2759, :2824/:2863). At
        // the port's fixed step the title ends (lengthTitle, :2939) with Start and High Scores in and Exit still
        // sliding (check run 1: Exit handed over at −50), so the menu carries on with that one slide (MenuScreen.Enter
        // remarks, port deviation from :1395) instead of freezing Exit off-screen.
        Assert.Equal(GAMEWIDTH / 2, menu.StartXPosition);
        Assert.Equal(GAMEWIDTH / 2, menu.HighScoreXPosition);
        Assert.InRange(menu.ExitXPosition, -199, GAMEWIDTH / 2); // already moving: no restart from −200
        Assert.Equal(!menu.BoolMenuItemsComplete, menu.BoolMainMenuNeedsOptionsAnimation);
        Assert.Equal(0, menu.MenuBorderYPosition);
        Assert.True(menu.BoolDoingStars);
        Assert.True(menu.BoolBorderDone);

        // The rest of the one slide: Start and High Scores never move, Exit only rises to rest; Start red, others white.
        int exitAtEntry = menu.ExitXPosition;
        StepThroughOneSlideIn(rig, menu, () =>
        {
            Assert.Equal(GAMEWIDTH / 2, menu.StartXPosition);
            Assert.Equal(GAMEWIDTH / 2, menu.HighScoreXPosition);
            Assert.True(menu.ExitXPosition >= exitAtEntry, $"Exit went back to {menu.ExitXPosition}");
        });

        // Nothing slides in again: every later step has all three at rest, Start red and the others white (:5065-5073).
        for (int i = 0; i < 300; i++)
        {
            rig.Step(Idle);
            Assert.Same(menu, rig.Screens.Current);
            Assert.Equal(GAMEWIDTH / 2, menu.StartXPosition);
            Assert.Equal(GAMEWIDTH / 2, menu.HighScoreXPosition);
            Assert.Equal(GAMEWIDTH / 2, menu.ExitXPosition);
            Assert.False(menu.BoolMainMenuNeedsOptionsAnimation);
            Assert.Equal(0, menu.NumOptionSelected);
            var requests = rig.List.Requests;
            Assert.Contains(new ImageRequest("StartRed", 90, 205, 120, 18), requests); // 150 − 120/2
            Assert.Contains(new ImageRequest("HighScoresWhite", 37, 255, 226, 18), requests); // 150 − 226/2
            Assert.Contains(new ImageRequest("ExitWhite", 111, 305, 79, 18), requests); // 150 − 79/2
            Assert.DoesNotContain(requests, r => r is ImageRequest { Tex: "StartWhite" or "HighScoresRed" or "ExitRed" });
        }
    }

    /// <summary>A dust bit as the menu draws it: a 2×2 fill (DustBit.Size + 1, frmSuitShoot.cs:5047).</summary>
    private static bool IsDust(SceneRequest r) => r is FillRectangleRequest { W: 2f, H: 2f };

    [Fact]
    public void QEarly_TheMenuSlidesEachItemInOnce_In2009Order_BorderSlidesInAndStarsOn()
    {
        var rig = new Rig();
        var menu = ToMenu(rig); // q on step 1, items still at −200

        // On entry: the title's fields as ResetTitleScreenVariables left them (:1439, :1450-1452, :1430), then
        // ResetMainMenuVariables and the flag true (:6620-6621). Stars on and the border still at 710 (decision
        // db94dbce: the menu finishes the title's border slide).
        Assert.True(menu.BoolMainMenuNeedsOptionsAnimation);
        Assert.Equal(-200, menu.StartXPosition);
        Assert.Equal(-200, menu.HighScoreXPosition);
        Assert.Equal(-200, menu.ExitXPosition);
        Assert.Equal(BorderOffScreen, menu.MenuBorderYPosition);
        Assert.True(menu.BoolDoingStars);
        Assert.False(menu.BoolBorderDone);

        // Each step the border drops by menuBorderSpeed (8) to 0 and is drawn there (:2798-2805, :5052), alongside
        // the items' 2009 slide-in, which is unchanged.
        int prevBorder = menu.MenuBorderYPosition;
        bool dustSeen = false;
        void BorderStep()
        {
            Assert.True(menu.BoolDoingStars);
            Assert.Equal(Math.Max(prevBorder - 8, 0), menu.MenuBorderYPosition);
            Assert.Equal(menu.MenuBorderYPosition == 0, menu.BoolBorderDone);
            Assert.Contains(new ImageRequest("ShootSuitBorder", 0, menu.MenuBorderYPosition, 300, 510), rig.List.Requests);
            if (rig.List.Requests.Any(IsDust)) dustSeen = true;
            prevBorder = menu.MenuBorderYPosition;
        }

        StepThroughOneSlideIn(rig, menu, BorderStep);
        Assert.False(menu.BoolMainMenuNeedsOptionsAnimation);
        Assert.True(menu.MenuBorderYPosition > 0, "the border should still be sliding when the items are in");

        // High Scores (:6321) while the border is still sliding: it keeps sliding there and is drawn at menuBorderY.
        rig.Step(Press(down: true));
        BorderStep();
        rig.Step(Press(enter: true));
        Assert.Equal(MenuScreen.menuHIGHSCORES, menu.NumCurrentMenu);
        BorderStep();
        while (menu.MenuBorderYPosition > 0)
        {
            Assert.True(rig.N < StepCap, "never got there");
            rig.Step(Idle);
            Assert.Equal(MenuScreen.menuHIGHSCORES, menu.NumCurrentMenu);
            BorderStep();
        }

        // At rest it stays at 0.
        for (int i = 0; i < 60; i++)
        {
            rig.Step(Idle);
            BorderStep();
            Assert.Equal(0, menu.MenuBorderYPosition);
        }

        Assert.True(dustSeen, "no dust drawn");
    }

    [Fact]
    public void QLate_TheMenuDoesNotSlideTheItemsInAgain()
    {
        // The title's natural-end step (toMenu): the latest step q can be pressed on, with Start and High Scores in and
        // Exit sliding (at the port's fixed step the title never has all three in, see NaturalEnd_…).
        var probe = new Rig();
        probe.Screens.Start();
        probe.StepUntil(() => probe.Screens.Current is MenuScreen);
        int toMenuStep = probe.N - 1;

        var rig = new Rig();
        rig.Screens.Start();
        while (rig.N < toMenuStep) rig.Step(Idle);
        Assert.IsType<TitleScreen>(rig.Screens.Current);
        rig.Step(Press(q: true)); // the q KeyPress of the previous pass (:2076, :6618-6623)
        var menu = Assert.IsType<MenuScreen>(rig.Screens.Current);

        Assert.True(menu.BoolMainMenuNeedsOptionsAnimation); // :6621
        Assert.Equal(GAMEWIDTH / 2, menu.StartXPosition);
        Assert.Equal(GAMEWIDTH / 2, menu.HighScoreXPosition);
        Assert.InRange(menu.ExitXPosition, -199, GAMEWIDTH / 2); // Exit mid-slide, handed over as it was
        // The title's border is done (:2804-2805) and the stars on (decision db94dbce).
        Assert.Equal(0, menu.MenuBorderYPosition);
        Assert.True(menu.BoolBorderDone);
        Assert.True(menu.BoolDoingStars);

        // Start and High Scores only judder (never below 150 − 12); Exit finishes its one slide from where the title
        // had it: no second slide from −200. The border stays at 0.
        int exitAtEntry = menu.ExitXPosition;
        StepThroughOneSlideIn(rig, menu, () =>
        {
            Assert.InRange(menu.StartXPosition, JudderFloor, JudderCeiling);
            Assert.InRange(menu.HighScoreXPosition, JudderFloor, JudderCeiling);
            Assert.True(menu.ExitXPosition >= exitAtEntry, $"Exit went back to {menu.ExitXPosition}");
            Assert.Equal(0, menu.MenuBorderYPosition);
            Assert.Contains(new ImageRequest("ShootSuitBorder", 0, 0, 300, 510), rig.List.Requests);
        });
        Assert.False(menu.BoolMainMenuNeedsOptionsAnimation);
    }

    [Fact]
    public void GameOverThenTitleThenMenu_BehavesAsTheFirstTime()
    {
        var rig = new Rig();
        var menu1 = ToMenu(rig);
        var firstEntry = EntryState(menu1);

        // The menu's Start path to the game (as Stack_StartsOnTheTitle_…).
        rig.StepUntil(() => !menu1.BoolMainMenuNeedsOptionsAnimation);
        rig.Step(Press(enter: true));
        rig.StepUntil(() => menu1.NumCurrentMenu == MenuScreen.menuGAME);
        rig.StepUntil(() => menu1.FadeDirection == IN && menu1.BoolFadeComplete);
        rig.Step(Press(enter: true)); // any key on the instructions
        rig.StepUntil(() => rig.Screens.Current is not MenuScreen);
        var game = Assert.IsType<GameScreen>(rig.Screens.Current);

        // Game over below the table (as GameOverTests.GameOver), Escape at the table (:6219), back to a new title.
        game.Game.PlayerScore = 1000;
        game.Game.Player.EndOfGame();
        rig.StepUntil(() => game.BoolAtEnd);
        rig.Step(Press(escape: true));
        rig.StepUntil(() => rig.Screens.Current is TitleScreen);

        rig.Step(Idle);
        rig.Step(Press(q: true));
        var menu2 = Assert.IsType<MenuScreen>(rig.Screens.Current);
        Assert.NotSame(menu1, menu2);
        Assert.Equal(firstEntry, EntryState(menu2));
        Assert.Equal((-200, -200, -200, true, BorderOffScreen, true), EntryState(menu2)); // stars on: decision db94dbce

        StepThroughOneSlideIn(rig, menu2);
        Assert.False(menu2.BoolMainMenuNeedsOptionsAnimation);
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
