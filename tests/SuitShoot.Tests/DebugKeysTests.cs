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
/// The test class that flips the static <see cref="ExhaustParticle.EXHAUSTFOLLOWSSHIP"/> (debug key k) runs alone, so
/// no parallel test sees the flipped value.
/// </summary>
[CollectionDefinition(nameof(ExhaustParticleStaticCollection), DisableParallelization = true)]
public sealed class ExhaustParticleStaticCollection
{
}

/// <summary>
/// The 2009 debug keys in play (KeyPress, frmSuitShoot.cs:6604-6759) behind SUITSHOOT_DEBUG=1 (decision O1), driven
/// through <see cref="GameScreen.Update"/> with typed characters, no window, music on a <see cref="FakeSoundBackend"/>,
/// no suits (every MaxNumberOfEnemies 0), a seeded <see cref="FastRandom"/> and recorded seams.
/// </summary>
[Collection(nameof(ExhaustParticleStaticCollection))]
public class DebugKeysTests
{
    private const int StepCap = 5000;

    private static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    private static readonly DebugSettings On = new() { Enabled = true };

    private static StageProperties[] NoSpawn()
    {
        var stages = StageTable.SetUpGameProperties();
        for (var i = 0; i < stages.Length; i++) stages[i].MaxNumberOfEnemies = 0;
        return stages;
    }

    private static StepInputState Idle => new(false, false, false, false, false, false, Vector2.Zero);

    /// <summary>A step on which <paramref name="typed"/> was typed (each character a KeyDown, so AnyPressed too).</summary>
    private static StepInputState Typed(string typed) =>
        Idle with { Keys = new KeyboardState() with { Typed = typed, AnyPressed = true } };

    /// <summary>The twin of <see cref="Typed"/>: the same KeyDown, no character.</summary>
    private static StepInputState KeyDownOnly => Idle with { Keys = new KeyboardState() with { AnyPressed = true } };

    private static StepInputState Pause => Idle with { Keys = new KeyboardState() with { PausePressed = true, AnyPressed = true } };

    /// <summary>One key giving both its pause edge and its typed "p" (SuitShootApp.SampleInput reports both).</summary>
    private static StepInputState PauseAndTypedP =>
        Idle with { Keys = new KeyboardState() with { PausePressed = true, Typed = "p", AnyPressed = true } };

    private sealed class Rig
    {
        public FakeSoundBackend Fake { get; } = new();

        public StepDrawList List { get; } = new();

        public GameScreen Screen { get; }

        /// <summary>Every screen the game asked changeTo for.</summary>
        public List<IScreen<GameStep>> Changes { get; } = new();

        public int N { get; private set; }

        /// <param name="debug">The SUITSHOOT_DEBUG setting.</param>
        /// <param name="tableFile">The high-score file; null is a path in a folder that does not exist (never read).</param>
        public Rig(DebugSettings debug, string? tableFile = null)
        {
            var sound = new SoundManager(Fake);
            SoundTable.LoadAll(sound, "/any", new StringWriter());
            var music = new MusicPlayer(sound);
            var rnd = new FastRandom(7);
            Screen = new GameScreen(
                new GameModel(rnd, NoSpawn()), new EffectsModel(rnd), Fonts, music, debug,
                () => new TitleScreen(rnd, new EffectsModel(rnd), music,
                    () => throw new InvalidOperationException("toMenu"), s => Changes.Add(s)),
                () => throw new InvalidOperationException("toGame"),
                s => Changes.Add(s),
                tableFile ?? Path.Combine(Path.GetTempPath(), "suitshoot-unused-" + Guid.NewGuid().ToString("N"), "HScore.ppp"));
            Screen.Enter();
        }

        public void Step(StepInputState input)
        {
            List.Clear();
            Screen.Update(new GameStep(input, new StepTime(N), List));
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

        /// <summary>
        /// The first step (GAME_JustStarted, frmSuitShoot.cs:1733-1756), then idle steps until the first fade-in has
        /// finished and been reset (:1760-1763), so p can pause (:6608) and the state is steady.
        /// </summary>
        public Rig Settle()
        {
            Step(Idle);
            Assert.True(Screen.BoolFadingToBlack);
            StepUntil(() => !Screen.BoolFadingToBlack);
            return this;
        }
    }

    /// <summary>Everything a debug key could change, as one comparable value.</summary>
    private sealed record Snapshot(
        bool PlayerALIVE, double PlayerHealth, int PlayerPowerLevel, GunType PlayerGunType, int PowerUps,
        int ScreenMessages, bool FadingToBlack, int FadeDirection, bool MoveLevel, bool AA, bool ExhaustFollowsShip,
        bool Paused, int Stage, bool GameOver, int ExplosionFrame);

    private static Snapshot Snap(GameScreen s) => new(
        s.Game.Player.PlayerALIVE, s.Game.Player.PlayerHealth, s.Game.Player.playerPowerLevel, s.Game.Player.playerGunType,
        s.Game.Pools.PowerUps.Count, s.Effects.ScreenMessages.Count, s.BoolFadingToBlack, s.FadeDirection, s.BoolMoveLevel,
        s.BoolAA, ExhaustParticle.EXHAUSTFOLLOWSSHIP, s.Game.GAME_Paused, s.Game.GAME_CurrentStage, s.Game.GAME_Over,
        s.Game.playerExplosionFrame);

    // ---- Flag off: nothing happens ---------------------------------------------------------------------------------

    [Theory]
    [InlineData("t")]
    [InlineData("k")]
    [InlineData("o")]
    [InlineData("f")]
    [InlineData("d")]
    [InlineData("w")]
    [InlineData("j")]
    [InlineData("r")]
    [InlineData("+")]
    [InlineData("-")]
    [InlineData("q")]
    [InlineData("i")]
    [InlineData("n")]
    public void FlagOff_KeyChangesNoStatePlaysNoSoundAndLeavesNoScreen(string key)
    {
        var exhaust = ExhaustParticle.EXHAUSTFOLLOWSSHIP;
        try
        {
            var rig = new Rig(DebugSettings.Off).Settle();
            var twin = new Rig(DebugSettings.Off).Settle();
            Assert.Equal(twin.N, rig.N);
            var before = Snap(rig.Screen);
            Assert.Equal(before, Snap(twin.Screen));

            rig.Step(Typed(key));
            twin.Step(KeyDownOnly);

            Assert.Equal(before, Snap(rig.Screen));
            Assert.Equal(Snap(twin.Screen), Snap(rig.Screen));
            Assert.Equal(twin.List.Requests, rig.List.Requests);
            Assert.DoesNotContain("Play:" + SoundTable.Test, rig.Fake.Calls);
            Assert.Equal(twin.Fake.Calls, rig.Fake.Calls);
            Assert.Empty(rig.Changes);
        }
        finally
        {
            ExhaustParticle.EXHAUSTFOLLOWSSHIP = exhaust;
        }
    }

    [Fact]
    public void FlagOff_POnlyTogglesPause_StageAndMoveLevelUnchanged()
    {
        var rig = new Rig(DebugSettings.Off).Settle();
        Assert.False(rig.Screen.Game.GAME_Paused);

        rig.Step(PauseAndTypedP); // :6608-6614; the typed p (:6756) does nothing without the flag
        Assert.True(rig.Screen.Game.GAME_Paused);
        Assert.Equal(0, rig.Screen.Game.GAME_CurrentStage);
        Assert.False(rig.Screen.BoolMoveLevel);

        rig.Step(Pause);
        Assert.False(rig.Screen.Game.GAME_Paused);
        Assert.Equal(0, rig.Screen.Game.GAME_CurrentStage);
        Assert.False(rig.Screen.BoolMoveLevel);
    }

    [Fact]
    public void FlagOn_PTogglesPauseAndSetsMoveLevel_StageUnchanged()
    {
        var rig = new Rig(On).Settle();

        rig.Step(PauseAndTypedP);
        Assert.True(rig.Screen.Game.GAME_Paused); // :6612-6613
        Assert.True(rig.Screen.BoolMoveLevel); // :6756
        // 2009 never read boolMoveLevel, so the stage does not move.
        Assert.Equal(0, rig.Screen.Game.GAME_CurrentStage);

        rig.Step(PauseAndTypedP);
        Assert.False(rig.Screen.Game.GAME_Paused);
        Assert.True(rig.Screen.BoolMoveLevel);
        Assert.Equal(0, rig.Screen.Game.GAME_CurrentStage);
    }

    // ---- Flag on: each key does its 2009 thing ---------------------------------------------------------------------

    [Fact]
    public void FlagOn_O_AddsSuperWeaponAt150Minus100_AtMostFour()
    {
        var rig = new Rig(On).Settle();
        // Paused, so the step's UpdateGame (:3037-3041) does not move the new power-up and its place is exact; the
        // KeyPress ran while paused in 2009 too.
        rig.Step(Pause);
        Assert.True(rig.Screen.Game.GAME_Paused);

        rig.Step(Typed("o"));
        var pools = rig.Screen.Game.Pools;
        Assert.Equal(1, pools.PowerUps.Count);
        var p = pools.PowerUps[0]!;
        Assert.Equal(150.0, p.XPos); // GAMEWIDTH / 2 (:6689)
        Assert.Equal(-100.0, p.YPos);
        Assert.Equal(PowerUp.PowerUpType.SUPERWEAPON, p.Type);
        Assert.Equal(200, p.YSpeed);
        Assert.True(p.Alive);

        rig.Step(Typed("ooo"));
        Assert.Equal(MaxNumPowerUps, pools.PowerUps.Count);
        rig.Step(Typed("o")); // :6687: none with four out
        Assert.Equal(4, pools.PowerUps.Count);
    }

    [Fact]
    public void FlagOn_PlusRaisesToYellowAndStops_MinusLowersToBlueAndStops()
    {
        var rig = new Rig(On).Settle();
        var player = rig.Screen.Game.Player;
        Assert.Equal(BLUE, player.playerPowerLevel);

        rig.Step(Typed("+"));
        Assert.Equal(RED, player.playerPowerLevel);
        rig.Step(Typed("+"));
        rig.Step(Typed("+"));
        Assert.Equal(YELLOW, player.playerPowerLevel); // :6727
        Assert.Equal(2, player.playerPowerLevel);
        rig.Step(Typed("+"));
        Assert.Equal(2, player.playerPowerLevel);

        rig.Step(Typed("-"));
        Assert.Equal(RED, player.playerPowerLevel);
        rig.Step(Typed("-"));
        rig.Step(Typed("-"));
        Assert.Equal(BLUE, player.playerPowerLevel); // :6734
        rig.Step(Typed("-"));
        Assert.Equal(0, player.playerPowerLevel);
    }

    [Fact]
    public void FlagOn_Q_CyclesSingleDoubleTripleSingle()
    {
        var rig = new Rig(On).Settle();
        var player = rig.Screen.Game.Player;
        Assert.Equal(GunType.SINGLE, player.playerGunType);

        rig.Step(Typed("q"));
        Assert.Equal(GunType.DOUBLE, player.playerGunType); // :6743
        rig.Step(Typed("q"));
        Assert.Equal(GunType.TRIPLE, player.playerGunType); // :6746
        rig.Step(Typed("q"));
        Assert.Equal(GunType.SINGLE, player.playerGunType); // :6749
    }

    [Fact]
    public void FlagOn_I_PlaysTestOnce_AfterStoppingTheGameMusic()
    {
        var rig = new Rig(On).Settle();
        Assert.Equal(0, rig.Fake.PlayCount(SoundTable.Test));

        rig.Step(Typed("i")); // :6606 SP.Play()
        Assert.Equal(1, rig.Fake.PlayCount(SoundTable.Test));
        // SoundPlayer semantics: the playing git (:1736) is stopped first.
        int play = rig.Fake.Calls.IndexOf("Play:" + SoundTable.Test);
        int stop = rig.Fake.Calls.LastIndexOf("Stop:" + SoundTable.Git);
        Assert.True(stop >= 0 && stop < play, string.Join(",", rig.Fake.Calls));
    }

    [Fact]
    public void FlagOn_T_AddsTheGreyTestMessageAtTheCentre_DrawnInBottomBorder_For1500Ms()
    {
        var rig = new Rig(On).Settle();
        int before = rig.Screen.Effects.ScreenMessages.Count;
        int tStep = rig.N;

        rig.Step(Typed("t"));
        var messages = rig.Screen.Effects.ScreenMessages;
        Assert.Equal(before + 1, messages.Count);
        var m = Enumerable.Range(0, messages.Count).Select(i => messages[i]!).Single(x => x.Text == "**** the ****"); // :6667
        Assert.Equal(150, m.CentreX); // GAMEWIDTH / 2
        Assert.Equal(225, m.CentreY); // GAMEHEIGHT / 2
        Assert.Equal(EffectsModel.fontBottomBorder, m.Font);
        Assert.Equal(GameFont.BottomBorder, GameScreen.FontFor(m.Font));
        Assert.Equal(ArgbColour.FromArgb(255, 120, 120, 120), m.Colour);
        Assert.False(m.Flash);
        Assert.Equal(0, m.Type);

        // The step's draw (after the KeyPress, as 2009's next paint) records it in BottomBorder, grey.
        var drawn = rig.List.Requests.OfType<StringRequest>().Single(s => s.Text == "**** the ****");
        Assert.Equal(GameFont.BottomBorder, drawn.Font);
        Assert.Equal(Argb.FromArgb(255, 120, 120, 120), drawn.Colour);

        // 1500 ms: End is set on the step the message's Ms sum first exceeds 1500 (FlashingTextDisplay.cs:75-78).
        int sum = 0;
        int endStep = tStep;
        for (; ; endStep++)
        {
            sum += new StepTime(endStep).Ms;
            if (sum > 1500) break;
        }

        rig.StepUntil(() => rig.N == endStep);
        Assert.False(m.End);
        rig.Step(Idle);
        Assert.True(m.End);
    }

    [Fact]
    public void FlagOn_K_TogglesExhaustFollowsShip()
    {
        var exhaust = ExhaustParticle.EXHAUSTFOLLOWSSHIP;
        try
        {
            var rig = new Rig(On).Settle();
            rig.Step(Typed("k"));
            Assert.Equal(!exhaust, ExhaustParticle.EXHAUSTFOLLOWSSHIP); // :6681-6682
            rig.Step(Typed("k"));
            Assert.Equal(exhaust, ExhaustParticle.EXHAUSTFOLLOWSSHIP);
        }
        finally
        {
            ExhaustParticle.EXHAUSTFOLLOWSSHIP = exhaust;
        }
    }

    [Fact]
    public void FlagOn_D_KillsThePlayer_ThenR_Revives_ExplosionFrame0()
    {
        var rig = new Rig(On).Settle();
        rig.Step(Typed("d"));
        Assert.False(rig.Screen.Game.Player.PlayerALIVE); // :6715
        Assert.False(rig.Screen.Game.GAME_Over);

        rig.Step(Typed("r"));
        Assert.True(rig.Screen.Game.Player.PlayerALIVE); // :6720
        Assert.Equal(0, rig.Screen.Game.playerExplosionFrame); // :6721
    }

    [Fact]
    public void FlagOn_W_HealthZero_PlayerDies_GameOverAfterTheStep()
    {
        var rig = new Rig(On).Settle();
        Assert.False(rig.Screen.Game.GAME_Over);

        rig.Step(Typed("w")); // :6717, then this step's UpdateEnergies (:2138-2146)
        Assert.Equal(0.0, rig.Screen.Game.Player.PlayerHealth);
        Assert.False(rig.Screen.Game.Player.PlayerALIVE);
        Assert.True(rig.Screen.Game.GAME_Over);
    }

    [Fact]
    public void FlagOn_F_StartsAFadeOut_ThenFIn()
    {
        var rig = new Rig(On).Settle();
        Assert.False(rig.Screen.BoolFadingToBlack);
        Assert.Equal(IN, rig.Screen.FadeDirection);

        rig.Step(Typed("f"));
        Assert.True(rig.Screen.BoolFadingToBlack); // :6697
        Assert.Equal(OUT, rig.Screen.FadeDirection); // :6708

        rig.Step(Typed("f"));
        Assert.True(rig.Screen.BoolFadingToBlack);
        Assert.Equal(IN, rig.Screen.FadeDirection); // :6701
    }

    [Fact]
    public void FlagOn_J_AsksForTheTitleOnce()
    {
        var rig = new Rig(On).Settle();
        rig.Step(Typed("j")); // :6716
        Assert.IsType<TitleScreen>(Assert.Single(rig.Changes));

        rig.Step(Typed("j"));
        Assert.Single(rig.Changes);
    }

    [Fact]
    public void FlagOn_N_TogglesBoolAA_WithNoDrawChange()
    {
        var rig = new Rig(On).Settle();
        var twin = new Rig(On).Settle();
        Assert.False(rig.Screen.BoolAA);

        rig.Step(Typed("n"));
        twin.Step(KeyDownOnly);
        Assert.True(rig.Screen.BoolAA); // :6633
        Assert.False(twin.Screen.BoolAA);
        Assert.Equal(twin.List.Requests, rig.List.Requests);

        rig.Step(Typed("n"));
        Assert.False(rig.Screen.BoolAA); // :6629
    }

    [Fact]
    public void FlagOn_DuringNameEntry_OIsANameCharacter_NoPowerUp()
    {
        var table = Path.Combine(HighScoreTableTests.TempFolder(), "HScore.ppp");
        File.Copy(HighScoreTableTests.SamplePath, table);
        var rig = new Rig(On, table);
        rig.Step(Idle);

        // As GameOverTests: a score that makes the table, the end of the game, the death pause, the Grating opening.
        rig.Screen.Game.PlayerScore = 130000;
        rig.Screen.Game.Player.EndOfGame();
        rig.Step(Idle);
        Assert.True(rig.Screen.Game.GAME_Over);
        rig.StepUntil(() => rig.Screen.BoolFinishedGratingOpenAnitmation);
        Assert.True(rig.Screen.BoolHaveHighScore);
        Assert.False(rig.Screen.BoolNameComplete);
        int powerUps = rig.Screen.Game.Pools.PowerUps.Count;

        rig.Step(Typed("o")); // :6638-6644, not the else of :6654
        Assert.Equal("o", rig.Screen.HighscoreNAME);
        Assert.Equal(powerUps, rig.Screen.Game.Pools.PowerUps.Count);
    }
}
