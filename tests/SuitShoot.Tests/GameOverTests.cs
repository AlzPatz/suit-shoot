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
/// <see cref="GameScreen"/>'s game over (frmSuitShoot.cs:1781-1910, :1681-1713), name entry (KeyPress :6637-6653,
/// KeyUp :6379-6402), retry or quit (KeyDown :6215-6234) and its draw (:5972-6049, DrawHighScoreTable :6075-6195),
/// driven step by step with no window: music on a <see cref="FakeSoundBackend"/>, the table a temp copy of
/// tests/data/HScore.ppp, the seams recorded, optionally under a real <see cref="ScreenManager{TStep}"/>. Step numbers
/// are computed from <see cref="StepTime.Ms"/> with the screen's own arithmetic, never hand-rounded.
/// </summary>
public class GameOverTests
{
    private const int StepCap = 5000;

    private static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    private static readonly Argb DarkCyan = Argb.FromArgb(0, 139, 139); // Brushes.DarkCyan (:6145)
    private static readonly Argb Cyan = Argb.FromArgb(0, 255, 255); // Brushes.Cyan (:5992)
    private static readonly Argb Yellow = Argb.FromArgb(255, 255, 0); // Brushes.Yellow (:5995)
    private static readonly Argb Red = Argb.FromArgb(255, 0, 0); // Brushes.Red (:6012)

    /// <summary>The 2009 table with every MaxNumberOfEnemies 0, so no suit spawns (as GameModelTests).</summary>
    private static StageProperties[] NoSpawn()
    {
        var stages = StageTable.SetUpGameProperties();
        for (var i = 0; i < stages.Length; i++) stages[i].MaxNumberOfEnemies = 0;
        return stages;
    }

    private static StepInputState Idle => new(false, false, false, false, false, false, Vector2.Zero);

    /// <summary>A step with the given key edges and typed characters (each is a KeyDown, so AnyPressed too).</summary>
    private static StepInputState Key(
        string? typed = null, bool backspace = false, bool enter = false, bool escape = false, bool q = false) =>
        Idle with
        {
            Keys = new KeyboardState() with
            {
                Typed = typed,
                BackspacePressed = backspace,
                EnterPressed = enter,
                EscapePressed = escape,
                QPressed = q,
                AnyPressed = true,
            },
        };

    /// <summary>
    /// A GameScreen over a fake sound backend, a temp copy of the sample table, recording toTitle / toGame /
    /// changeTo seams (toGame and toTitle make real new screens), entered directly or through a ScreenManager.
    /// </summary>
    private sealed class Rig
    {
        public FakeSoundBackend Fake { get; } = new();

        /// <summary>Not updated by <see cref="Step"/>; a test advances its fades by hand.</summary>
        public SoundManager Sound { get; }

        public StepDrawList List { get; } = new();

        public GameScreen Screen { get; }

        public ScreenManager<GameStep>? Screens { get; }

        public string TableFile { get; }

        public byte[] TableBytesBefore { get; }

        public List<(int Step, IScreen<GameStep> Screen)> Changes { get; } = new();

        public List<GameScreen> GamesMade { get; } = new();

        public List<TitleScreen> TitlesMade { get; } = new();

        /// <summary>Every string drawn by any step so far.</summary>
        public List<StringRequest> AllStrings { get; } = new();

        /// <summary>The number of the next step.</summary>
        public int N { get; private set; }

        public Rig(bool managed = false, DebugSettings? debug = null)
        {
            var debugSettings = debug ?? DebugSettings.Off;
            TableFile = Path.Combine(HighScoreTableTests.TempFolder(), "HScore.ppp");
            File.Copy(HighScoreTableTests.SamplePath, TableFile);
            TableBytesBefore = File.ReadAllBytes(TableFile);

            var sound = new SoundManager(Fake);
            Sound = sound;
            SoundTable.LoadAll(sound, "/any", new StringWriter());
            var music = new MusicPlayer(sound);
            var rnd = new FastRandom(7);
            ScreenManager<GameStep>? screens = null;

            void ChangeTo(IScreen<GameStep> s)
            {
                Changes.Add((N, s));
                screens?.ChangeTo(s);
            }

            IScreen<GameStep> MakeTitle()
            {
                var t = new TitleScreen(rnd, new EffectsModel(rnd), music,
                    () => throw new InvalidOperationException("the title never reaches the menu in these tests"), ChangeTo);
                TitlesMade.Add(t);
                return t;
            }

            GameScreen Make() => new GameScreen(
                new GameModel(rnd, NoSpawn()), new EffectsModel(rnd), Fonts, music, debugSettings,
                MakeTitle, MakeGame, ChangeTo, TableFile);

            IScreen<GameStep> MakeGame()
            {
                var g = Make();
                GamesMade.Add(g);
                return g;
            }

            Screen = Make();
            if (managed)
            {
                screens = new ScreenManager<GameStep>([Screen]);
                Screens = screens;
                screens.Start();
            }
            else
            {
                Screen.Enter();
            }
        }

        public void Step(StepInputState input)
        {
            List.Clear();
            var step = new GameStep(input, new StepTime(N), List);
            if (Screens != null) Screens.Step(step);
            else Screen.Update(step);
            AllStrings.AddRange(List.Requests.OfType<StringRequest>());
            N++;
        }

        /// <summary>Idle steps until the next step to run is <paramref name="n"/>.</summary>
        public void StepTo(int n)
        {
            Assert.True(N <= n, $"already past step {n}");
            while (N < n) Step(Idle);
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

    // ---- Timeline (the screen's own arithmetic over StepTime.Ms) -----------------------------------------------------

    private static int Ms(int n) => new StepTime(n).Ms;

    /// <summary>The step the death pause ends on: countWaitAfterDeath (reset on the latch step) += Ms until it is
    /// &gt; timeToWaitAfterDeath (frmSuitShoot.cs:1786, :1794-1795).</summary>
    private static int PauseEndStep(int latchStep)
    {
        int countWaitAfterDeath = 0;
        for (int n = latchStep; ; n++)
        {
            countWaitAfterDeath += Ms(n);
            if (countWaitAfterDeath > GameScreen.timeToWaitAfterDeath) return n;
        }
    }

    /// <summary>The step the Grating finishes opening: countGratingOpen += 0.005·Ms until &gt; 1.0 (:1850-1851).</summary>
    private static int GratingOpenStep(int firstStep)
    {
        double countGratingOpen = 0.0;
        for (int n = firstStep; ; n++)
        {
            countGratingOpen += 0.005 * Ms(n);
            if (countGratingOpen > 1.0) return n;
        }
    }

    /// <summary>The step a fade started on <paramref name="startStep"/> completes: += fadeSpeed·Ms until &gt; 255
    /// (:2033-2037).</summary>
    private static int FadeCompleteStep(int startStep)
    {
        double doublefadeAlphaCount = 0.0;
        for (int n = startStep; ; n++)
        {
            doublefadeAlphaCount += fadeSpeed * 1.0 * Ms(n);
            if (doublefadeAlphaCount > 255.0) return n;
        }
    }

    /// <summary>
    /// Ends the game with <paramref name="score"/>: EndOfGame, then one step, whose GameModel.Step sets GAME_Over and
    /// boolJustGameOver (:2138-2146). Returns the next step, the one that latches boolJustGameOver (:1783-1790).
    /// </summary>
    private static int GameOver(Rig rig, int score)
    {
        rig.Screen.Game.PlayerScore = score;
        rig.Screen.Game.Player.EndOfGame();
        rig.Step(Idle);
        Assert.True(rig.Screen.Game.GAME_Over);
        Assert.True(rig.Screen.Game.boolJustGameOver);
        return rig.N;
    }

    /// <summary>Game over with <paramref name="score"/>, through the pause, to the open Grating (name entry).</summary>
    private static void ToNameEntry(Rig rig, int score)
    {
        int latch = GameOver(rig, score);
        int pauseEnd = PauseEndStep(latch);
        rig.StepTo(GratingOpenStep(pauseEnd) + 1);
        Assert.True(rig.Screen.BoolHaveHighScore);
        Assert.True(rig.Screen.BoolFinishedGratingOpenAnitmation);
        Assert.False(rig.Screen.BoolAtEnd);
        Assert.Equal("", rig.Screen.HighscoreNAME);
    }

    /// <summary>Name entry with "abd" + Enter, then the steps until the Grating has closed (boolAtEnd, :1840).</summary>
    private static void EnterAbdToTable(Rig rig)
    {
        ToNameEntry(rig, 130000);
        rig.Step(Key(typed: "abd"));
        rig.Step(Key(enter: true));
        Assert.True(rig.Screen.BoolNameComplete);
        rig.StepUntil(() => rig.Screen.BoolAtEnd);
    }

    // ---- Name entry ------------------------------------------------------------------------------------------------

    [Fact]
    public void NameEntry_EmptyEnterDoesNothing_AbcBackspaceD_IsAbd_EnterConfirms()
    {
        var rig = new Rig();
        ToNameEntry(rig, 130000);

        // Enter with an empty name does not confirm (:6390, Length > 0).
        rig.Step(Key(enter: true));
        Assert.False(rig.Screen.BoolNameComplete);
        Assert.Equal("", rig.Screen.HighscoreNAME);

        rig.Step(Key(typed: "a"));
        rig.Step(Key(typed: "bc")); // two characters in one step: two KeyPresses (:6604)
        Assert.Equal("abc", rig.Screen.HighscoreNAME);

        rig.Step(Key(backspace: true)); // :6381-6385
        Assert.Equal("ab", rig.Screen.HighscoreNAME);

        rig.Step(Key(typed: "d"));
        Assert.Equal("abd", rig.Screen.HighscoreNAME);
        Assert.True(rig.Screen.BoolLastPressWorked); // :6643
        Assert.False(rig.Screen.BoolNameComplete);

        // The name is drawn in Red, centred, in the box (:6012-6013).
        Assert.Contains(rig.List.Requests.OfType<StringRequest>(),
            s => s is { Font: GameFont.EnterName, Text: "abd" } && s.Colour == Red && s.Y == (GAMEHEIGHT / 2) + 23);

        rig.Step(Key(enter: true)); // :6390-6392
        Assert.True(rig.Screen.BoolNameComplete);
        Assert.Equal("abd", rig.Screen.HighscoreNAME);

        // Once confirmed, typing changes nothing (:6638, !boolNameComplete).
        rig.Step(Key(typed: "x", backspace: true));
        Assert.Equal("abd", rig.Screen.HighscoreNAME);
    }

    [Fact]
    public void NameEntry_TenthCharacterIsRefused_BoolLastPressWorkedFalse()
    {
        var rig = new Rig();
        ToNameEntry(rig, 130000);

        rig.Step(Key(typed: "abcdefghi"));
        Assert.Equal("abcdefghi", rig.Screen.HighscoreNAME); // maxNumberCharactersInName 9 (:838)
        Assert.True(rig.Screen.BoolLastPressWorked);

        rig.Step(Key(typed: "j")); // :6641, :6650
        Assert.Equal("abcdefghi", rig.Screen.HighscoreNAME);
        Assert.False(rig.Screen.BoolLastPressWorked);

        // Backspace at a full name removes one character (no '\b' was typed; README "Porting notes").
        rig.Step(Key(backspace: true));
        Assert.Equal("abcdefgh", rig.Screen.HighscoreNAME);
    }

    [Fact]
    public void NameEntry_TypingBeforeTheGratingHasOpened_IsIgnored()
    {
        var rig = new Rig();
        int pauseEnd = PauseEndStep(GameOver(rig, 130000));
        rig.StepTo(pauseEnd + 1);
        Assert.True(rig.Screen.BoolHaveHighScore);
        Assert.False(rig.Screen.BoolFinishedGratingOpenAnitmation);

        rig.Step(Key(typed: "z")); // :6638 needs boolFinishedGratingOpenAnitmation
        Assert.Equal("", rig.Screen.HighscoreNAME);

        // The opening Grating is drawn scaled about (150, 225) (:5978-5980), smaller than 180×100.
        var grating = Assert.Single(rig.List.Requests.OfType<ImageRequest>(), r => r.Tex == "Grating");
        Assert.True(grating.W > 0 && grating.W < 180);
    }

    // ---- The whole game-over flow ----------------------------------------------------------------------------------

    [Fact]
    public void QualifyingScore_PauseGratingNameEntry_WritesTheTable_ThenEnterRetriesIntoANewGameScreen()
    {
        var rig = new Rig(managed: true);
        int latch = GameOver(rig, 130000);

        // The pause after death (:1792-1826): still pausing on the step before its end, over on its end step.
        int pauseEnd = PauseEndStep(latch);
        rig.StepTo(pauseEnd);
        Assert.True(rig.Screen.BoolPausingAfterDeath);
        Assert.False(rig.Screen.BoolHaveHighScore);
        rig.Step(Idle); // pauseEnd
        Assert.False(rig.Screen.BoolPausingAfterDeath);
        Assert.True(rig.Screen.BoolHaveHighScore); // :1808-1810
        Assert.Equal(3, rig.Screen.HighscorePosition); // :1807
        Assert.False(rig.Screen.BoolAtEnd);

        // The Grating opens (:1848-1856) on the computed step, then the name entry is drawn (:5986-6013).
        int open = GratingOpenStep(pauseEnd);
        rig.StepTo(open);
        Assert.False(rig.Screen.BoolFinishedGratingOpenAnitmation);
        rig.Step(Idle); // open
        Assert.True(rig.Screen.BoolFinishedGratingOpenAnitmation);
        var strings = rig.List.Requests.OfType<StringRequest>().ToList();
        Assert.Contains(new ImageRequest("Grating", 60, 175, 180, 100), rig.List.Requests); // (150 − 90, 225 − 50)
        Assert.Contains(strings, s => s is { Font: GameFont.EnterName, Text: "New High Score!" } && s.Colour == Cyan);
        Assert.Contains(strings, s => s is { Font: GameFont.EnterName, Text: "3rd" } && s.Colour == Yellow);
        Assert.Contains(strings, s => s is { Font: GameFont.EnterName, Text: "Enter Name" } && s.Colour == Cyan);
        Assert.Equal(4, rig.List.Requests.OfType<LineRequest>().Count()); // the DarkGray box outline (:6007-6010)

        // "abd" + Enter; the Grating closes (:1831-1844), then boolAtEnd inserts and writes (:1859-1877).
        rig.Step(Key(typed: "abd"));
        rig.Step(Key(enter: true));
        Assert.True(rig.Screen.BoolNameComplete);
        Assert.Equal(rig.TableBytesBefore, File.ReadAllBytes(rig.TableFile)); // not written yet
        rig.StepUntil(() => rig.Screen.BoolAtEnd);
        int atEnd = rig.N - 1;

        var table = new HighScoreTable();
        var names = new string[HighScoreTable.NumberOfHighScoresInTable];
        var scores = new int[HighScoreTable.NumberOfHighScoresInTable];
        var codes = new int[HighScoreTable.NumberOfHighScoresInTable];
        table.ReadHighScoreTableToArrays(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable, rig.TableFile);
        Assert.Equal("abd", names[2]);
        Assert.Equal(130000, scores[2]);
        Assert.Equal(new[] { 166370, 158800, 130000, 126030, 111490, 77440, 55340, 50930, 41420, 41310 }, scores);
        Assert.True(table.ValidateTable(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable));
        Assert.Contains("\r\nabd 130000 " + codes[2] + "\r\n", File.ReadAllText(rig.TableFile));

        // The table is drawn with the endgame shade (:6079-6080) and the new row in the colour ramp (:6170-6181);
        // the other rows in DarkCyan; no name entry any more.
        var drawn = rig.List.Requests.OfType<StringRequest>().ToList();
        Assert.Contains(new FillRectangleRequest(Argb.FromArgb(190, 0, 0, 0), 0, TOPBARHEIGHT, GAMEWIDTH, GAMEHEIGHT - BOTTOMBARHEIGHT),
            rig.List.Requests);
        var abd = Assert.Single(drawn, s => s is { Font: GameFont.HighScoreTable, Text: "abd" });
        Assert.NotEqual(DarkCyan, abd.Colour);
        // The ramp's first draw (:6104-6123): TopScoreColourCount = 0 + Ms·1.3, brush (count, 255 − count, 0).
        double topScoreColourCount = 0 + (Ms(atEnd) * 1.3);
        Assert.Equal(Argb.FromArgb(255, (int)topScoreColourCount, (int)(255.0 - topScoreColourCount), 0), abd.Colour);
        Assert.Equal(abd.Colour, Assert.Single(drawn, s => s is { Font: GameFont.HighScoreTable, Text: "130,000" }).Colour);
        Assert.Equal(DarkCyan, Assert.Single(drawn, s => s is { Font: GameFont.HighScoreTable, Text: "****yeh" }).Colour);
        Assert.Equal(DarkCyan, Assert.Single(drawn, s => s is { Font: GameFont.HighScoreTable, Text: "supern00b" }).Colour);
        Assert.DoesNotContain(drawn, s => s.Text == "Enter Name");
        Assert.Empty(rig.Changes);

        // Enter at the table (:6227-6233): the fade out (:1683-1692), then a new game (:1700-1705).
        int enter = rig.N;
        rig.Step(Key(enter: true));
        Assert.True(rig.Screen.Boolretry);
        Assert.True(rig.Screen.BoolFadingToBlack);
        Assert.Equal(OUT, rig.Screen.FadeDirection);
        int fadeDone = FadeCompleteStep(enter);
        rig.StepTo(fadeDone + 1);
        Assert.True(rig.Screen.BoolFadeComplete);
        Assert.Empty(rig.Changes);
        Assert.Same(rig.Screen, rig.Screens!.Current);

        rig.Step(Idle); // fadeDone + 1: :1697 sees the finished fade
        var change = Assert.Single(rig.Changes);
        Assert.Equal(fadeDone + 1, change.Step);
        var next = Assert.IsType<GameScreen>(change.Screen);
        Assert.NotSame(rig.Screen, next);
        Assert.Same(Assert.Single(rig.GamesMade), next);
        Assert.Empty(rig.TitlesMade);
        Assert.Same(next, rig.Screens.Current);
        Assert.False(next.Game.GAME_Over);
    }

    [Theory]
    [InlineData(true, false, false)] // Escape (:6219)
    [InlineData(false, true, false)] // Q (:6219)
    [InlineData(true, false, true)] // Escape (:6219) with SUITSHOOT_DEBUG=1: the :6356-6364 test key doesn't change the quit
    [InlineData(false, true, true)] // Q (:6219) with SUITSHOOT_DEBUG=1
    public void QualifyingScore_EscOrQAtTheTable_AfterTheFadeANewTitleScreenIsCurrent(bool escape, bool q, bool debug)
    {
        var rig = new Rig(managed: true, debug: debug ? new DebugSettings { Enabled = true } : DebugSettings.Off);
        EnterAbdToTable(rig);
        Assert.Empty(rig.Changes);

        int quit = rig.N;
        rig.Step(Key(escape: escape, q: q));
        Assert.False(rig.Screen.Boolretry);
        Assert.True(rig.Screen.BoolFadingToBlack);

        // A second choice while fading is ignored (boolEntryMade, :6217).
        rig.Step(Key(enter: true));
        Assert.False(rig.Screen.Boolretry);

        int fadeDone = FadeCompleteStep(quit);
        rig.StepTo(fadeDone + 1);
        Assert.Empty(rig.Changes);
        int gitStops = rig.Fake.Calls.Count(c => c == "Stop:git");
        rig.Step(Idle);

        var change = Assert.Single(rig.Changes);
        var title = Assert.IsType<TitleScreen>(change.Screen);
        Assert.Same(Assert.Single(rig.TitlesMade), title);
        Assert.Empty(rig.GamesMade);
        Assert.Same(title, rig.Screens!.Current);
        // TitleScreen.Enter (:2547) fades git out (decision 3bd9959d) instead of stopping it at once; it stops when the
        // 500 ms ramp (30 updates of 1/60 s) reaches 0.
        Assert.Equal(gitStops, rig.Fake.Calls.Count(c => c == "Stop:git"));
        Assert.True(rig.Sound.IsFading(SoundTable.Git));
        for (int i = 0; i < 29; i++) rig.Sound.Update(FixedStepClock.StepSeconds);
        Assert.Equal(gitStops, rig.Fake.Calls.Count(c => c == "Stop:git"));
        rig.Sound.Update(FixedStepClock.StepSeconds);
        Assert.Equal(gitStops + 1, rig.Fake.Calls.Count(c => c == "Stop:git"));
        Assert.Equal(0f, rig.Fake.Volumes[SoundTable.Git]);
    }

    [Fact]
    public void QualifyingScore_WithoutAManager_AsksOnlyOnce()
    {
        var rig = new Rig();
        EnterAbdToTable(rig);
        int enter = rig.N;
        rig.Step(Key(enter: true));
        rig.StepTo(FadeCompleteStep(enter) + 2);
        for (int i = 0; i < 100; i++) rig.Step(i % 2 == 0 ? Idle : Key(enter: true, escape: true));

        var change = Assert.Single(rig.Changes);
        Assert.Same(Assert.Single(rig.GamesMade), change.Screen);
    }

    [Fact]
    public void ScoreBelowTheTable_SkipsNameEntry_StraightToTheTable_FileUnchanged_EnterRetries()
    {
        var rig = new Rig();
        int latch = GameOver(rig, 1000); // below the last row, 33580
        int pauseEnd = PauseEndStep(latch);
        rig.StepTo(pauseEnd);
        Assert.False(rig.Screen.BoolAtEnd);
        rig.Step(Idle); // pauseEnd

        // :1807-1822: position 11, no high score, straight to the table.
        Assert.Equal(11, rig.Screen.HighscorePosition);
        Assert.False(rig.Screen.BoolHaveHighScore);
        Assert.True(rig.Screen.BoolAtEnd);
        var drawn = rig.List.Requests.OfType<StringRequest>().ToList();
        Assert.Contains(drawn, s => s is { Font: GameFont.Retry } && s.Text.StartsWith("Time Remaining: ", StringComparison.Ordinal));
        // Every row in DarkCyan (endgame, no score: :6145-6152, :6184-6191).
        Assert.Equal(DarkCyan, Assert.Single(drawn, s => s is { Font: GameFont.HighScoreTable, Text: "****yeh" }).Colour);
        Assert.Equal(DarkCyan, Assert.Single(drawn, s => s is { Font: GameFont.HighScoreTable, Text: "r" }).Colour);

        // Typing does nothing here.
        rig.Step(Key(typed: "abc"));
        Assert.Equal("", rig.Screen.HighscoreNAME);

        int enter = rig.N;
        rig.Step(Key(enter: true));
        Assert.True(rig.Screen.Boolretry);
        rig.StepTo(FadeCompleteStep(enter) + 2);

        var change = Assert.Single(rig.Changes);
        Assert.Same(Assert.Single(rig.GamesMade), change.Screen);
        Assert.DoesNotContain(rig.AllStrings, s => s.Text == "Enter Name");
        Assert.DoesNotContain(rig.AllStrings, s => s.Text == "New High Score!");
        Assert.Equal(rig.TableBytesBefore, File.ReadAllBytes(rig.TableFile));
    }

    [Fact]
    public void TheTable_CountsDown30Seconds_ThenReturnsToTheTitle()
    {
        var rig = new Rig();
        int pauseEnd = PauseEndStep(GameOver(rig, 1000));
        rig.StepTo(pauseEnd + 1);
        Assert.True(rig.Screen.BoolAtEnd);

        // secondsLeftUntilExit = (30000 − count) / 1000 goes below 0 once count > 30999 (int division, :1888, :1899).
        int count = 0;
        int expire = pauseEnd;
        for (; ; expire++)
        {
            count += Ms(expire);
            if ((30000 - count) / 1000 < 0) break;
        }

        rig.StepTo(expire);
        Assert.False(rig.Screen.BoolFadingToBlack);
        rig.Step(Idle); // expire: GAME_End with boolretry false (:1899-1904)
        Assert.False(rig.Screen.Boolretry);
        rig.StepTo(FadeCompleteStep(expire + 1) + 2);
        Assert.IsType<TitleScreen>(Assert.Single(rig.Changes).Screen);
    }

    // ---- Esc in play (:6356-6364, a 2009 test key: O1, only with SUITSHOOT_DEBUG=1) ----------------------------------

    private static (NastySuit A, NastySuit B) TwoSuits(Rig rig)
    {
        var stage0 = NoSpawn()[0];
        var a = new NastySuit(DIAMONDS, 100, 100, 0, 0, stage0, false, new FastRandom(3));
        var b = new NastySuit(DIAMONDS, 200, 100, 0, 0, stage0, false, new FastRandom(4));
        Assert.True(rig.Screen.Game.Pools.Enemies.Add(a));
        Assert.True(rig.Screen.Game.Pools.Enemies.Add(b));
        return (a, b);
    }

    [Fact]
    public void Escape_InPlay_FlagOff_LeavesEverySuitAsItWas()
    {
        var rig = new Rig(); // DebugSettings.Off
        var (a, b) = TwoSuits(rig);
        var before = new[] { (a.ISALIVE, a.JUSTDIE), (b.ISALIVE, b.JUSTDIE) };
        Assert.All(before, s => Assert.Equal((true, false), s));

        rig.Step(Key(escape: true));

        var after = new[] { (a.ISALIVE, a.JUSTDIE), (b.ISALIVE, b.JUSTDIE) };
        Assert.Equal(before, after);
        Assert.False(rig.Screen.Game.GAME_Over);
        Assert.Empty(rig.Changes);
    }

    [Fact]
    public void Escape_InPlay_FlagOn_KillsEverySuit()
    {
        var rig = new Rig(debug: new DebugSettings { Enabled = true });
        var (a, b) = TwoSuits(rig);
        Assert.True(a.ISALIVE && b.ISALIVE);
        Assert.False(a.JUSTDIE || b.JUSTDIE);

        // In play: the same step's CalculateAI (:6970-6975) consumes JUSTDIE (frameNumber = 1, JustDie = false), so
        // what is left after the step is ISALIVE false (with the flag off it stays true, test above).
        rig.Step(Key(escape: true));
        Assert.False(a.ISALIVE);
        Assert.False(b.ISALIVE);
        Assert.False(rig.Screen.Game.GAME_Over);
        Assert.Empty(rig.Changes);

        // The handler's own writes, seen with the model paused so no CalculateAI runs after it (GameModel.Step
        // returns at :1913): every suit JUSTDIE = true, ISALIVE = false (frmSuitShoot.cs:6362-6363).
        rig.Screen.Game.GAME_Paused = true;
        var (c, d) = TwoSuits(rig);
        rig.Step(Key(escape: true));
        Assert.True(c.JUSTDIE);
        Assert.False(c.ISALIVE);
        Assert.True(d.JUSTDIE);
        Assert.False(d.ISALIVE);
        Assert.Empty(rig.Changes);
    }
}
