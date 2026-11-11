using System.Numerics;
using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Game;
using SuitShoot.Graphics;
using SuitShoot.Screens;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="MenuScreen"/>: RunMainMenu (frmSuitShoot.cs:2256-2525), the menu keys (:6237-6349), the fade
/// (:2029-2050) and the MENU draw (:5039-5118, DrawHighScoreTable :6075-6195), driven step by step with no window;
/// music on a <see cref="FakeSoundBackend"/>, the game a stub, the quit hook a fake, the table a temp copy of
/// tests/data/HScore.ppp. Positions are the 2009 formulas over the manifest's bitmap sizes.
/// </summary>
public class MenuScreenTests
{
    private const int StepCap = 5000;

    private static StepInputState Idle => new(false, false, false, false, false, false, Vector2.Zero);

    /// <summary>A KeyDown in the menu: the named edges plus "any key" (frmSuitShoot.cs:6238).</summary>
    private static StepInputState Press(bool up = false, bool down = false, bool enter = false) =>
        Idle with
        {
            Keys = new KeyboardState() with { UpPressed = up, DownPressed = down, EnterPressed = enter, AnyPressed = true },
        };

    private static StepInputState Up => Press(up: true);

    private static StepInputState Down => Press(down: true);

    private static StepInputState Enter => Press(enter: true);

    private static StepInputState AnyKey => Press();

    /// <summary>A stand-in game screen that records its Enters and the steps it is updated on.</summary>
    private sealed class GameStub : IScreen<GameStep>
    {
        public List<int> Updates { get; } = new();

        public int Enters { get; private set; }

        public string Name => "GameStub";

        public void Enter() => Enters++;

        public void Update(GameStep step) => Updates.Add(step.Time.Step);

        public void Exit()
        {
        }
    }

    private sealed class FakeAppControl : IAppControl
    {
        public int QuitCalls { get; private set; }

        public void Quit() => QuitCalls++;
    }

    /// <summary>
    /// A MenuScreen over a fake sound backend, a counting toGame, a recording changeTo, a fake quit hook and a temp
    /// folder holding the table file; entered (directly, or through a ScreenManager when <c>managed</c>).
    /// </summary>
    private sealed class Rig
    {
        public FakeSoundBackend Fake { get; } = new();

        public SoundManager Sound { get; }

        public GameStub Game { get; } = new();

        public FakeAppControl App { get; } = new();

        public StepDrawList List { get; } = new();

        public MenuScreen Menu { get; }

        public ScreenManager<GameStep>? Screens { get; }

        public string TableFile { get; }

        public int ToGameCalls { get; private set; }

        public List<(int Step, IScreen<GameStep> Screen)> Changes { get; } = new();

        /// <summary>The number of the next step.</summary>
        public int N { get; private set; }

        /// <param name="copySample">Put a copy of tests/data/HScore.ppp in the folder first.</param>
        /// <param name="edit">Rewrites the copied text before the menu reads it.</param>
        /// <param name="managed">Run the menu and the game stub through a real ScreenManager.</param>
        public Rig(bool copySample = true, Func<string, string>? edit = null, bool managed = false)
        {
            TableFile = Path.Combine(HighScoreTableTests.TempFolder(), "HScore.ppp");
            if (copySample)
            {
                var text = File.ReadAllText(HighScoreTableTests.SamplePath);
                if (edit != null) text = edit(text);
                File.WriteAllText(TableFile, text);
            }

            var sound = new SoundManager(Fake);
            Sound = sound;
            SoundTable.LoadAll(sound, "/any", new StringWriter());
            var music = new MusicPlayer(sound);
            music.PlayLooping(SoundTable.Happy); // the title's music, still playing when the menu opens
            var rnd = new FastRandom(7);
            ScreenManager<GameStep>? screens = null;
            Menu = new MenuScreen(
                rnd,
                new EffectsModel(rnd),
                music,
                () =>
                {
                    ToGameCalls++;
                    return Game;
                },
                s =>
                {
                    Changes.Add((N, s));
                    screens?.ChangeTo(s);
                },
                App,
                TableFile);

            if (managed)
            {
                screens = new ScreenManager<GameStep>([Menu, Game]);
                Screens = screens;
                screens.Start();
            }
            else
            {
                Menu.Enter();
            }
        }

        public void Step(StepInputState input)
        {
            List.Clear();
            var step = new GameStep(input, new StepTime(N), List);
            if (Screens != null) Screens.Step(step);
            else Menu.Update(step);
            Sound.Update(FixedStepClock.StepSeconds); // after the screen, as SuitShootApp's step
            N++;
        }

        public void StepUntil(Func<bool> done)
        {
            while (!done())
            {
                Assert.True(N < StepCap, "the menu never got there");
                Step(Idle);
            }
        }

        /// <summary>Runs Idle steps until the options animation has finished (frmSuitShoot.cs:2430).</summary>
        public void FinishOptionsAnimation() => StepUntil(() => !Menu.BoolMainMenuNeedsOptionsAnimation);
    }

    // ---- Sizes and 2009 positions --------------------------------------------------------------------------------

    private static readonly TextureTable Table = AssetPathTests.LoadTable();

    private static int W(string tex) => Table.Resolve(tex).W;

    private static int H(string tex) => Table.Resolve(tex).H;

    private const int menuStartY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - 50; // frmSuitShoot.cs:767-768
    private const int menuHighScoreY = (GAMEHEIGHT + BOTTOMBARHEIGHT) / 2; // frmSuitShoot.cs:769
    private const int menuExitY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) + 50; // frmSuitShoot.cs:770

    /// <summary>A menu item drawn at its rest place x = GAMEWIDTH / 2 (:2322, :2361, :2399), as :5065-5079 draws it.</summary>
    private static ImageRequest Item(string tex, int y) =>
        new(tex, (GAMEWIDTH / 2) - (W(tex) / 2), y, W(tex), H(tex));

    [Fact]
    public void ManifestSizes_AreTheOnesMenuScreenHardCodes()
    {
        Assert.Equal((120, 18), (W("StartWhite"), H("StartWhite")));
        Assert.Equal((120, 18), (W("StartRed"), H("StartRed")));
        Assert.Equal((226, 18), (W("HighScoresWhite"), H("HighScoresWhite")));
        Assert.Equal((226, 18), (W("HighScoresRed"), H("HighScoresRed")));
        Assert.Equal((79, 18), (W("ExitWhite"), H("ExitWhite")));
        Assert.Equal((79, 18), (W("ExitRed"), H("ExitRed")));
        Assert.Equal((239, 321), (W("HighScoreFrame"), H("HighScoreFrame")));
        foreach (var full in new[] { "ShootSuit", "ShootSuitBorder", "tempInstructionScreen" })
        {
            Assert.Equal((300, 510), (W(full), H(full)));
        }
    }

    // ---- The high-score file on the first Update ------------------------------------------------------------------

    [Fact]
    public void FirstUpdate_ReadsTheTable_InFileOrder_AndLeavesAValidFileAlone()
    {
        var rig = new Rig();
        var before = File.ReadAllBytes(rig.TableFile);
        Assert.Equal(rig.TableFile, rig.Menu.HighScoreFile);
        Assert.All(rig.Menu.HighScoreNamesList, n => Assert.Equal("", n)); // nothing read on Enter

        rig.Step(Idle); // :2259-2292

        Assert.Equal(HighScoreTableTests.SampleNames, rig.Menu.HighScoreNamesList.ToArray());
        Assert.Equal(HighScoreTableTests.SampleScores, rig.Menu.HighScoreScoresList.ToArray());
        Assert.Equal(before, File.ReadAllBytes(rig.TableFile));
    }

    [Fact]
    public void FirstUpdate_MissingFile_IsCreatedAsTheBlankTable()
    {
        var rig = new Rig(copySample: false);
        Assert.False(File.Exists(rig.TableFile));

        rig.Step(Idle); // :2264-2271

        Assert.Equal(System.Text.Encoding.ASCII.GetBytes(HighScoreTableTests.BlankTableText), File.ReadAllBytes(rig.TableFile));
        Assert.All(rig.Menu.HighScoreNamesList, n => Assert.Equal("-----------", n));
        Assert.All(rig.Menu.HighScoreScoresList, s => Assert.Equal(0, s));
    }

    [Fact]
    public void FirstUpdate_OneChangedScore_IsRejected_AndRewrittenBlank()
    {
        var rig = new Rig(edit: t => t.Replace("****yeh 166370 353133", "****yeh 166371 353133"));
        Assert.Contains("166371", File.ReadAllText(rig.TableFile));

        rig.Step(Idle); // :2275-2287

        Assert.Equal(System.Text.Encoding.ASCII.GetBytes(HighScoreTableTests.BlankTableText), File.ReadAllBytes(rig.TableFile));
        Assert.All(rig.Menu.HighScoreNamesList, n => Assert.Equal("-----------", n));
        Assert.All(rig.Menu.HighScoreScoresList, s => Assert.Equal(0, s));
    }

    // ---- Options animation and selection ------------------------------------------------------------------------

    [Fact]
    public void OptionsAnimation_ItemsComeInFromMinus200_DownIsForcedBackTo0_ThenTheFlagClears()
    {
        var rig = new Rig();
        Assert.True(rig.Menu.BoolMainMenuNeedsOptionsAnimation); // :6621
        Assert.Equal(-200, rig.Menu.StartXPosition); // :1450
        Assert.Equal(-200, rig.Menu.HighScoreXPosition); // :1451
        Assert.Equal(-200, rig.Menu.ExitXPosition); // :1452

        rig.Step(Idle);
        Assert.Equal(-200 + (3 * new StepTime(0).Ms), rig.Menu.StartXPosition); // :2318
        Assert.Equal(-200, rig.Menu.HighScoreXPosition);

        // While the animation runs the draw forces the selection back to Start (:5062).
        rig.Step(Down);
        Assert.True(rig.Menu.BoolMainMenuNeedsOptionsAnimation);
        Assert.Equal(0, rig.Menu.NumOptionSelected);
        Assert.Contains(rig.List.Requests, r => r is ImageRequest { Tex: "StartRed" });
        Assert.DoesNotContain(rig.List.Requests, r => r is ImageRequest { Tex: "HighScoresRed" });

        rig.FinishOptionsAnimation(); // :2430
        Assert.Equal(GAMEWIDTH / 2, rig.Menu.StartXPosition);
        Assert.Equal(GAMEWIDTH / 2, rig.Menu.HighScoreXPosition);
        Assert.Equal(GAMEWIDTH / 2, rig.Menu.ExitXPosition);
        Assert.Equal(0, rig.Menu.NumOptionSelected);
    }

    [Fact]
    public void AfterTheAnimation_DownTwice_SelectsExit_DrawnRedAtThe2009Place()
    {
        var rig = new Rig();
        rig.FinishOptionsAnimation();

        rig.Step(Down);
        Assert.Equal(1, rig.Menu.NumOptionSelected);
        rig.Step(Down);
        Assert.Equal(2, rig.Menu.NumOptionSelected);

        var images = rig.List.Requests.OfType<ImageRequest>().ToList();
        // ExitX − bmpExitRed.Width / 2 with int division: 150 − 79 / 2 = 111 (:5079).
        Assert.Equal(new ImageRequest("ExitRed", 111, 305, 79, 18), Item("ExitRed", menuExitY));
        Assert.Contains(Item("ExitRed", menuExitY), images); // :5079
        Assert.Contains(new ImageRequest("StartWhite", 90, 205, 120, 18), images); // :5065
        Assert.Equal(new ImageRequest("StartWhite", 90, 205, 120, 18), Item("StartWhite", menuStartY));
        Assert.Contains(new ImageRequest("HighScoresWhite", 37, 255, 226, 18), images); // :5066
        Assert.Equal(new ImageRequest("HighScoresWhite", 37, 255, 226, 18), Item("HighScoresWhite", menuHighScoreY));
        Assert.DoesNotContain(images, r => r.Tex is "StartRed" or "HighScoresRed" or "ExitWhite");
        Assert.DoesNotContain(images, r => r.Tex.Contains("_opaque", StringComparison.Ordinal));

        // The border (:5052) before the title words (:5059).
        int border = images.IndexOf(new ImageRequest("ShootSuitBorder", 0, 0, 300, 510));
        int title = images.IndexOf(new ImageRequest("ShootSuit", 0, 0, 300, 510));
        Assert.True(border >= 0 && title > border);

        // Down from 2 wraps to 0 (:6283); Up from 0 wraps to 2 (:6258).
        rig.Step(Down);
        Assert.Equal(0, rig.Menu.NumOptionSelected);
        Assert.Contains(Item("StartRed", menuStartY), rig.List.Requests);
        rig.Step(Up);
        Assert.Equal(2, rig.Menu.NumOptionSelected);
        Assert.Contains(Item("ExitRed", menuExitY), rig.List.Requests);
        rig.Step(Up);
        Assert.Equal(1, rig.Menu.NumOptionSelected);
        Assert.Contains(Item("HighScoresRed", menuHighScoreY), rig.List.Requests);
    }

    // ---- Start: instructions, then the game -------------------------------------------------------------------------

    /// <summary>Runs the Start path up to the step that asks for the game; returns that step's number.</summary>
    private static int RunStartToGame(Rig rig)
    {
        rig.FinishOptionsAnimation();
        Assert.Equal(0, rig.Menu.NumOptionSelected);

        rig.Step(Enter); // :6313-6318
        Assert.True(rig.Menu.BoolFadingToBlack);
        Assert.Equal(OUT, rig.Menu.FadeDirection);
        Assert.Equal(MenuScreen.menuMAIN, rig.Menu.NumCurrentMenu);
        Assert.DoesNotContain("Stop:happy", rig.Fake.Calls);

        // Fade out, then the instruction screen (:2437-2443).
        rig.StepUntil(() => rig.Menu.NumCurrentMenu == MenuScreen.menuGAME);
        Assert.Contains(new ImageRequest("tempInstructionScreen", 0, 0, 300, 510), rig.List.Requests); // :5085
        Assert.DoesNotContain(rig.List.Requests, r => r is ImageRequest { Tex: "ShootSuitBorder" }); // :5052

        // The IN fade (:2447-2455) runs to the end; idle, nothing leaves.
        rig.StepUntil(() => rig.Menu.FadeDirection == IN && rig.Menu.BoolFadeComplete);
        for (int i = 0; i < 120; i++) rig.Step(Idle);
        Assert.Empty(rig.Changes);
        Assert.Equal(0, rig.ToGameCalls);
        Assert.DoesNotContain("Stop:happy", rig.Fake.Calls);
        Assert.Contains(new ImageRequest("tempInstructionScreen", 0, 0, 300, 510), rig.List.Requests);

        // Any key (:6238-6241): the OUT fade (:2469-2476), then the game (:2459-2467).
        rig.Step(Enter);
        Assert.Equal(OUT, rig.Menu.FadeDirection);
        while (rig.Changes.Count == 0)
        {
            Assert.True(rig.N < StepCap, "the menu never asked for the game");
            Assert.DoesNotContain("Stop:happy", rig.Fake.Calls);
            rig.Step(Idle);
        }

        return rig.N - 1;
    }

    [Fact]
    public void EnterOnStart_FadesToTheInstructions_ThenAnyKey_FadesHappyOutAndAsksForTheGameOnce()
    {
        var rig = new Rig();
        int n = RunStartToGame(rig);

        // :2466 HP.Stop() became a 500 ms fade (decision 3bd9959d): not stopped on that step, ramping down from 1.
        Assert.DoesNotContain("Stop:happy", rig.Fake.Calls);
        Assert.True(rig.Sound.IsFading(SoundTable.Happy));
        Assert.Equal(1, rig.ToGameCalls);
        Assert.Equal(new[] { (n, (IScreen<GameStep>)rig.Game) }, rig.Changes);

        // Without a manager the menu keeps running; it never asks again (the _leaving guard).
        for (int i = 0; i < 200; i++) rig.Step(i % 2 == 0 ? Idle : Enter);
        Assert.Equal(1, rig.ToGameCalls);
        Assert.Single(rig.Changes);
        Assert.Equal(1, rig.Fake.Calls.Count(c => c == "Stop:happy"));
    }

    [Fact]
    public void Start_HappyIsStoppedOnlyAfterItsFadeReachedZero_500MsLater()
    {
        var rig = new Rig();
        int n = RunStartToGame(rig);
        Assert.DoesNotContain("Stop:happy", rig.Fake.Calls); // not on the Start step itself

        // 500 ms of 1/60 s steps is 30 Sound.Updates; step n ran the first, so the stop comes on step n + 29.
        int stepsToStop = (int)Math.Round(SoundTable.MusicFadeOutMs / 1000f / FixedStepClock.StepSeconds);
        Assert.Equal(30, stepsToStop);
        while (rig.N < n + stepsToStop - 1)
        {
            rig.Step(Idle);
            Assert.DoesNotContain("Stop:happy", rig.Fake.Calls);
            Assert.True(rig.Fake.Volumes[SoundTable.Happy] > 0f, "happy reached 0 early");
        }

        rig.Step(Idle); // step n + 29
        Assert.Equal(1, rig.Fake.Calls.Count(c => c == "Stop:happy"));

        // The last volume sent before the stop is 0, and every volume sent on the way was within 0..1.
        int stop = rig.Fake.Calls.IndexOf("Stop:happy");
        int lastVolume = rig.Fake.Calls.LastIndexOf("SetVolume:happy");
        Assert.True(lastVolume >= 0 && lastVolume < stop);
        Assert.Equal(0f, rig.Fake.Volumes[SoundTable.Happy]);
        Assert.All(rig.Fake.VolumeLog.Where(v => v.Name == SoundTable.Happy),
            v => Assert.InRange(v.Volume, 0f, SoundTable.HappyTargetVolume));
        Assert.False(rig.Sound.IsFading(SoundTable.Happy));
    }

    [Fact]
    public void EnterOnStart_ThroughScreenManager_GameIsCurrentAfterThatStep_AndFirstUpdatedOnTheNext()
    {
        var rig = new Rig(managed: true);
        Assert.Same(rig.Menu, rig.Screens!.Current);

        int n = RunStartToGame(rig);

        Assert.Same(rig.Game, rig.Screens.Current);
        Assert.Equal(1, rig.Game.Enters);
        Assert.Empty(rig.Game.Updates);
        Assert.DoesNotContain("Stop:happy", rig.Fake.Calls); // fading out (decision 3bd9959d), not cut
        Assert.True(rig.Sound.IsFading(SoundTable.Happy));

        rig.Step(Idle);
        Assert.Equal(new[] { n + 1 }, rig.Game.Updates);
        Assert.Equal(1, rig.ToGameCalls);
    }

    // ---- Exit ---------------------------------------------------------------------------------------------------------

    [Fact]
    public void EnterOnExit_CallsQuitOnce_AndAsksForNoScreen()
    {
        var rig = new Rig();
        rig.FinishOptionsAnimation();
        rig.Step(Down);
        rig.Step(Down);
        Assert.Equal(0, rig.App.QuitCalls);

        rig.Step(Enter); // :6329-6334

        Assert.Equal(1, rig.App.QuitCalls);
        Assert.Empty(rig.Changes);
        Assert.Equal(0, rig.ToGameCalls);
    }

    // ---- High scores ------------------------------------------------------------------------------------------------

    [Fact]
    public void HighScores_ItemsLeave_TableSlidesIn_TenRowsOverTheFrame_ThenAnyKeyReturnsToTheMenu()
    {
        var rig = new Rig();
        rig.FinishOptionsAnimation();
        rig.Step(Down);
        Assert.Equal(1, rig.Menu.NumOptionSelected);

        rig.Step(Enter); // :6321-6325
        Assert.Equal(MenuScreen.menuHIGHSCORES, rig.Menu.NumCurrentMenu);
        Assert.False(rig.Menu.BoolMainMenuNeedsOptionsAnimation);

        // The items leave (:2481-2491), High Scores in red (:5096-5098).
        while (!rig.Menu.BoolTransistionComplete)
        {
            Assert.Contains(rig.List.Requests, r => r is ImageRequest { Tex: "HighScoresRed" });
            Assert.Contains(rig.List.Requests, r => r is ImageRequest { Tex: "StartWhite" });
            Assert.Contains(rig.List.Requests, r => r is ImageRequest { Tex: "ExitWhite" });
            Assert.True(rig.N < StepCap);
            rig.Step(Idle);
        }

        // The table slides in to GAMEWIDTH / 2 (:2495-2503).
        rig.StepUntil(() => rig.Menu.BoolTableInComplete);
        Assert.Equal(GAMEWIDTH / 2, rig.Menu.HighScoreTableXPosition);

        var requests = rig.List.Requests;
        int fw = W("HighScoreFrame"), fh = H("HighScoreFrame");
        int tableY = (GAMEHEIGHT / 2) + 30; // :808
        var frame = new ImageRequest("HighScoreFrame", (GAMEWIDTH / 2) - (fw / 2), tableY - (fh / 2), fw - 3, fh); // :6083-6084
        Assert.Equal(new ImageRequest("HighScoreFrame", 31, 95, 236, 321), frame);
        int frameAt = requests.ToList().IndexOf(frame);
        Assert.True(frameAt >= 0, "the frame is drawn");

        int left = (GAMEWIDTH / 2) - (fw / 2); // :6090
        int top = -30 + tableY - (fh / 2); // hsYAdjust + HighScoreTableY − Height / 2, :6090
        var strings = requests.Skip(frameAt + 1).OfType<StringRequest>().ToList();
        Assert.All(strings, s => Assert.Equal(GameFont.HighScoreTable, s.Font));

        // Headers in Cyan at y = 119 (:6089-6096).
        var cyan = Argb.FromArgb(255, 0, 255, 255);
        Assert.Equal(119, top + (2 * 27));
        Assert.Contains(new StringRequest(GameFont.HighScoreTable, "#", cyan, left + 7, 119), strings);
        Assert.Contains(new StringRequest(GameFont.HighScoreTable, "Name", cyan, left + 28, 119), strings);
        Assert.Contains(new StringRequest(GameFont.HighScoreTable, "Score", cyan, left + 142, 119), strings);

        string[] scores = ["166,370", "158,800", "126,030", "111,490", "77,440", "55,340", "50,930", "41,420", "41,310", "33,580"];
        var darkCyan = Argb.FromArgb(255, 0, 139, 139);
        // The names column (x = 59, the "Name" header shares it at y = 119).
        var names = strings.Where(s => s.X == 59 && s.Y >= 146).ToList();
        Assert.Equal(left + 28, 59);
        Assert.Equal(HighScoreTableTests.SampleNames, names.Select(s => s.Text).ToArray());
        for (int i = 0; i < 10; i++)
        {
            float y = 146 + (27 * i);
            Assert.Equal((float)(top + ((3 + i) * 27)), y); // :6158
            Assert.Equal(y, names[i].Y);
            var colour = names[i].Colour;
            if (i == 0)
            {
                // The TopScoreColour ramp (:6104-6123): (255, (int)c, (int)(255.0 − c), 0); both casts truncate, so
                // R + G is 255 for a whole c and 254 for a fractional one (c moves by Ms · 1.3).
                Assert.Equal(255, colour.A);
                Assert.InRange(colour.R + colour.G, 254, 255);
                Assert.True(colour.R > 0, "the ramp has moved off red 0 since the table opened");
                Assert.Equal(0, colour.B);
            }
            else
            {
                Assert.Equal(darkCyan, colour); // :6184-6191
            }

            Assert.Contains(new StringRequest(GameFont.HighScoreTable, scores[i], colour, 173, y), strings); // :6163, :6190
            Assert.Contains(new StringRequest(GameFont.HighScoreTable, (i + 1).ToString(), colour, 38, y), strings); // :6157, :6184
        }

        Assert.Equal(left + 142, 173);
        Assert.Equal(left + 7, 38);

        // Any key (:6238-6241): the table slides out, and past −500 the main menu is back with the options animation
        // on (:2505-2516).
        rig.Step(AnyKey);
        Assert.True(rig.Menu.HighScoreTableXPosition < GAMEWIDTH / 2);
        rig.StepUntil(() => rig.Menu.NumCurrentMenu == MenuScreen.menuMAIN);
        Assert.True(rig.Menu.HighScoreTableXPosition < -500);
        Assert.True(rig.Menu.BoolMainMenuNeedsOptionsAnimation);

        rig.FinishOptionsAnimation();
        Assert.Equal(GAMEWIDTH / 2, rig.Menu.StartXPosition);
        Assert.Equal(GAMEWIDTH / 2, rig.Menu.ExitXPosition);
        Assert.Empty(rig.Changes);
    }
}
