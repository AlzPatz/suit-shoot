using System.Numerics;
using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Game;
using SuitShoot.Graphics;
using SuitShoot.Screens;
using SuitShoot.Tools;

namespace SuitShoot.Tests;

/// <summary>
/// The 2009 debug/test keys (KeyPress, frmSuitShoot.cs:6604-6759) are removed (decision 2026-11-28): even with
/// SUITSHOOT_DEBUG=1 a typed key in play changes nothing. Driven through <see cref="GameScreen.Update"/> with no window,
/// music on a <see cref="FakeSoundBackend"/>, no suits (every MaxNumberOfEnemies 0) and a seeded
/// <see cref="FastRandom"/>; a twin rig gets the same KeyDown without the character.
/// </summary>
public class NoDebugKeysTests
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

    /// <summary>One P press: its pause edge and its typed "p" (SuitShootApp.SampleInput reports both).</summary>
    private static StepInputState PauseAndTypedP =>
        Idle with { Keys = new KeyboardState() with { PausePressed = true, Typed = "p", AnyPressed = true } };

    private sealed class Rig
    {
        public FakeSoundBackend Fake { get; } = new();

        public StepDrawList List { get; } = new();

        public GameScreen Screen { get; }

        public List<IScreen<GameStep>> Changes { get; } = new();

        public int N { get; private set; }

        public Rig(DebugSettings debug)
        {
            var sound = new SoundManager(Fake);
            SoundTable.LoadAll(sound, "/any", new StringWriter());
            var music = new MusicPlayer(sound);
            var rnd = new FastRandom(7);
            Screen = new GameScreen(
                new GameModel(rnd, NoSpawn()), new EffectsModel(rnd), Fonts, music, debug,
                () => throw new InvalidOperationException("toTitle"),
                () => throw new InvalidOperationException("toGame"),
                s => Changes.Add(s),
                Path.Combine(Path.GetTempPath(), "suitshoot-unused-" + Guid.NewGuid().ToString("N"), "HScore.ppp"));
            Screen.Enter();
        }

        public void Step(StepInputState input)
        {
            List.Clear();
            Screen.Update(new GameStep(input, new StepTime(N), List));
            N++;
        }

        /// <summary>
        /// The first step, then idle steps until the first fade-in has finished and been reset (frmSuitShoot.cs:1760-1763),
        /// so p can pause (:6608) and the state is steady.
        /// </summary>
        public Rig Settle()
        {
            Step(Idle);
            Assert.True(Screen.BoolFadingToBlack);
            while (Screen.BoolFadingToBlack)
            {
                Assert.True(N < StepCap, "the first fade-in never finished");
                Step(Idle);
            }
            return this;
        }
    }

    private sealed record Snapshot(
        bool PlayerALIVE, double PlayerHealth, int PowerUps, int ScreenMessages, bool GameOver, bool Paused);

    private static Snapshot Snap(GameScreen s) => new(
        s.Game.Player.PlayerALIVE, s.Game.Player.PlayerHealth, s.Game.Pools.PowerUps.Count,
        s.Effects.ScreenMessages.Count, s.Game.GAME_Over, s.Game.GAME_Paused);

    [Fact]
    public void FlagOn_TypingTODW_InPlay_ChangesNothing()
    {
        var rig = new Rig(On).Settle();
        var twin = new Rig(On).Settle();
        Assert.Equal(twin.N, rig.N);
        var before = Snap(rig.Screen);
        Assert.Equal(before, Snap(twin.Screen));
        Assert.True(before.PlayerALIVE);
        Assert.False(before.GameOver);

        // 2009: t added a test message (:6660-6667), o a SUPERWEAPON power-up (:6685-6689), d killed the player
        // (:6715), w set health to 0 (:6717). One key per step, then all four in one step.
        foreach (var key in new[] { "t", "o", "d", "w", "todw" })
        {
            rig.Step(Typed(key));
            twin.Step(KeyDownOnly);

            var after = Snap(rig.Screen);
            Assert.Equal(Snap(twin.Screen), after);
            Assert.Equal(twin.List.Requests, rig.List.Requests);
            Assert.True(after.PlayerALIVE, key);
            Assert.Equal(before.PlayerHealth, after.PlayerHealth);
            Assert.Equal(before.PowerUps, after.PowerUps);
            Assert.False(after.GameOver, key);
            var messages = rig.Screen.Effects.ScreenMessages;
            Assert.DoesNotContain(Enumerable.Range(0, messages.Count).Select(i => messages[i]!.Text), t => t == "**** the ****");
        }

        Assert.Equal(twin.Fake.Calls, rig.Fake.Calls);
        Assert.Empty(rig.Changes);
    }

    [Fact]
    public void FlagOn_P_StillTogglesPause_StageUnchanged()
    {
        var rig = new Rig(On).Settle();
        Assert.False(rig.Screen.Game.GAME_Paused);

        rig.Step(PauseAndTypedP); // :6608-6614
        Assert.True(rig.Screen.Game.GAME_Paused);
        Assert.Equal(0, rig.Screen.Game.GAME_CurrentStage);

        rig.Step(PauseAndTypedP);
        Assert.False(rig.Screen.Game.GAME_Paused);
        Assert.Equal(0, rig.Screen.Game.GAME_CurrentStage);
    }
}
