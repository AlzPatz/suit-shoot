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
/// <see cref="TitleScreen"/>: RunTitleScreen (frmSuitShoot.cs:2528-2946), the fades (:2029-2050) and the TITLESCREEN
/// draw (:4979-5037), driven step by step with no window and no yak2d types; the music on a
/// <see cref="FakeSoundBackend"/>, the menu a stub. Every expected step is computed here from the 2009 ms constants
/// with the 2009 comparisons over the <see cref="StepTime.Ms"/> sequence, never written as a number.
/// </summary>
public class TitleScreenTests
{
    private static StepInputState Idle => new(false, false, false, false, false, false, Vector2.Zero);

    private static StepInputState PressQ => Idle with { Keys = new KeyboardState() with { QPressed = true } };

    // 2009 title tuning the test re-derives the steps from (frmSuitShoot.cs:735-736); the screen keeps its own copies.
    private const int ApeYSpeed = 4; // frmSuitShoot.cs:735
    private const int ApeWobbleTime = 200; // frmSuitShoot.cs:736
    private const int ApeYStart = -100; // frmSuitShoot.cs:732

    /// <summary>A stand-in menu that records the steps it is updated on.</summary>
    private sealed class MenuStub : IScreen<GameStep>
    {
        public List<int> Updates { get; } = new();

        public int Enters { get; private set; }

        public string Name => "MenuStub";

        public void Enter() => Enters++;

        public void Update(GameStep step) => Updates.Add(step.Time.Step);

        public void Exit()
        {
        }
    }

    /// <summary>A TitleScreen over a fake sound backend, a counting toMenu and a recording changeTo; entered.</summary>
    private sealed class Rig
    {
        public FakeSoundBackend Fake { get; } = new();

        public SoundManager Sound { get; }

        public MenuStub Menu { get; } = new();

        public StepDrawList List { get; } = new();

        public TitleScreen Title { get; }

        public int ToMenuCalls { get; private set; }

        public List<(int Step, IScreen<GameStep> Screen)> Changes { get; } = new();

        /// <summary>The number of the next step.</summary>
        public int N { get; private set; }

        public Rig()
        {
            var sound = new SoundManager(Fake);
            Sound = sound;
            SoundTable.LoadAll(sound, "/any", new StringWriter());
            var rnd = new FastRandom(7);
            Title = new TitleScreen(
                rnd,
                new EffectsModel(rnd),
                new MusicPlayer(sound),
                () =>
                {
                    ToMenuCalls++;
                    return Menu;
                },
                s => Changes.Add((N, s)));
            Title.Enter();
        }

        public void Step(StepInputState input)
        {
            List.Clear();
            Title.Update(new GameStep(input, new StepTime(N), List));
            Sound.Update(FixedStepClock.StepSeconds); // after the screen, as SuitShootApp's step
            N++;
        }
    }

    // ---- The 2009 timeline, computed --------------------------------------------------------------------------------

    private static int Ms(int n) => new StepTime(n).Ms;

    /// <summary>
    /// The first step n ≥ <paramref name="minStep"/> at which the running sum of Ms over
    /// <paramref name="sumFrom"/>..n (both inclusive) satisfies <paramref name="done"/>.
    /// </summary>
    private static int FirstStep(int sumFrom, int minStep, Func<int, bool> done)
    {
        int sum = 0;
        for (int n = sumFrom; n < 100_000; n++)
        {
            sum += Ms(n);
            if (n >= minStep && done(sum)) return n;
        }

        throw new InvalidOperationException("no such step");
    }

    private static int FirstStep(int start, Func<int, bool> done) => FirstStep(start, start, done);

    /// <summary>
    /// The step a fade started on <paramref name="start"/> completes: doublefadeAlphaCount += fadeSpeed · 1.0 · Ms
    /// (frmSuitShoot.cs:2033) from the start step inclusive, until &gt; 255.0 (:2034).
    /// </summary>
    private static int FadeEnd(int start)
    {
        double doublefadeAlphaCount = 0.0;
        for (int n = start; n < 100_000; n++)
        {
            doublefadeAlphaCount += fadeSpeed * 1.0 * Ms(n);
            if (doublefadeAlphaCount > 255.0) return n;
        }

        throw new InvalidOperationException("no such step");
    }

    /// <summary>The steps of the 2009 title sequence, chained as RunTitleScreen chains them.</summary>
    private sealed record Timeline(
        int S0, int ApeFade, int ApeFadeEnd,
        int S1, int Happy, int E1, int O1, int E2,
        int S2, int I2, int E3, int O2, int E4,
        int S3, int I3, int E5, int FadedIn, int ToMenu);

    private static readonly Lazy<Timeline> Expected = new(Compute);

    private static Timeline Compute()
    {
        // ApeYStop (frmSuitShoot.cs:1179) from the manifest's Ape2 height.
        int apeHeight = AssetPathTests.LoadTable().Image("Ape2").Height;
        int apeYStop = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - (apeHeight / 2) - 15;

        // case -1: timer > initialpause (:2539), timer summed from step 0.
        int s0 = FirstStep(0, t => t > initialpause);

        // case 0 from s0 + 1: the ape drops (:2553-2554), wobbles from that step inclusive (:2567, :2577), waits from
        // the wobble's last step inclusive (:2590-2592) and fades OUT from there (:2594-2598, processed the same step).
        int apeStop = FirstStep(s0 + 1, t => ApeYStart + (ApeYSpeed * t) >= apeYStop);
        int wobbleFinish = FirstStep(apeStop, t => t > ApeWobbleTime);
        int apeFade = FirstStep(wobbleFinish, t => t > middlepause);
        int apeFadeEnd = FadeEnd(apeFade);
        int s1 = FirstStep(s0 + 1, t => t > lengthApePic); // :2602
        Assert.True(apeFadeEnd < s1, "the ape fade ends inside case 0");

        // case 1 from s1 + 1: happy and the IN fade (:2610-2628); the pause counts from the step after the fade ends
        // (the case runs before the fade processing), then OUT (:2633-2643); fadeInandOut on the step after that ends,
        // and screen 2 once the case's timer also passes lengthApe (:2650).
        int happy = s1 + 1;
        int e1 = FadeEnd(happy);
        int o1 = FirstStep(e1 + 1, t => t > middlepause);
        int e2 = FadeEnd(o1);
        int s2 = FirstStep(happy, e2 + 1, t => t > lengthApe);

        // case 2: the same with middlepausecreatedby and lengthCreated (:2661-2708).
        int i2 = s2 + 1;
        int e3 = FadeEnd(i2);
        int o2 = FirstStep(e3 + 1, t => t > middlepausecreatedby);
        int e4 = FadeEnd(o2);
        int s3 = FirstStep(i2, e4 + 1, t => t > lengthCreated);

        // case 3: the IN fade (:2718-2722), cleared the step after it ends (:2752-2757); finishtitle → toMenu when the
        // case's timer passes lengthTitle (:2939-2942, :1722).
        int i3 = s3 + 1;
        int e5 = FadeEnd(i3);
        int toMenu = FirstStep(i3, t => t > lengthTitle);

        // For orientation only (not asserted): with this Ms sequence these come out as s0 60, s1 223, happy 224,
        // s2 464, s3 945, faded in 968, toMenu 1366.
        return new Timeline(s0, apeFade, apeFadeEnd, s1, happy, e1, o1, e2, s2, i2, e3, o2, e4, s3, i3, e5, e5 + 1, toMenu);
    }

    private static readonly string[] KindOrder = ["Screen", "Happy", "FadeStart", "FadeEnd", "FadeOff", "ToMenu"];

    private static int KindRank(string kind) => Array.FindIndex(KindOrder, k => kind.StartsWith(k, StringComparison.Ordinal));

    private static List<(int Step, string Kind)> Sorted(IEnumerable<(int Step, string Kind)> events) =>
        events.OrderBy(e => e.Step).ThenBy(e => KindRank(e.Kind)).ToList();

    [Fact]
    public void Timeline_EveryPhaseChange_IsOnTheStepComputedFrom2009Constants()
    {
        var t = Expected.Value;
        var expected = Sorted(
        [
            (t.S0, "Screen0"),
            (t.ApeFade, "FadeStart"), (t.ApeFadeEnd, "FadeEnd"),
            (t.S1, "Screen1"),
            (t.Happy, "Happy"), (t.Happy, "FadeStart"), (t.E1, "FadeEnd"), (t.O1, "FadeStart"), (t.E2, "FadeEnd"),
            (t.S2, "Screen2"),
            (t.I2, "FadeStart"), (t.E3, "FadeEnd"), (t.O2, "FadeStart"), (t.E4, "FadeEnd"),
            (t.S3, "Screen3"),
            (t.I3, "FadeStart"), (t.E5, "FadeEnd"), (t.FadedIn, "FadeOff"),
            (t.ToMenu, "ToMenu"),
        ]);

        var rig = new Rig();
        var title = rig.Title;
        Assert.Equal(-1, title.Screen);
        Assert.False(title.BoolFadingToBlack);
        Assert.False(title.BoolFadeComplete);
        Assert.Equal(IN, title.FadeDirection);

        var recorded = new List<(int Step, string Kind)>();
        int prevScreen = title.Screen;
        bool prevFading = title.BoolFadingToBlack;
        bool prevComplete = title.BoolFadeComplete;
        int prevHappy = rig.Fake.PlayCount(SoundTable.Happy);

        while (rig.ToMenuCalls == 0)
        {
            Assert.True(rig.N < 5000, "the title never handed over to the menu");
            int n = rig.N;
            rig.Step(Idle);

            int screen = title.Screen;
            bool fading = title.BoolFadingToBlack;
            bool complete = title.BoolFadeComplete;
            int happy = rig.Fake.PlayCount(SoundTable.Happy);

            if (screen != prevScreen) recorded.Add((n, "Screen" + screen));
            if (prevHappy == 0 && happy == 1) recorded.Add((n, "Happy"));
            // A fade starts when boolFadingToBlack turns on, or when a running fade is re-aimed (boolFadeComplete
            // true → false with boolFadingToBlack staying on: :2610-2627, :2639-2643, :2661-2675, :2691-2694, :2718-2722).
            if ((!prevFading && fading) || (prevFading && fading && prevComplete && !complete)) recorded.Add((n, "FadeStart"));
            if (!prevComplete && complete) recorded.Add((n, "FadeEnd")); // :2037
            if (prevFading && !fading) recorded.Add((n, "FadeOff"));
            if (rig.ToMenuCalls == 1) recorded.Add((n, "ToMenu"));

            prevScreen = screen;
            prevFading = fading;
            prevComplete = complete;
            prevHappy = happy;
        }

        Assert.Equal(expected, Sorted(recorded));
        Assert.True(title.FinishTitle); // :2942
        Assert.Equal(1, rig.ToMenuCalls);
        Assert.Equal(new[] { (t.ToMenu, (IScreen<GameStep>)rig.Menu) }, rig.Changes);
    }

    [Fact]
    public void Music_GitFadedOutFromEnter_HappyFadesInOnceOnCase1sFirstPass()
    {
        var t = Expected.Value;
        var rig = new Rig();

        // Enter: GP.Stop() (frmSuitShoot.cs:2547) became a fade: no hard stop before any step, git ramping to 0.
        Assert.DoesNotContain("Stop:git", rig.Fake.Calls);
        Assert.True(rig.Sound.IsFading(SoundTable.Git));
        Assert.DoesNotContain("Play:happy", rig.Fake.Calls);

        while (rig.N <= t.S1)
        {
            rig.Step(Idle);
            Assert.Equal(0, rig.Fake.PlayCount(SoundTable.Happy));
            Assert.InRange(rig.Fake.Calls.Count(c => c == "Stop:git"), 0, 1);
        }

        // The 500 ms fade ended (30 steps of 1/60 s, well inside case -1) with git at 0 and stopped once.
        Assert.Equal(1, rig.Fake.Calls.Count(c => c == "Stop:git"));
        Assert.Equal(0f, rig.Fake.Volumes[SoundTable.Git]);

        rig.Step(Idle); // step s1 + 1: case 1's first pass, HP.PlayLooping() (:2618), faded in from 0
        Assert.Equal(t.Happy, rig.N - 1);
        Assert.Equal(1, rig.Fake.PlayCount(SoundTable.Happy));
        Assert.Equal(0f, rig.Fake.VolumeLog.First(v => v.Name == SoundTable.Happy).Volume);
        Assert.True(rig.Fake.Calls.IndexOf("SetVolume:happy") < rig.Fake.Calls.IndexOf("Play:happy"));
        for (int i = 0; i < 60; i++) rig.Step(Idle); // 1000 ms
        Assert.Equal(SoundTable.HappyTargetVolume, rig.Fake.Volumes[SoundTable.Happy]);

        while (rig.ToMenuCalls == 0)
        {
            Assert.True(rig.N < 5000);
            rig.Step(Idle);
        }

        Assert.Equal(1, rig.Fake.PlayCount(SoundTable.Happy));
        Assert.True(rig.Fake.Calls.IndexOf("Stop:git") < rig.Fake.Calls.IndexOf("Play:happy"));
    }

    private static int QStep(string which) => which switch
    {
        "start" => 0,
        "screen0" => Expected.Value.S0,
        "happy" => Expected.Value.Happy,
        "fadedIn" => Expected.Value.FadedIn,
        _ => throw new ArgumentOutOfRangeException(nameof(which)),
    };

    // Step 0 (case −1), the step screen 0 starts, case 1's first pass and the title fully faded in.
    [Theory]
    [InlineData("start")]
    [InlineData("screen0")]
    [InlineData("happy")]
    [InlineData("fadedIn")]
    public void QPress_AsksForTheMenuOnThatStep_AndNotBefore(string which)
    {
        int n = QStep(which);
        var rig = new Rig();

        while (rig.N < n)
        {
            rig.Step(Idle);
            Assert.Equal(0, rig.ToMenuCalls);
            Assert.Empty(rig.Changes);
        }

        rig.Step(PressQ); // frmSuitShoot.cs:6618-6622
        Assert.Equal(1, rig.ToMenuCalls);
        Assert.Equal(new[] { (n, (IScreen<GameStep>)rig.Menu) }, rig.Changes);

        // Without a manager the title keeps running; it does not ask again.
        rig.Step(PressQ);
        rig.Step(Idle);
        Assert.Equal(1, rig.ToMenuCalls);
        Assert.Single(rig.Changes);
    }

    [Fact]
    public void QPress_ThroughScreenManager_MenuIsCurrentAfterThatStep_AndFirstUpdatedOnTheNext()
    {
        int n = Expected.Value.Happy;
        var fake = new FakeSoundBackend();
        var sound = new SoundManager(fake);
        SoundTable.LoadAll(sound, "/any", new StringWriter());
        var rnd = new FastRandom(7);
        var menu = new MenuStub();
        ScreenManager<GameStep>? screens = null;
        var title = new TitleScreen(rnd, new EffectsModel(rnd), new MusicPlayer(sound), () => menu, s => screens!.ChangeTo(s));
        screens = new ScreenManager<GameStep>([title, menu]);
        var list = new StepDrawList();

        screens.Start();
        for (int i = 0; i < n; i++)
        {
            list.Clear();
            screens.Step(new GameStep(Idle, new StepTime(i), list));
            Assert.Same(title, screens.Current);
        }

        list.Clear();
        screens.Step(new GameStep(PressQ, new StepTime(n), list));
        Assert.Same(menu, screens.Current);
        Assert.Equal(1, menu.Enters);
        Assert.Empty(menu.Updates);
        // The q step still drew the title (ApeLikeTitle on case 1's first pass).
        Assert.Contains(new ImageRequest("ApeLikeTitle", 0, 0, 300, 510), list.Requests);

        list.Clear();
        screens.Step(new GameStep(Idle, new StepTime(n + 1), list));
        Assert.Equal(new[] { n + 1 }, menu.Updates);
    }

    [Fact]
    public void FullyFadedIn_DrawsShootSuitFullScreen_WithNoFadeRect_AndManifestSizesMatch()
    {
        var t = Expected.Value;
        var rig = new Rig();

        while (!(rig.Title.Screen == 3 && !rig.Title.BoolFadingToBlack))
        {
            Assert.True(rig.N < 5000);
            rig.Step(Idle);
        }

        Assert.Equal(t.FadedIn, rig.N - 1);
        Assert.True(rig.Title.BoolInitialTitleFadeInComplete); // :2754

        var requests = rig.List.Requests;
        Assert.Contains(new ImageRequest("ShootSuit", 0, 0, 300, 510), requests); // :5010
        Assert.DoesNotContain(requests.OfType<FillRectangleRequest>(), r => r.W == 300 && r.H == 510); // :5032-5035
        // The large ship at its reset place (:2726, :5015), not yet moving.
        Assert.Contains(new ImageRequest("ShipLarge", (GAMEWIDTH / 2) - (240 / 2), (int)rig.Title.BigSpadeY, 240, 266), requests);
        // BigSpade's draw is commented out in 2009 (:5014).
        Assert.DoesNotContain(requests.OfType<ImageRequest>(), r => r.Tex == "BigSpade");

        // The sizes TitleScreen hard-codes, from the manifest.
        var table = AssetPathTests.LoadTable();
        Assert.Equal(new TextureRegion("images/ShootSuit.png", 0, 0, 0, 300, 510), table.Resolve("ShootSuit"));
        Assert.Equal((102, 151), (table.Resolve("Ape2").W, table.Resolve("Ape2").H));
        Assert.Equal((240, 266), (table.Resolve("ShipLarge").W, table.Resolve("ShipLarge").H));
        Assert.Equal((80, 70), (table.Resolve("MM").W, table.Resolve("MM").H));
        foreach (var full in new[] { "ApeLikeTitle", "CreatedByAlex", "ShootSuitBorder" })
        {
            Assert.Equal((300, 510), (table.Resolve(full).W, table.Resolve(full).H));
        }

        Assert.Equal((120, 18), (table.Resolve("StartWhite").W, table.Resolve("StartWhite").H));
        Assert.Equal((226, 18), (table.Resolve("HighScoresWhite").W, table.Resolve("HighScoresWhite").H));
        Assert.Equal((79, 18), (table.Resolve("ExitWhite").W, table.Resolve("ExitWhite").H));
    }

    private static ImageRequest ExpectedLogo(double c)
    {
        int w = (int)(80 * (1.0 + c));
        int h = (int)(70 * (1.0 + c));
        return new ImageRequest("MM", 60 - (w / 2), GAMEHEIGHT - 120 - (h / 2), w, h); // frmSuitShoot.cs:4996
    }

    [Fact]
    public void MMLogo_ScaledByOnePlusBounce_CentredAt60_GameHeightMinus120_OnEveryCase2Step()
    {
        var t = Expected.Value;
        var rig = new Rig();

        while (rig.N < t.S2) rig.Step(Idle);
        Assert.Equal(1, rig.Title.Screen);
        Assert.Equal(0.0, rig.Title.MMbouncecount);

        // The first case-2 step (screen becomes 2 at :2655 and the same pass draws case 2).
        rig.Step(Idle);
        Assert.Equal(2, rig.Title.Screen);
        double c = rig.Title.MMbouncecount;
        Assert.Equal(0.0 + (MMbouncespeed * StepTime.Seconds), c); // :4994
        Assert.Equal(new ImageRequest("MM", 20, 295, 81, 70), ExpectedLogo(c));
        Assert.Contains(new ImageRequest("MM", 20, 295, 81, 70), rig.List.Requests);
        Assert.Contains(new ImageRequest("CreatedByAlex", 0, 0, 300, 510), rig.List.Requests); // :4991
        // :4997, first line at (100, GAMEHEIGHT − 135) in fontRetry, red.
        Assert.Contains(new StringRequest(GameFont.Retry, "With Funky Fresh Tunes", Argb.FromArgb(255, 0, 0), 100, GAMEHEIGHT - 135),
            rig.List.Requests);

        // Every later case-2 step: += MMbouncespeed · Seconds, back to 0.0 past 0.2 (:4994-4995).
        int resets = 0;
        while (rig.N <= t.S3 - 1)
        {
            double previous = rig.Title.MMbouncecount;
            rig.Step(Idle);
            Assert.Equal(2, rig.Title.Screen);
            double expected = previous + (MMbouncespeed * StepTime.Seconds);
            if (expected > 0.2)
            {
                expected = 0.0;
                resets++;
            }

            Assert.Equal(expected, rig.Title.MMbouncecount);
            Assert.Contains(ExpectedLogo(rig.Title.MMbouncecount), rig.List.Requests);
        }

        Assert.True(resets > 0, "the bounce wrapped at least once");
    }
}
