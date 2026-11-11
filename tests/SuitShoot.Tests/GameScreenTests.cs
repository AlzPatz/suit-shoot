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
/// <see cref="GameScreen"/>: the GAME branch of GameLoop (frmSuitShoot.cs:1731-2069) and of AnimateAndDraw
/// (:5122-6056), recorded through <see cref="StepDrawList"/> with no window, no yak2d device and no yak2d types; the
/// music on a <see cref="FakeSoundBackend"/>.
/// </summary>
public class GameScreenTests
{
    private static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    private static readonly Argb Black = Argb.FromArgb(0, 0, 0);

    /// <summary>The 2009 table with every MaxNumberOfEnemies 0, so no suit spawns (as GameModelTests).</summary>
    private static StageProperties[] NoSpawn()
    {
        var stages = StageTable.SetUpGameProperties();
        for (var i = 0; i < stages.Length; i++) stages[i].MaxNumberOfEnemies = 0;
        return stages;
    }

    private static (GameScreen Screen, FakeSoundBackend Fake) Make(DebugSettings? debug = null)
    {
        var fake = new FakeSoundBackend();
        var sound = new SoundManager(fake);
        SoundTable.LoadAll(sound, "/any", new StringWriter());
        var rnd = new FastRandom(7);
        // The game never ends in these tests: the seams throw if it asks for another screen; the table file is never
        // touched (it is only read once a game is over).
        var screen = new GameScreen(
            new GameModel(rnd, NoSpawn()), new EffectsModel(rnd), Fonts, new MusicPlayer(sound), debug ?? DebugSettings.Off,
            () => throw new InvalidOperationException("toTitle"), () => throw new InvalidOperationException("toGame"),
            _ => throw new InvalidOperationException("changeTo"),
            Path.Combine(Path.GetTempPath(), "suitshoot-unused-" + Guid.NewGuid().ToString("N"), "HScore.ppp"));
        return (screen, fake);
    }

    /// <summary>
    /// The dstarBackGroundPos that, after one at-rest step's scroll (frmSuitShoot.cs:5134: (400 + 0)·0.00015·16 =
    /// 0.96 px on step 0), leaves istarBackGroundPos (:5139) at <paramref name="offset"/>: offset + 0.5 + that scroll.
    /// </summary>
    private static double ScrollFor(int offset) =>
        offset + 0.5 + (((ShipRestSpeed + 0.0) * 0.00015) * new StepTime(0).Ms);

    /// <summary>
    /// The fixed state: ship at (150, 400), one live DIAMOND at (100, 100), no effects, a drawn background offset of
    /// <paramref name="offset"/>, recorded by one <see cref="GameScreen.Draw"/>.
    /// </summary>
    private static StepDrawList DrawFixed(bool hit, int offset = 0, DebugSettings? debug = null)
    {
        var (screen, _) = Make(debug);
        var game = screen.Game;
        game.Player.PlayerX = 150;
        game.Player.PlayerYInitial = 400;
        game.Player.PlayerY = 400;
        game.Player.boolShipHit = hit;
        var stage0 = NoSpawn()[0];
        Assert.True(game.Pools.Enemies.Add(new NastySuit(DIAMONDS, 100, 100, 0, 0, stage0, false, new FastRandom(3))));
        screen.dstarBackGroundPos = ScrollFor(offset);

        var list = new StepDrawList();
        screen.Draw(list, new StepTime(0));
        return list;
    }

    private static int IndexOf(StepDrawList list, SceneRequest request)
    {
        var i = list.Requests.ToList().IndexOf(request);
        Assert.True(i >= 0, $"missing {request}");
        return i;
    }

    [Fact]
    public void FixedState_DrawsBackgroundThenDiamondThenShipThenHud()
    {
        var list = DrawFixed(hit: false);

        // frmSuitShoot.cs:5159: the single blit at offset 0.
        Assert.Equal(
            new ImageRectRequest("StarsMine3", new Rect(0, 0, 300, 450), new Rect(0, 0, 300, 450)),
            list.Requests[0]);

        // (int)(100 − 19/2), (int)(100 − 22/2) = (91, 89), frame DIAMONDS 3 (:5248).
        var suit = IndexOf(list, new FrameRequest("Suits_4x19x22", 3, 91, 89));
        // (int)(150 − 41/2), (int)(400 − 45/2) = (130, 378), frame 0 (:5501).
        var ship = IndexOf(list, new FrameRequest("ShipNewSmallest_2x41x45", 0, 130, 378));
        // The HUD's first request (:5678), then BottomBar (:5788) and TopBar (:5868).
        var hud = IndexOf(list, new FillRectangleRequest(Black, 0, 450, 300, 60));
        var bottomBar = IndexOf(list, new ImageRequest("BottomBar", 0, 450, 300, 60));
        var topBar = IndexOf(list, new ImageRequest("TopBar", 0, 0, 300, 60));

        Assert.True(0 < suit, "background before the suit");
        Assert.True(suit < ship, "suit before the ship");
        Assert.True(ship < hud, "ship before the HUD");
        Assert.True(hud < bottomBar, "HUD bar before BottomBar");
        Assert.True(bottomBar < topBar, "BottomBar before TopBar");

        // The engine rect (:5466, not thrusting: red → yellow) through the gradient primitive, before the ship sprite.
        var engine = IndexOf(list, new GradientRectangleRequest(
            Argb.FromArgb(255, 255, 0, 0), Argb.FromArgb(255, 255, 0), new Rect(143, 411, 15, 8)));
        Assert.True(engine < ship);

        // The shield (:5567, :5602) after the ship: rect ((int)(150.5 − 30), (int)(402 − 30), 60, 60).
        var shield = list.Requests.OfType<GradientEllipseRequest>().Single();
        Assert.Equal(new Rect(120, 372, 60, 60), shield.Rect);
        Assert.True(ship < IndexOf(list, shield));

        // Debug off: no FPS text (:5879).
        Assert.DoesNotContain(list.Requests.OfType<StringRequest>(), s => s.Text.EndsWith(" fps", StringComparison.Ordinal));
        // Not fading, not paused: no fade or pause overlay.
        Assert.DoesNotContain(list.Requests.OfType<StringRequest>(), s => s.Text == "GAME PAUSED");
    }

    [Fact]
    public void FixedState_HitFlash_DrawsShipFrame1()
    {
        var list = DrawFixed(hit: true);

        IndexOf(list, new FrameRequest("ShipNewSmallest_2x41x45", 1, 130, 378)); // frmSuitShoot.cs:5505
        Assert.DoesNotContain(list.Requests, r => r is FrameRequest { Strip: "ShipNewSmallest_2x41x45", Frame: 0 });
        // The weapon lights go dark red (:5432).
        IndexOf(list, new FillRectangleRequest(Argb.FromArgb(139, 0, 0), 149, 380, 4, 12));
    }

    [Fact]
    public void Background_PastHalf_TwoBlitsCoverThePlayfield()
    {
        var list = DrawFixed(hit: false, offset: 1000);

        // frmSuitShoot.cs:5145-5153 at istar 1000: TOP dest (0, 0, 300, 200) src (0, 1000, 300, 200), BOTTOM dest
        // (0, 200, 300, 250) src (0, 0, 300, 250).
        var top = Assert.IsType<ImageRectRequest>(list.Requests[0]);
        var bottom = Assert.IsType<ImageRectRequest>(list.Requests[1]);
        Assert.Equal(new ImageRectRequest("StarsMine3", new Rect(0, 0, 300, 200), new Rect(0, 1000, 300, 200)), top);
        Assert.Equal(new ImageRectRequest("StarsMine3", new Rect(0, 200, 300, 250), new Rect(0, 0, 300, 250)), bottom);
        // No gap: the bottom strip starts where the top ends and the two fill the 450 px playfield.
        Assert.Equal(top.Dest.Y + top.Dest.H, bottom.Dest.Y);
        Assert.Equal(450f, top.Dest.H + bottom.Dest.H);
    }

    private static StepInputState Idle => new(false, false, false, false, false, false, Vector2.Zero);

    private static StepInputState PressP => Idle with { Keys = new KeyboardState() with { PausePressed = true } };

    [Fact]
    public void P_PausesOnlyAfterTheFadeIn_ShowsGamePaused_AndUnpauses()
    {
        var (screen, _) = Make();
        var list = new StepDrawList();
        var n = 0;

        void Step(StepInputState input)
        {
            list.Clear();
            screen.Update(new GameStep(input, new StepTime(n), list));
            n++;
        }

        // Step 0: fading in (:1751), so p does nothing (:6610).
        Step(PressP);
        Assert.False(screen.Game.GAME_Paused);

        // Steps 1..29: the fade (0.7·Ms per step) completes on step 21, and step 22 ends it (:1760-1762).
        while (n < 30) Step(Idle);
        Assert.False(screen.Game.GAME_Paused);

        Step(PressP); // step 30
        Assert.True(screen.Game.GAME_Paused);

        // The pause text flashes on when 0.006·Ms sums past 1 (:5948-5955): the 11th paused step.
        var expected = new StringRequest(GameFont.Pause, "GAME PAUSED", Argb.FromArgb(255, 255, 0, 0), 102, 225);
        var seen = false;
        for (var i = 0; i < 20; i++)
        {
            Step(Idle);
            Assert.True(screen.Game.GAME_Paused);
            seen |= list.Requests.Contains(expected);
        }

        Assert.True(seen, "GAME PAUSED at (102, 225) never drawn in 20 paused steps");

        Step(PressP);
        Assert.False(screen.Game.GAME_Paused);
    }

    [Fact]
    public void FirstUpdate_PlaysGitOnce()
    {
        var (screen, fake) = Make();
        var list = new StepDrawList();

        screen.Update(new GameStep(Idle, new StepTime(0), list)); // frmSuitShoot.cs:1736
        Assert.Equal(1, fake.PlayCount(SoundTable.Git));
        // Faded in (decision 3bd9959d): volume 0 is sent before Play, then the ramp takes over.
        Assert.True(fake.Calls.IndexOf("SetVolume:git") < fake.Calls.IndexOf("Play:git"));
        Assert.Equal(0f, fake.Volumes[SoundTable.Git]);

        for (var n = 1; n <= 10; n++)
        {
            list.Clear();
            screen.Update(new GameStep(Idle, new StepTime(n), list));
        }

        Assert.Equal(1, fake.PlayCount(SoundTable.Git));
    }

    [Fact]
    public void FpsText_OnlyWithDebug()
    {
        static bool IsFps(StringRequest s) => s.Text.EndsWith(" fps", StringComparison.Ordinal);

        var off = DrawFixed(hit: false, debug: DebugSettings.Off);
        Assert.DoesNotContain(off.Requests.OfType<StringRequest>(), IsFps);

        var on = DrawFixed(hit: false, debug: new DebugSettings { Enabled = true });
        var fps = Assert.Single(on.Requests.OfType<StringRequest>(), IsFps); // frmSuitShoot.cs:5879
        Assert.Equal(GameFont.TopBorder, fps.Font);
    }

    [Fact]
    public void FillGradientRectangle_IsOneQuad_TopColoursThenBottom_AndReplays()
    {
        var top = Argb.FromArgb(255, 0, 0, 255);
        var bottom = Argb.FromArgb(0, 255, 0);
        var rect = new Rect(143, 411, 15, 8);

        var batch = new SpriteBatch(AssetPathTests.LoadTable());
        batch.FillGradientRectangle(top, bottom, rect);
        var quad = Assert.IsType<ColouredShape>(Assert.Single(batch.Flush()));

        Assert.Equal(
            new[]
            {
                CoordinateHelper.GameToScreen(143, 411),
                CoordinateHelper.GameToScreen(158, 411),
                CoordinateHelper.GameToScreen(143, 419),
                CoordinateHelper.GameToScreen(158, 419),
            },
            quad.Positions);
        Assert.Equal(new[] { top.ToTint(), top.ToTint(), bottom.ToTint(), bottom.ToTint() }, quad.Colours);
        Assert.Equal(new[] { 0, 1, 2, 2, 1, 3 }, quad.Indices);

        var list = new StepDrawList();
        list.FillGradientRectangle(top, bottom, rect);
        Assert.Equal(new GradientRectangleRequest(top, bottom, rect), Assert.Single(list.Requests));
        list.ReplayInto(batch);
        var replayed = Assert.IsType<ColouredShape>(Assert.Single(batch.Flush()));
        Assert.Equal(quad.Positions, replayed.Positions);
        Assert.Equal(quad.Colours, replayed.Colours);
    }
}
