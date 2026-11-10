using SuitShoot.Engine;
using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="EffectsModel"/> stepped right after <see cref="GameModel.Step"/>, against the 2009 effects and message
/// sites of frmSuitShoot.cs (GameLoop :1913-2022, UpdateEnergies :2125-2248, UpdateGame :2957-3034, UpdateGameStage
/// :3133-3141, ProcessDustBitsForMenus :3191-3264, CollisionDetection :3354-3466, :3579-3586, AddDustBits :3601-3617,
/// UpdateArrays :4554-4952, AnimateAndDraw :5308, :5532, :5665, :5883-5894), plus the explosion frame bookkeeping
/// already landed in NastySuit and GameModel. Timers are mirrored with the same expressions and strict &gt;, reset to 0
/// as the operator's comment on the ticket states. StepTime(n) is always fed with consecutive n.
/// </summary>
public class EffectsModelTests
{
    private static readonly InputState Idle = new(false, false, false, false, false, false, false, false, 0);

    private static InputState Held(bool thrust = false, bool fire = false, bool superGun = false) =>
        new(false, false, thrust, fire, superGun, false, false, false, 0);

    /// <summary>The 2009 table with every MaxNumberOfEnemies 0, so no suit is ever spawned.</summary>
    private static StageProperties[] NoSpawn()
    {
        var stages = StageTable.SetUpGameProperties();
        for (var i = 0; i < stages.Length; i++) stages[i].MaxNumberOfEnemies = 0;
        return stages;
    }

    private static List<T> Items<T>(EntityPool<T> pool) where T : class =>
        Enumerable.Range(0, pool.Count).Select(i => pool[i]!).ToList();

    private static void Both(GameModel m, EffectsModel fx, StepTime t, InputState input)
    {
        m.Step(t, input);
        fx.Step(m, t, input);
    }

    private static FlashingTextDisplay AnyMessage(EffectsModel fx) =>
        new(LevelChangex, LevelChangey, "x", speedLevelChange, timeLevelChange, EffectsModel.fontLevelChange,
            EffectsModel.brushLevelChange, false, 0, fx.Latches);

    // ---- Pools (frmSuitShoot.cs:395-402, :467-470, :201-203, :969-976) ----------------------------------------------

    [Fact]
    public void Pools_CapAt350_200_200_20_AndRefuseTheNextAdd()
    {
        var fx = new EffectsModel(new FastRandom(1));
        var rnd = new FastRandom(2);

        Assert.Equal(350, MaxNumParticles);
        Assert.Equal(200, MaxNumExParticles);
        Assert.Equal(200, MAXnumberOfDustBits);
        Assert.Equal(20, MaxNumFlashingScreenMessages);
        Assert.Equal(MaxNumParticles, fx.Particles.Capacity);
        Assert.Equal(MaxNumExParticles, fx.ExParticles.Capacity);
        Assert.Equal(MAXnumberOfDustBits, fx.DustBits.Capacity);
        Assert.Equal(MaxNumFlashingScreenMessages, fx.ScreenMessages.Capacity);

        for (int i = 0; i < 350; i++) Assert.True(fx.Particles.Add(new Particle(150, 225, 0, 0, rnd)));
        Assert.False(fx.Particles.Add(new Particle(150, 225, 0, 0, rnd))); // the 351st
        Assert.Equal(350, fx.Particles.Count);

        for (int i = 0; i < 200; i++) Assert.True(fx.ExParticles.Add(new ExhaustParticle(150, 405, 1, 0, 0, ShipRestSpeed, false, exhaustwidth, rnd)));
        Assert.False(fx.ExParticles.Add(new ExhaustParticle(150, 405, 1, 0, 0, ShipRestSpeed, false, exhaustwidth, rnd))); // the 201st
        Assert.Equal(200, fx.ExParticles.Count);

        for (int i = 0; i < 200; i++) Assert.True(fx.DustBits.Add(new DustBit(0, -50, 0, 300)));
        Assert.False(fx.DustBits.Add(new DustBit(0, -50, 0, 300))); // the 201st
        Assert.Equal(200, fx.DustBits.Count);

        for (int i = 0; i < 20; i++) Assert.True(fx.ScreenMessages.Add(AnyMessage(fx)));
        Assert.False(fx.ScreenMessages.Add(AnyMessage(fx))); // the 21st
        Assert.Equal(20, fx.ScreenMessages.Count);
    }

    // ---- Suit kill debris (frmSuitShoot.cs:3354-3364) ---------------------------------------------------------------

    [Fact]
    public void SuitKill_SpawnsTheEventsParticleCount_AtTheSuit_WithItsSpeeds()
    {
        var stages = StageTable.SetUpGameProperties();
        var m = new GameModel(new FastRandom(11), NoSpawn());
        var fx = new EffectsModel(new FastRandom(21));
        var suit = new NastySuit(DIAMONDS, 150, 100, 30, 0, stages[0], false, new FastRandom(12));
        Assert.True(m.Pools.Enemies.Add(suit));
        Assert.True(m.Pools.PlayerBullets.Add(new Bullet(150, 100, 0, 0, YELLOW)));

        var t = new StepTime(0);
        Both(m, fx, t, Idle);

        var ev = Assert.Single(m.Events.OfType<SuitDestroyed>());
        Assert.InRange(ev.ParticleCount, MinNumParticlesFromEnemy, MaxNumParticlesFromEnemy - 1); // :3354 excludes 50
        Assert.Equal(150.0, ev.X);
        Assert.Equal(100.0, ev.Y);
        Assert.Equal(30.0, ev.XSpeed);
        Assert.Equal(ev.ParticleCount, fx.Particles.Count);

        // Replay the effects' generator: the exhaust spawn (:2962-2976) draws first, then the particles (:7573-7581).
        double PlayerYSpeed = m.Player.PlayerYSpeed;
        int intTemp4 = (int)(8 * (PlayerYSpeed / MaxYSpeed)) + 2;
        Assert.Equal(2, intTemp4);
        var r = new FastRandom(21);
        for (int k = 0; k < intTemp4; k++)
        {
            r.Next(2);
            r.Next(exhaustwidth + 1);
            r.NextDouble(); // the ExhaustParticle ctor's green (:7720)
        }

        for (int i = 0; i < fx.Particles.Count; i++)
        {
            var p = fx.Particles[i]!;
            var q = new Particle(ev.X, ev.Y, ev.XSpeed, ev.YSpeed, r);
            Assert.Equal(q.XSpeed, p.XSpeed); // (suitx / 1000.0) + sin·speed (:7578)
            Assert.Equal(q.YSpeed, p.YSpeed); // (suity / 1000.0) + cos·speed (:7579)
            Assert.True(p.Alive);
            // Spawned at (ev.X, ev.Y), then updated once in the same step (:5308-5311).
            Assert.Equal(ev.X + p.XSpeed * t.Ms, p.XPosition);
            Assert.Equal(ev.Y + (p.YSpeed * ((ShipRestSpeed + PlayerYSpeed) / (ShipRestSpeed))) * (1.0 * t.Ms), p.YPosition);
        }
    }

    [Fact]
    public void SuitKill_With340ParticlesPooled_StopsAt350()
    {
        var stages = StageTable.SetUpGameProperties();
        var m = new GameModel(new FastRandom(11), NoSpawn());
        var fx = new EffectsModel(new FastRandom(22));
        var seeds = new FastRandom(99);
        for (int i = 0; i < 340; i++) Assert.True(fx.Particles.Add(new Particle(150, 225, 0, 0, seeds)));

        m.Pools.Enemies.Add(new NastySuit(DIAMONDS, 150, 100, 0, 0, stages[0], false, new FastRandom(12)));
        m.Pools.PlayerBullets.Add(new Bullet(150, 100, 0, 0, YELLOW));
        Both(m, fx, new StepTime(0), Idle);

        var ev = Assert.Single(m.Events.OfType<SuitDestroyed>());
        Assert.True(ev.ParticleCount > 10);
        Assert.Equal(350, fx.Particles.Count); // :3358 numParticles < MaxNumParticles
    }

    // ---- Ship explosion (frmSuitShoot.cs:1917-1919, :2173-2197) -----------------------------------------------------

    [Fact]
    public void ShipDeath_100Particles_OnTheFirstRollover_FramesLastTwoSteps_EndsAt15()
    {
        var m = new GameModel(new FastRandom(30), NoSpawn());
        var fx = new EffectsModel(new FastRandom(31));
        m.Player.EndOfGame(); // PlayerALIVE false before step 0, so the mirror starts on step 0
        Assert.False(m.Player.PlayerALIVE);

        int timer = 0;
        int frame = 1;
        int rollovers = 0;
        var rolloverSteps = new List<int>();
        for (int n = 0; n < 40; n++)
        {
            var t = new StepTime(n);
            bool spawn = false;
            timer += t.Ms; // :1919
            if (timer > playerMillisecsBetweenExplosionFrames) // :2176
            {
                if (frame == 1) spawn = true; // :2179
                timer = 0; // :2192
                frame++; // :2193
                if (frame > numPlayerExplosionFrames) frame = 15; // :2195
                rollovers++;
                rolloverSteps.Add(n);
            }

            Both(m, fx, t, Idle);

            Assert.Equal(frame, m.playerExplosionFrame);
            Assert.Equal(timer, m.playerExplosionFrameTimer);
            Assert.Equal(spawn, m.Events.OfType<PlayerExploded>().Any());
            if (n == 0)
            {
                Assert.False(spawn); // one Ms (16 or 17) is never > 30
                Assert.Equal(0, fx.Particles.Count);
            }
            if (spawn)
            {
                Assert.Equal(1, n); // the second step after death: two Ms always sum past 30
                Assert.Equal(numParticlesWhenDie, fx.Particles.Count);
                var ev = Assert.Single(m.Events.OfType<PlayerExploded>());
                Assert.Equal(m.Player.PlayerX, ev.X);
                Assert.Equal(m.Player.PlayerY, ev.Y);
            }
            if (rollovers == 10) Assert.Equal(15, m.playerExplosionFrame);
            if (rollovers >= 10) Assert.Equal(15, m.playerExplosionFrame);
        }

        Assert.True(rolloverSteps.Count >= 10);
        for (int i = 1; i < rolloverSteps.Count; i++) Assert.Equal(2, rolloverSteps[i] - rolloverSteps[i - 1]); // 2 steps per frame
        Assert.Equal(15, m.playerExplosionFrame);
    }

    // ---- Suit explosion (frmSuitShoot.cs:6970-6975, :7268-7281, compaction :4573-4616) ------------------------------

    [Fact]
    public void SuitExplosion_FrameNumberFollowsTheMirror_DeadAndCompactedOnStepKPlus40()
    {
        var stages = StageTable.SetUpGameProperties();
        var m = new GameModel(new FastRandom(40), NoSpawn());
        var fx = new EffectsModel(new FastRandom(41));
        var suit = new NastySuit(DIAMONDS, 150, 100, 0, 0, stages[0], false, new FastRandom(12));
        m.Pools.Enemies.Add(suit);
        m.Pools.PlayerBullets.Add(new Bullet(150, 100, 0, 0, YELLOW));

        const int k = 0;
        Both(m, fx, new StepTime(k), Idle);
        Assert.False(suit.ISALIVE);
        Assert.Equal(0, suit.FrameNumber);

        double framecount = 0;
        int frameNumber = 1; // :6973 on the step after the kill
        var stepsInFrame = new Dictionary<int, int>();
        int? deadStep = null;
        for (int n = k + 1; n <= k + 45 && deadStep == null; n++)
        {
            framecount += StepTime.Seconds; // :7270
            if (framecount > timeBetweenExplosionFrames) // :7271
            {
                framecount = 0;
                frameNumber++; // :7274
            }

            Both(m, fx, new StepTime(n), Idle);

            if (frameNumber == 11) // :7275
            {
                deadStep = n;
                Assert.True(suit.ISDEAD); // :7279
                Assert.Equal(0, m.Pools.Enemies.Count); // compacted in the same step's UpdateArrays
            }
            else
            {
                Assert.Equal(frameNumber, suit.FrameNumber);
                Assert.False(suit.ISDEAD);
                Assert.Equal(1, m.Pools.Enemies.Count);
                stepsInFrame[frameNumber] = stepsInFrame.GetValueOrDefault(frameNumber) + 1;
            }
            if (n == k + 1) Assert.Equal(1, suit.FrameNumber);
        }

        Assert.Equal(k + 40, deadStep);
        // 3 steps make 0.05 and 4 make 0.0667 (> 0.06), so frames 2..10 last 4 steps each; frame 1 counts from k+1, so
        // it is seen on 3 steps (k+1..k+3) and the 4th increment (k+4) already shows frame 2.
        Assert.Equal(3, stepsInFrame[1]);
        for (int f = 2; f <= 10; f++) Assert.Equal(4, stepsInFrame[f]);
    }

    // ---- Exhaust (frmSuitShoot.cs:2957-2978, :5337, :5532-5535) -----------------------------------------------------

    [Fact]
    public void Exhaust_AtRest_TwoPerStep_AtTheShip()
    {
        var m = new GameModel(new FastRandom(50), NoSpawn());
        var fx = new EffectsModel(new FastRandom(51));

        for (int n = 0; n < 5; n++)
        {
            var t = new StepTime(n);
            var before = new HashSet<ExhaustParticle>(Items(fx.ExParticles));
            Both(m, fx, t, Idle);

            double PlayerYSpeed = m.Player.PlayerYSpeed;
            int intTemp4 = (int)(8 * (PlayerYSpeed / MaxYSpeed)) + 2; // :2962
            Assert.Equal(2, intTemp4);
            Assert.Equal(2 * (n + 1), fx.ExParticles.Count); // none has died yet

            var added = Items(fx.ExParticles).Where(e => !before.Contains(e)).ToList();
            Assert.Equal(intTemp4, added.Count);
            foreach (var e in added)
            {
                double offset = e.XPosition - (int)(m.Player.PlayerX);
                Assert.InRange(offset, -exhaustwidth, exhaustwidth); // distance 0..exhaustwidth, dir ±1 (:2970-2973)
                Assert.Equal(Math.Round(offset), offset);
                Assert.Equal(m.Player.PlayerY + 20 + e.YSpeed * t.Ms, e.YPosition); // y = PlayerY + 20 (:7710), then one update
                Assert.Equal(0.0, e.bluecolour); // no thrust: red/green (:7718)
                Assert.True(e.redcolour > 0.0);
            }
        }
    }

    [Fact]
    public void Exhaust_Thrusting_SpawnsTheSpeedFormulaCount_BlueGreen()
    {
        var m = new GameModel(new FastRandom(52), NoSpawn());
        var fx = new EffectsModel(new FastRandom(53));
        var thrust = Held(thrust: true);
        bool sawMoreThanTwo = false;

        for (int n = 0; n < 60; n++)
        {
            var t = new StepTime(n);
            var before = new HashSet<ExhaustParticle>(Items(fx.ExParticles));
            Both(m, fx, t, thrust);

            double PlayerYSpeed = m.Player.PlayerYSpeed;
            int intTemp4 = (int)(8 * (PlayerYSpeed / MaxYSpeed)) + 2; // :2962 with the post-step speed
            var added = Items(fx.ExParticles).Where(e => !before.Contains(e)).ToList();
            Assert.Equal(intTemp4, added.Count);
            if (intTemp4 > 2) sawMoreThanTwo = true;
            foreach (var e in added)
            {
                Assert.Equal(0.0, e.redcolour); // thrust: green/blue (:7725-7726)
                Assert.True(e.bluecolour > 0.0);
                Assert.InRange(e.XPosition - (int)(m.Player.PlayerX), -exhaustwidth, exhaustwidth);
                Assert.Equal(m.Player.PlayerY + 20 + e.YSpeed * t.Ms, e.YPosition);
            }
        }

        Assert.True(sawMoreThanTwo);
    }

    [Fact]
    public void Exhaust_PlayerDead_NoSpawn_AndTheTrailDoesNotMove()
    {
        var m = new GameModel(new FastRandom(54), NoSpawn());
        var fx = new EffectsModel(new FastRandom(55));
        int n = 0;
        for (; n < 3; n++) Both(m, fx, new StepTime(n), Idle);
        Assert.Equal(6, fx.ExParticles.Count);

        m.Player.EndOfGame();
        var ys = Items(fx.ExParticles).ToDictionary(e => e, e => e.YPosition);

        for (int i = 0; i < 10; i++, n++)
        {
            Both(m, fx, new StepTime(n), Idle);
            Assert.False(m.Player.PlayerALIVE);
            var now = Items(fx.ExParticles);
            Assert.All(now, e => Assert.True(ys.ContainsKey(e))); // nothing new (:2957)
            Assert.All(now, e => Assert.Equal(ys[e], e.YPosition)); // not updated while dead (:5337)
        }
    }

    // ---- Dust (frmSuitShoot.cs:3030-3034, :3191-3264, :3601-3617) ---------------------------------------------------

    [Fact]
    public void DustChance_IsThe3609Expression()
    {
        Assert.Equal(dustBitDensity, EffectsModel.DustChance(0));
        Assert.Equal(0.150, EffectsModel.DustChance(0));
        Assert.Equal(dustBitDensity + (((1.0 * MaxYSpeed) / (1.0 * MaxYSpeed)) * (1 - dustBitDensity) * DustDensityWithSpeedScaler),
            EffectsModel.DustChance(MaxYSpeed));
        Assert.Equal(dustBitDensity + (((1.0 * 100.0) / (1.0 * MaxYSpeed)) * (1 - dustBitDensity) * DustDensityWithSpeedScaler),
            EffectsModel.DustChance(100.0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(77)]
    public void AddDustBits_MatchesASameSeedReplay(int seed)
    {
        var fx = new EffectsModel(new FastRandom(seed));
        var r = new FastRandom(seed);
        var expected = new List<(int X, double YSpeed)>();

        for (int i = 0; i < 600; i++)
        {
            fx.AddDustBits(0);

            if (expected.Count < MAXnumberOfDustBits)
            {
                double temp = r.NextDouble();
                if (temp <= EffectsModel.DustChance(0))
                {
                    int x = r.Next(0, GAMEWIDTH);
                    double ys = (double)r.Next(MinDustSpeed, MaxDustSpeed);
                    expected.Add((x, ys));
                }
            }
        }

        Assert.True(expected.Count > 0);
        Assert.Equal(expected.Count, fx.DustBits.Count);
        for (int i = 0; i < expected.Count; i++)
        {
            var d = fx.DustBits[i]!;
            Assert.Equal((double)expected[i].X, d.XPosition);
            Assert.Equal(-50.0, d.YPosition);
            Assert.Equal(0.0, d.XSpeed);
            Assert.Equal(expected[i].YSpeed, d.YSpeed);
            Assert.InRange(d.YSpeed, MinDustSpeed, MaxDustSpeed - 1);
        }
    }

    [Fact]
    public void AddDustBits_StopsAt200()
    {
        var fx = new EffectsModel(new FastRandom(3));
        for (int i = 0; i < 3000; i++) fx.AddDustBits(MaxYSpeed);
        Assert.Equal(MAXnumberOfDustBits, fx.DustBits.Count); // :3605
    }

    [Fact]
    public void Dust_InStep_MovesWithTheShipSpeed_DiesPastGameHeightPlus100()
    {
        var m = new GameModel(new FastRandom(60), NoSpawn());
        var fx = new EffectsModel(new FastRandom(61));
        var live = new DustBit(100, 0, 0, 300);
        var dying = new DustBit(100, GAMEHEIGHT + 100, 0, 300);
        fx.DustBits.Add(live);
        fx.DustBits.Add(dying);

        Both(m, fx, new StepTime(0), Held(thrust: true));

        double PlayerYSpeed = m.Player.PlayerYSpeed;
        Assert.True(PlayerYSpeed > 0);
        Assert.Equal(0 + ((300 * StepTime.Seconds) + (PlayerYSpeed * DustSpeedScaler * StepTime.Seconds)), live.YPosition); // :3032
        Assert.True(live.Alive);
        Assert.False(dying.Alive); // :3033
        Assert.Same(live, fx.DustBits[0]);
        Assert.DoesNotContain(dying, Items(fx.DustBits)); // compacted the same step (:4716-4759)
    }

    [Fact]
    public void ProcessDustBitsForMenus_CompactsFirst_MovesByMs_KillsPast536()
    {
        Assert.Equal(536, GAMEHEIGHT + BOTTOMBARHEIGHT + FORMHEIGHTADJUSTMENT);

        var fx = new EffectsModel(new FastRandom(70));
        var dead = new DustBit(10, 100, 0, 300) { Alive = false };
        var live = new DustBit(20, 100, 0, 300);
        var edge = new DustBit(30, GAMEHEIGHT + BOTTOMBARHEIGHT + FORMHEIGHTADJUSTMENT, 0, 300);
        fx.DustBits.Add(dead);
        fx.DustBits.Add(live);
        fx.DustBits.Add(edge);

        var t = new StepTime(0);
        fx.ProcessDustBitsForMenus(t);

        Assert.DoesNotContain(dead, Items(fx.DustBits)); // compacted before the move (:3199-3241)
        Assert.Equal(100 + ((300 * ((1.0 * t.Ms) / 1000.0))), live.YPosition); // :3247
        Assert.True(live.Alive);
        Assert.False(edge.Alive); // :3248, still pooled until the next call's compaction
        Assert.Contains(edge, Items(fx.DustBits));
    }

    [Fact]
    public void ProcessDustBitsForMenus_AddsAtPlainDensity_AsASameSeedReplay()
    {
        var fx = new EffectsModel(new FastRandom(71));
        var r = new FastRandom(71);
        int adds = 0;

        for (int n = 0; n < 300; n++)
        {
            fx.ProcessDustBitsForMenus(new StepTime(n));

            Assert.True(fx.DustBits.Count < MAXnumberOfDustBits);
            bool add = r.NextDouble() <= (dustBitDensity); // :3257
            var fresh = Items(fx.DustBits).Where(d => d.YPosition == -50.0).ToList();
            if (add)
            {
                int x = r.Next(0, GAMEWIDTH);
                double ys = (double)r.Next(MinDustSpeed, MaxDustSpeed);
                var d = Assert.Single(fresh);
                Assert.Same(d, fx.DustBits[fx.DustBits.Count - 1]);
                Assert.Equal((double)x, d.XPosition);
                Assert.Equal(ys, d.YSpeed);
                adds++;
            }
            else
            {
                Assert.Empty(fresh);
            }
        }

        Assert.True(adds > 0);
    }

    // ---- Messages from events (frmSuitShoot.cs:1942-1948, :2125-2248, :3133-3141, :3579-3586, :4554-4564, :5883-5894)

    [Fact]
    public void StageChange_QueuesDescriptionAndMessage_OnStepCPlus91()
    {
        Assert.Equal(150, LevelChangex);
        Assert.Equal(225, LevelChangey);
        var stages = StageTable.SetUpGameProperties();
        var m = new GameModel(new FastRandom(80), NoSpawn());
        var fx = new EffectsModel(new FastRandom(81));

        m.GAME_CurrentDistance = stage_Distance_Values[0];
        const int c = 0;
        Both(m, fx, new StepTime(c), Idle);
        Assert.Equal(1, m.GAME_CurrentStage);

        for (int k = 1; k <= 90; k++)
        {
            Both(m, fx, new StepTime(c + k), Idle);
            Assert.Equal(0, fx.ScreenMessages.Count);
        }

        Both(m, fx, new StepTime(c + 91), Idle);
        Assert.Single(m.Events.OfType<StageMessages>());
        Assert.Equal(2, fx.ScreenMessages.Count);

        var a = fx.ScreenMessages[0]!;
        var b = fx.ScreenMessages[1]!;
        Assert.Equal(stages[1].stageDescription, a.Text); // :4556
        Assert.Equal(stages[1].stageMessage, b.Text); // :4559
        Assert.Equal((150, 225), (a.CentreX, a.CentreY));
        Assert.Equal((150, 245), (b.CentreX, b.CentreY));
        foreach (var msg in new[] { a, b })
        {
            Assert.Equal("fontLevelChange", msg.Font);
            Assert.Equal(ArgbColour.WhiteSmoke, msg.Colour);
            Assert.False(msg.Flash);
            Assert.Equal(0, msg.Type);
            Assert.True(msg.ALIVE);
        }

        // speedLevelChange / timeLevelChange: same timeline as a mirror message built with them.
        var twin = new FlashingTextDisplay(LevelChangex, LevelChangey, stages[1].stageDescription, speedLevelChange, timeLevelChange,
            EffectsModel.fontLevelChange, EffectsModel.brushLevelChange, false, 0, new FlashingTextLatches());
        twin.Update(new StepTime(c + 91));
        for (int k = 92; k < 400 && twin.ALIVE; k++)
        {
            var t = new StepTime(c + k);
            Both(m, fx, t, Idle);
            twin.Update(t);
            Assert.Equal(twin.End, a.End);
            Assert.Equal(twin.ALIVE, a.ALIVE);
        }
    }

    [Fact]
    public void AddStageMessages_NeedsRoomForBoth()
    {
        var fx = new EffectsModel(new FastRandom(82));
        for (int i = 0; i < 19; i++) fx.ScreenMessages.Add(AnyMessage(fx));
        fx.AddStageMessages("d", "m"); // 19 is not < MaxNumFlashingScreenMessages - 1 (:4554)
        Assert.Equal(19, fx.ScreenMessages.Count);

        var fx2 = new EffectsModel(new FastRandom(83));
        for (int i = 0; i < 18; i++) fx2.ScreenMessages.Add(AnyMessage(fx2));
        fx2.AddStageMessages("d", "m");
        Assert.Equal(20, fx2.ScreenMessages.Count);
        Assert.Equal("d", fx2.ScreenMessages[18]!.Text);
        Assert.Equal("m", fx2.ScreenMessages[19]!.Text);
    }

    [Fact]
    public void WeaponUpgraded_QueuesTheMessage()
    {
        var m = new GameModel(new FastRandom(84), NoSpawn());
        var fx = new EffectsModel(new FastRandom(85));
        m.GAME_CurrentDistance = stage_Distance_Values[0];
        Both(m, fx, new StepTime(0), Idle);
        Assert.Empty(m.Events.OfType<WeaponUpgraded>()); // stage 0 → 1 changes neither gun nor power
        m.GAME_CurrentDistance = stage_Distance_Values[1];
        Both(m, fx, new StepTime(1), Idle);
        Assert.Single(m.Events.OfType<WeaponUpgraded>());

        var msg = Assert.Single(Items(fx.ScreenMessages));
        Assert.Equal("WEAPON UPGRADED!", msg.Text); // :3137
        Assert.Equal((150, 336), (msg.CentreX, msg.CentreY));
        Assert.Equal((WeaponUpgradex, WeaponUpgradey), (msg.CentreX, msg.CentreY));
        Assert.Equal("fontWeaponUpgrade", msg.Font);
        Assert.Equal(ArgbColour.Red, msg.Colour);
        Assert.True(msg.Flash);
        Assert.Equal(0, msg.Type);
    }

    private static PowerUp PowerUpOnTheShip(GameModel m) =>
        new((int)(m.Player.PlayerX + 8), (int)(m.Player.PlayerY + 8), PowerUp.PowerUpType.SUPERWEAPON, 0);

    [Fact]
    public void PowerUpCollected_OneMessageWhileLatched()
    {
        var m = new GameModel(new FastRandom(86), NoSpawn());
        var fx = new EffectsModel(new FastRandom(87));

        m.Pools.PowerUps.Add(PowerUpOnTheShip(m));
        Both(m, fx, new StepTime(0), Idle);
        Assert.Single(m.Events.OfType<PowerUpCollected>());

        var msg = Assert.Single(Items(fx.ScreenMessages));
        Assert.Equal("Super Weapon Upgrade Collected", msg.Text); // :3582
        Assert.Equal((150, 430), (msg.CentreX, msg.CentreY));
        Assert.Equal((PowerUpCollectedx, PowerUpCollectedy), (msg.CentreX, msg.CentreY));
        Assert.Equal("fontPowerUpCollected", msg.Font);
        Assert.Equal(ArgbColour.Yellow, msg.Colour);
        Assert.True(msg.Flash);
        Assert.Equal(1, msg.Type);
        Assert.True(fx.Latches.boolIsPowerUp); // :3581

        // A second pickup while the first message lives adds nothing (:3579).
        m.Pools.PowerUps.Add(PowerUpOnTheShip(m));
        Both(m, fx, new StepTime(1), Idle);
        Assert.Single(m.Events.OfType<PowerUpCollected>());
        Assert.True(msg.ALIVE);
        Assert.Same(msg, Assert.Single(Items(fx.ScreenMessages)));
    }

    [Fact]
    public void SuperWeaponActive_EveryStep_OneMessageWhileLatched_ANewOneAfterItDies()
    {
        var m = new GameModel(new FastRandom(88), NoSpawn());
        var fx = new EffectsModel(new FastRandom(89));
        int n = 0;
        m.Pools.PowerUps.Add(PowerUpOnTheShip(m));
        Both(m, fx, new StepTime(n++), Idle);
        Both(m, fx, new StepTime(n++), Held(superGun: true));
        Assert.True(m.Player.boolIsSuperGun);

        var seen = new List<FlashingTextDisplay>();
        bool latchedBefore = fx.Latches.boolIsSuperGun;
        for (int i = 0; i < 120; i++, n++)
        {
            var before = new HashSet<FlashingTextDisplay>(Items(fx.ScreenMessages));
            Both(m, fx, new StepTime(n), Idle);
            Assert.Single(m.Events.OfType<SuperWeaponActive>());

            var added = Items(fx.ScreenMessages).Where(x => !before.Contains(x) && x.Type == 5).ToList();
            Assert.Equal(latchedBefore ? 0 : 1, added.Count); // :1942
            foreach (var msg in added)
            {
                Assert.Equal("SUPER WEAPON ACTIVE: F*CK EM UP!", msg.Text); // :1944
                Assert.Equal((150, 390), (msg.CentreX, msg.CentreY));
                Assert.Equal((TimeSGx, TimeSGy), (msg.CentreX, msg.CentreY));
                Assert.Equal("fontTimeLeft", msg.Font);
                Assert.Equal(ArgbColour.Cyan, msg.Colour);
                Assert.True(msg.Flash);
                seen.Add(msg);
            }

            var alive5 = Items(fx.ScreenMessages).Where(x => x.Type == 5 && x.ALIVE).ToList();
            Assert.True(alive5.Count <= 1);
            Assert.Equal(fx.Latches.boolIsSuperGun, alive5.Count == 1);
            latchedBefore = fx.Latches.boolIsSuperGun;
        }

        Assert.True(seen.Count >= 2); // the first one died, cleared the latch, and another was queued
    }

    [Fact]
    public void LowPower_FromDrainingTheGun_OneMessageWhileLatched()
    {
        Assert.Equal((30, 443), (LowWeaponx, LowWeapony));
        var m = new GameModel(new FastRandom(90), NoSpawn());
        var fx = new EffectsModel(new FastRandom(91));
        var fire = Held(fire: true);
        int n = 0;
        int messages = 0;
        bool sawWarning = false;

        for (; n < 8000 && messages < 2; n++)
        {
            var before = new HashSet<FlashingTextDisplay>(Items(fx.ScreenMessages));
            bool latched = fx.Latches.boolIsLowWeapon;
            m.Step(new StepTime(n), fire);
            bool warned = m.Player.Warnings.Contains(PlayerWarning.LowPower);
            fx.Step(m, new StepTime(n), fire);
            sawWarning |= warned;

            var added = Items(fx.ScreenMessages).Where(x => !before.Contains(x) && x.Type == 4).ToList();
            Assert.Equal(warned && !latched ? 1 : 0, added.Count); // :2125-2133
            foreach (var msg in added)
            {
                Assert.Equal("LOW POWER", msg.Text);
                Assert.Equal((30, 443), (msg.CentreX, msg.CentreY));
                Assert.Equal("fontLowWeapon", msg.Font);
                Assert.Equal(ArgbColour.Red, msg.Colour);
                Assert.True(msg.Flash);
                messages++;
            }
        }

        Assert.True(sawWarning);
        Assert.Equal(2, messages);
    }

    [Fact]
    public void ShieldAndHullCritical_ShareOneLatch()
    {
        Assert.Equal((250, 443), (LowShieldsAndHullx, LowShieldsAndHully));
        var m = new GameModel(new FastRandom(92), NoSpawn());
        var fx = new EffectsModel(new FastRandom(93));
        bool sawShield = false;
        bool sawHull = false;
        bool blocked = false;

        for (int n = 0; n < 200; n++)
        {
            if (n % 20 == 0 && n <= 80) m.Pools.EnemyBullets.Add(new Bullet(m.Player.PlayerX, m.Player.PlayerY, 0, 0, RED));
            var before = new HashSet<FlashingTextDisplay>(Items(fx.ScreenMessages));
            bool latched = fx.Latches.boolIsLowHealthOrShield;
            m.Step(new StepTime(n), Idle);
            var w = m.Player.Warnings;
            bool hull = w.Contains(PlayerWarning.HullCritical);
            bool shield = w.Contains(PlayerWarning.ShieldCritical);
            fx.Step(m, new StepTime(n), Idle);

            var added = Items(fx.ScreenMessages).Where(x => !before.Contains(x) && x.Type == 2).ToList();
            Assert.Equal((hull || shield) && !latched ? 1 : 0, added.Count); // :2221-2245
            if ((hull || shield) && latched) blocked = true;
            foreach (var msg in added)
            {
                Assert.Equal(hull ? "HULL CRITICAL" : "SHIELD CRITICAL", msg.Text); // :2228, :2241
                Assert.Equal((250, 443), (msg.CentreX, msg.CentreY));
                Assert.Equal("fontLowShieldsAndHull", msg.Font);
                Assert.Equal(ArgbColour.Red, msg.Colour);
                Assert.True(msg.Flash);
                sawHull |= hull;
                sawShield |= shield;
            }
        }

        Assert.True(m.Player.PlayerALIVE);
        Assert.True(sawShield);
        Assert.True(sawHull);
        Assert.True(blocked);
    }

    [Fact]
    public void TimeLeft_OnlyUnder20Seconds_Alive_AndNotGameOver()
    {
        Assert.Equal(20, (GAME_TotalTime - (GAME_TotalTime - 20000)) / 1000); // not < 20
        Assert.Equal(19, (GAME_TotalTime - (GAME_TotalTime - 19999)) / 1000);
        var m = new GameModel(new FastRandom(94), NoSpawn());
        var fx = new EffectsModel(new FastRandom(95));

        // GameModel.Step adds this step's Ms to GAME_CurrentTime; the warning (:5883) reads it afterwards.
        m.Step(new StepTime(0), Idle);
        m.GAME_CurrentTime = GAME_TotalTime - 20000;
        fx.Step(m, new StepTime(0), Idle);
        Assert.DoesNotContain(Items(fx.ScreenMessages), x => x.Type == 3);

        m.Step(new StepTime(1), Idle);
        m.GAME_CurrentTime = GAME_TotalTime - 19999;
        fx.Step(m, new StepTime(1), Idle);
        var msg = Assert.Single(Items(fx.ScreenMessages), x => x.Type == 3);
        Assert.Equal("WARNING - SHIP DESTRUCTION IMMINENT", msg.Text); // :5890
        Assert.Equal((150, 70), (msg.CentreX, msg.CentreY));
        Assert.Equal((TimeLeftx, TimeLefty), (msg.CentreX, msg.CentreY));
        Assert.Equal("fontTimeLeft", msg.Font);
        Assert.Equal(ArgbColour.Cyan, msg.Colour);
        Assert.True(msg.Flash);
        Assert.True(fx.Latches.boolIsTimeLeft); // :5889

        Both(m, fx, new StepTime(2), Idle);
        Assert.Single(Items(fx.ScreenMessages), x => x.Type == 3); // latched

        // Game over (and dead): none.
        var m2 = new GameModel(new FastRandom(96), NoSpawn());
        var fx2 = new EffectsModel(new FastRandom(97));
        m2.Player.EndOfGame();
        m2.Step(new StepTime(0), Idle);
        Assert.True(m2.GAME_Over);
        m2.GAME_CurrentTime = GAME_TotalTime - 1000;
        fx2.Step(m2, new StepTime(0), Idle);
        Assert.DoesNotContain(Items(fx2.ScreenMessages), x => x.Type == 3);
    }

    // ---- Paused (frmSuitShoot.cs:1913; AnimateAndDraw ran while paused) --------------------------------------------

    [Fact]
    public void Paused_NoSpawnMoveOrCompaction_ButParticlesExhaustAndMessagesStillUpdate()
    {
        var m = new GameModel(new FastRandom(100), NoSpawn());
        var fx = new EffectsModel(new FastRandom(101));
        var m2 = new GameModel(new FastRandom(100), NoSpawn());
        var fx2 = new EffectsModel(new FastRandom(101));

        int n = 0;
        for (; n < 3; n++)
        {
            Both(m, fx, new StepTime(n), Idle);
            Both(m2, fx2, new StepTime(n), Idle);
        }

        var dust = new DustBit(100, 50, 0, 300);
        var deadDust = new DustBit(120, 60, 0, 300) { Alive = false };
        fx.DustBits.Add(dust);
        fx.DustBits.Add(deadDust);
        var particle = new Particle(150, 225, 0, 0, new FastRandom(102));
        fx.Particles.Add(particle);
        var msg = new FlashingTextDisplay(150, 100, "x", speedPowerUpCollected, 1500, EffectsModel.fontTimeLeft, ArgbColour.Cyan, true, 0, fx.Latches);
        var msg2 = new FlashingTextDisplay(150, 100, "x", speedPowerUpCollected, 1500, EffectsModel.fontTimeLeft, ArgbColour.Cyan, true, 0, fx2.Latches);
        fx.ScreenMessages.Add(msg);
        fx2.ScreenMessages.Add(msg2);

        m.GAME_Paused = true;
        int exCount = fx.ExParticles.Count;
        int dustCount = fx.DustBits.Count;
        var exhaust = fx.ExParticles[0]!;
        double exhaustY = exhaust.YPosition;

        for (int k = 0; k < 100 && msg.ALIVE; k++, n++)
        {
            double px = particle.XPosition;
            double py = particle.YPosition;
            var t = new StepTime(n);
            Both(m, fx, t, Held(thrust: true, fire: true));
            Both(m2, fx2, t, Idle);

            Assert.Equal(exCount, fx.ExParticles.Count); // no exhaust spawn, no compaction
            Assert.Equal(dustCount, fx.DustBits.Count); // no dust spawn, the dead bit is not compacted
            Assert.Contains(deadDust, Items(fx.DustBits));
            Assert.Equal(50.0, dust.YPosition); // no dust move (:3030-3034 is in the not-paused block)
            Assert.Equal(msg2.End, msg.End); // messages update while paused (:5665-5671)
            Assert.Equal(msg2.Visible, msg.Visible);
            if (k == 89) Assert.False(msg.End);
            if (k == 90) Assert.True(msg.End);
            if (particle.Alive) Assert.True(particle.XPosition != px || particle.YPosition != py); // particles still move (:5308)
        }

        Assert.True(exhaust.YPosition != exhaustY || !exhaust.Alive); // exhaust still updates while alive (:5532)
    }
}
