using SuitShoot.Engine;
using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="GameModel"/> against the 2009 GAME branch (frmSuitShoot.cs:1912-2022), UpdateGame (:2953-3048),
/// UpdateGameStage (:3052-3176), UpdateArrays (:4540-4895) and CollisionDetection (:3266-3597). Expected values are
/// recomputed with the same expressions as the code; step numbers come from the strict &gt; timers as the operator's
/// comment on the ticket states them. StepTime(n) is always fed with consecutive n so the Ms sums hold.
/// </summary>
public class GameModelTests
{
    private static readonly InputState Idle = new(false, false, false, false, false, false, false, false, 0);

    private static InputState Held(bool thrust = false, bool fire = false, bool superGun = false) =>
        new(false, false, thrust, fire, superGun, false, false, false, 0);

    private static GameModel New(int seed, StageProperties[]? stages = null) => new(new FastRandom(seed), stages);

    /// <summary>The 2009 table with every MaxNumberOfEnemies 0, so AddEnemy's room check (:4022) never adds a suit.</summary>
    private static StageProperties[] NoSpawn()
    {
        var stages = StageTable.SetUpGameProperties();
        for (var i = 0; i < stages.Length; i++) stages[i].MaxNumberOfEnemies = 0;
        return stages;
    }

    // ---- Scores (frmSuitShoot.cs:3305-3360) -------------------------------------------------------------------------

    [Theory]
    [InlineData(DIAMONDS, 10)]
    [InlineData(CLUBS, 20)]
    [InlineData(HEARTS, 50)]
    [InlineData(SPADES, 100)]
    public void YellowBullet_OnSuit_KillsAndScoresBySuitType(int suitType, int score)
    {
        var expected = suitType switch
        {
            DIAMONDS => DIAMONDSCORE, // frmSuitShoot.cs:3327
            CLUBS => CLUBSCORE, // :3330
            HEARTS => HEARTSSCORE, // :3333
            _ => SPADESSCORE, // :3336
        };
        Assert.Equal(score, expected);

        var stages = StageTable.SetUpGameProperties();
        var m = New(11, stages);
        var suit = new NastySuit(suitType, 150, 100, 0, 0, stages[0], false, new FastRandom(12));
        Assert.True(m.Pools.Enemies.Add(suit));
        Assert.True(m.Pools.PlayerBullets.Add(new Bullet(150, 100, 0, 0, YELLOW)));

        m.Step(new StepTime(0), Idle);

        Assert.Equal(expected, m.PlayerScore);
        Assert.Equal(1, m.TotalEnemiesKilledThisRound); // :3346
        Assert.False(suit.ISALIVE); // :3349
        Assert.True(suit.JUSTDIE); // :3350
        var ev = Assert.Single(m.Events.OfType<SuitDestroyed>());
        Assert.InRange(ev.ParticleCount, MinNumParticlesFromEnemy, MaxNumParticlesFromEnemy - 1); // :3354
        Assert.Equal(suit.XPosition, ev.X);
        Assert.Equal(suit.YPosition, ev.Y);
        Assert.Equal(YELLOW, m.Pools.PlayerBullets[0]!.ColourType);
        Assert.True(m.Pools.PlayerBullets[0]!.Alive); // YELLOW keeps HitsLeft 10 (:3317-3319)
    }

    // ---- Edge suits (deviation, decision 2026-11-11: the ship's centre walls are 0 and 300, not 21 and 272) ----------

    private static InputState Arrow(bool right, bool fire) => new(!right, right, false, fire, false, false, false, false, 0);

    /// <summary>
    /// A suit at the spawn range's edges (rnd(5, 295), EnemeySpawnEdges) is hit by the one SINGLE-gun bullet fired on
    /// the step the held arrow pushes the ship into the nearest wall. 2009's walls (21, 272) left these out of reach:
    /// a bullet from x 21 spans 18..24, a suit at 5 spans −4..14.
    /// </summary>
    [Theory]
    [InlineData(5, false, 0.0)]
    [InlineData(295, true, 300.0)]
    public void EdgeSuit_IsStruckByOneSingleBullet_FromTheShipAgainstTheNearestWall(int suitX, bool right, double wall)
    {
        // The wall step from a probe twin with the same seed: Fire does not change the ship's X before the clamp.
        var probe = New(21, NoSpawn());
        var wallStep = -1;
        for (var n = 0; n < 200 && wallStep < 0; n++)
        {
            probe.Step(new StepTime(n), Arrow(right, fire: false));
            Assert.InRange(probe.Player.PlayerX, 0.0, 300.0);
            if (probe.Player.PlayerX == wall) wallStep = n;
        }
        Assert.True(wallStep > 0, "the ship never reached the wall");

        var stages = NoSpawn();
        var m = New(21, stages);
        Assert.Equal(GunType.SINGLE, m.Player.playerGunType);
        var suit = new NastySuit(DIAMONDS, suitX, 100, 0, 0, stages[0], false, new FastRandom(12));
        Assert.True(m.Pools.Enemies.Add(suit));

        var n2 = 0;
        for (; n2 < wallStep; n2++) m.Step(new StepTime(n2), Arrow(right, fire: false));
        m.Step(new StepTime(n2++), Arrow(right, fire: true)); // fire on the wall step only
        Assert.Equal(wall, m.Player.PlayerX);
        Assert.Equal(1, m.Pools.PlayerBullets.Count);
        var bullet = m.Pools.PlayerBullets[0]!;
        Assert.Equal(wall, bullet.XPosition); // fired from the ship's centre (:6549)

        var killedOn = -1;
        for (var i = 0; i < 120 && killedOn < 0; i++, n2++)
        {
            m.Step(new StepTime(n2), Idle);
            if (!suit.ISALIVE) killedOn = i;
        }
        Assert.True(killedOn >= 0, "the edge suit was never hit");
        Assert.Equal(1, m.TotalEnemiesKilledThisRound);
        Assert.Equal(DIAMONDSCORE, m.PlayerScore);
    }

    // ---- Distance and the stage change (frmSuitShoot.cs:1997, :2000-2001, :3057) ------------------------------------

    private static int Pseudo(int distance)
    {
        var left = GAME_PsuedoDistance - (int)((1.0 * distance / (1.0 * stage_Distance_Values[GAME_NumberOfStages - 2])) * 1.0 * GAME_PsuedoDistance); // :2000
        if (left < 0) left = 0; // :2001
        return left;
    }

    [Fact]
    public void Distance_AtRest_Adds6666PerStep_StageChangesOnThe1501stStep()
    {
        var m = New(2, NoSpawn());
        var perStep = (int)((ShipRestSpeed + 0.0) * (StepTime.Seconds * 1000)); // :1997 with PlayerYSpeed 0
        Assert.Equal(6666, perStep);

        var n = 0;
        for (; n < 1500; n++)
        {
            var before = m.GAME_CurrentDistance;
            Assert.Equal(0.0, m.Player.PlayerYSpeed);
            m.Step(new StepTime(n), Idle);
            Assert.Equal(before + perStep, m.GAME_CurrentDistance);
            Assert.Equal(Pseudo(m.GAME_CurrentDistance), m.GAME_CurrentPSuedoDistanceLeft);
        }

        Assert.Equal(0, m.GAME_CurrentStage);
        Assert.Equal(1500 * perStep, m.GAME_CurrentDistance);
        Assert.True(m.GAME_CurrentDistance <= stage_Distance_Values[0]);
        Assert.False(m.boolCurrentlyBetweenStages);

        m.Step(new StepTime(n), Idle); // step index 1500, the 1501st update

        Assert.True(m.GAME_CurrentDistance > stage_Distance_Values[0]); // :3057 strict >
        Assert.Equal(1, m.GAME_CurrentStage);
        Assert.True(m.boolCurrentlyBetweenStages); // :3099
        Assert.Equal(0, m.GAME_CurrentPauseBetweenStages); // :3100
    }

    [Fact]
    public void Distance_Thrusting_ReachesTheStageChangeSooner()
    {
        var m = New(3, NoSpawn());
        var thrust = Held(thrust: true);
        var mirror = 0;
        int? mirrorChange = null;
        int? modelChange = null;

        for (var n = 0; n < 1501 && modelChange == null; n++)
        {
            var PlayerYSpeed = m.Player.PlayerYSpeed; // read before the step, as :1997 precedes Input (:2012)
            mirror += (int)((ShipRestSpeed + PlayerYSpeed) * (StepTime.Seconds * 1000));
            if (mirrorChange == null && mirror > stage_Distance_Values[0]) mirrorChange = n;

            m.Step(new StepTime(n), thrust);

            Assert.Equal(mirror, m.GAME_CurrentDistance);
            if (m.GAME_CurrentStage == 1) modelChange = n;
        }

        Assert.NotNull(modelChange);
        Assert.Equal(mirrorChange, modelChange);
        Assert.True(modelChange < 1500); // earlier than step index 1500 (the 1501st) at rest
        Assert.True(m.Player.PlayerYSpeed > 0);
    }

    // ---- The pause between stages (frmSuitShoot.cs:2006-2009, :3099-3100, :4546-4571) -------------------------------

    [Fact]
    public void StagePause_HoldsSpawningUntilTheStep91AfterTheChange()
    {
        var stages = StageTable.SetUpGameProperties();
        var m = New(4);

        var n = 0;
        while (m.GAME_CurrentStage == 0 && n < 2000)
        {
            m.Step(new StepTime(n), Idle);
            n++;
        }
        var c = n - 1;
        Assert.Equal(1, m.GAME_CurrentStage);
        Assert.Equal(1500, c); // at rest, as in Distance_AtRest_…

        // The change step itself: flag set, counter 0, no spawn (UpdateArrays skips CalculateEnemiesToAdd, :4568).
        Assert.True(m.boolCurrentlyBetweenStages);
        Assert.Equal(0, m.GAME_CurrentPauseBetweenStages);
        Assert.Equal(0, m.Spawn.TotalEnemiesDeployedThisRound);
        Assert.DoesNotContain(m.Events, e => e is StageMessages);

        var msSum = 0;
        for (var k = 1; k <= 90; k++)
        {
            var t = new StepTime(c + k);
            msSum += t.Ms;
            m.Step(t, Idle);

            Assert.True(m.boolCurrentlyBetweenStages);
            Assert.Equal(msSum, m.GAME_CurrentPauseBetweenStages); // += Ms before UpdateGame (:2008)
            Assert.Equal(0, m.Spawn.TotalEnemiesDeployedThisRound);
            Assert.DoesNotContain(m.Events, e => e is StageMessages);
        }
        Assert.Equal(GAME_PauseBetweenStagesMS, msSum);
        Assert.Equal(1500, m.GAME_CurrentPauseBetweenStages); // exactly 1500 is not > 1500 (:4546)

        m.Step(new StepTime(c + 91), Idle);

        Assert.False(m.boolCurrentlyBetweenStages); // :4550
        Assert.Equal(0, m.GAME_CurrentPauseBetweenStages); // :4551
        var msg = Assert.Single(m.Events.OfType<StageMessages>()); // :4556-4560
        Assert.Equal(stages[1].stageDescription, msg.stageDescription);
        Assert.Equal(stages[1].stageMessage, msg.stageMessage);

        // Spawning resumes: the deploy counter was reset on c+91 (:3633-3636), so it passes the stage-1 interval
        // (TimeBetweenEnemies at rest) after 31 more increments (30 steps of Ms sum to exactly 500).
        Assert.Equal(500, stages[1].TimeBetweenEnemies);
        for (var k = 92; k <= 122 && m.Spawn.TotalEnemiesDeployedThisRound == 0; k++)
        {
            m.Step(new StepTime(c + k), Idle);
        }
        Assert.True(m.Spawn.TotalEnemiesDeployedThisRound > 0);
    }

    // ---- The kill-ratio power-up drop (frmSuitShoot.cs:3083-3089) ---------------------------------------------------

    [Theory]
    [InlineData(5)]
    [InlineData(3)]
    public void StageChange_DropsOnePowerUp_OnlyWhenKillRatioAboveThreshold(int killed)
    {
        var stages = StageTable.SetUpGameProperties();
        var m = New(5);
        for (var i = 0; i < 5; i++)
        {
            m.Spawn.AddEnemy(DIAMONDS, i < killed ? 150 : 50, 100, 0, 0, Formation.SINGLE, false);
        }
        Assert.Equal(5, m.Spawn.TotalEnemiesDeployedThisRound);
        m.Pools.PlayerBullets.Add(new Bullet(150, 100, 0, 0, YELLOW));

        m.Step(new StepTime(0), Idle);
        Assert.Equal(killed, m.TotalEnemiesKilledThisRound);
        Assert.Equal(5, m.Spawn.TotalEnemiesDeployedThisRound);

        var drop = ((1.0 * killed) / (1.0 * 5)) > stages[0].percentageNeedForPowerUp; // :3083, strict >
        Assert.Equal(killed == 5, drop); // 1.0 > 0.6; 0.6 is not > 0.6

        m.GAME_CurrentDistance = stage_Distance_Values[0];
        m.Step(new StepTime(1), Idle);
        Assert.Equal(1, m.GAME_CurrentStage);
        Assert.Equal(0, m.TotalEnemiesKilledThisRound); // :3096

        if (drop)
        {
            var p = Assert.Single(Enumerable.Range(0, m.Pools.PowerUps.Count).Select(i => m.Pools.PowerUps[i]!));
            Assert.Equal(PowerUp.PowerUpType.SUPERWEAPON, p.Type);
            Assert.Equal((double)-PowerUpYSpeed, p.YPos); // added after this step's power-up move (:3037-3041 precede :3045)
            Assert.Equal(100, p.YSpeed); // the literal 100 of :3087
            Assert.InRange(p.XPos, (double)EnemeySpawnEdges, (double)(GAMEWIDTH - EnemeySpawnEdges - 1)); // rnd.Next(lb, ub) excludes ub
            Assert.True(p.Alive);
        }
        else
        {
            Assert.Equal(0, m.Pools.PowerUps.Count);
        }
    }

    [Fact]
    public void StageChange_WithNothingDeployed_DropsNothing()
    {
        var m = New(6);
        Assert.Equal(0, m.Spawn.TotalEnemiesDeployedThisRound);
        Assert.True(double.IsNaN((1.0 * m.TotalEnemiesKilledThisRound) / (1.0 * m.Spawn.TotalEnemiesDeployedThisRound)));

        m.GAME_CurrentDistance = stage_Distance_Values[0];
        m.Step(new StepTime(0), Idle);

        Assert.Equal(1, m.GAME_CurrentStage);
        Assert.Equal(0, m.Pools.PowerUps.Count);
    }

    // ---- Power-up pickup and the SUPERGUN (frmSuitShoot.cs:3537-3595, :1926-1948, :6415-6423) ----------------------

    [Fact]
    public void PowerUpPickup_ThenSuperGun_Lasts1500Steps_StopsOnThe1501st()
    {
        var m = New(7, NoSpawn());
        var PlayerX = m.Player.PlayerX;
        var PlayerY = m.Player.PlayerY;
        var p = new PowerUp((int)(PlayerX + 8), (int)(PlayerY + 8), PowerUp.PowerUpType.SUPERWEAPON, 0);

        // :3545-3561: a ship hit-box corner inside the 22x22 star box.
        var A = ((PlayerX - (ShipHitBoxWidth / 2)) > (p.XPos - (StarWidth / 2))) && ((PlayerX - (ShipHitBoxWidth / 2)) < (p.XPos + (StarWidth / 2)));
        var B = ((PlayerX + (ShipHitBoxWidth / 2)) > (p.XPos - (StarWidth / 2))) && ((PlayerX + (ShipHitBoxWidth / 2)) < (p.XPos + (StarWidth / 2)));
        var C = ((PlayerY - (ShipHitBoxHeight / 2)) > (p.YPos - (StarHeight / 2))) && ((PlayerY - (ShipHitBoxHeight / 2)) < (p.YPos + (StarHeight / 2)));
        var D = ((PlayerY + (ShipHitBoxHeight / 2)) > (p.YPos - (StarHeight / 2))) && ((PlayerY + (ShipHitBoxHeight / 2)) < (p.YPos + (StarHeight / 2)));
        Assert.True((A || B) && (C || D));

        Assert.True(m.Pools.PowerUps.Add(p));
        var n = 0;
        m.Step(new StepTime(n++), Idle);

        Assert.Equal(PlayerX, m.Player.PlayerX); // the ship and the power-up did not move, so the check above held
        Assert.Equal(PlayerY, m.Player.PlayerY);
        Assert.False(p.Alive); // :3564
        Assert.Equal(1, m.Player.PlayerNumberSuperBoost); // :3569
        Assert.Single(m.Events.OfType<PowerUpCollected>()); // :3582

        // Step a: A held starts the gun (:6417-6423); the timer block ran before Input, so no message yet.
        m.Step(new StepTime(n++), Held(superGun: true));
        Assert.True(m.Player.boolIsSuperGun);
        Assert.Equal(0, m.Player.TimeCountSuperGun);
        Assert.Equal(0, m.Player.PlayerNumberSuperBoost);
        Assert.Equal(YELLOW, m.Player.playerPowerLevel);
        Assert.DoesNotContain(m.Events, e => e is SuperWeaponActive);

        var msSum = 0;
        for (var k = 1; k <= 1500; k++)
        {
            var t = new StepTime(n++);
            msSum += t.Ms;
            m.Step(t, Idle);

            Assert.True(m.Player.boolIsSuperGun);
            Assert.Equal(msSum, m.Player.TimeCountSuperGun); // :1929
            Assert.Single(m.Events.OfType<SuperWeaponActive>()); // :1942-1948
        }
        Assert.Equal(TimeOfSuperGunMS, msSum);
        Assert.Equal(25000, m.Player.TimeCountSuperGun); // exactly 25000 is not > 25000 (:1931)

        m.Step(new StepTime(n++), Idle); // a+1501

        Assert.False(m.Player.boolIsSuperGun); // :1934
        Assert.Equal(0, m.Player.TimeCountSuperGun); // :1935
        Assert.Equal(stageGunSelection[1, m.GAME_CurrentStage], m.Player.playerPowerLevel); // :1937
        Assert.DoesNotContain(m.Events, e => e is SuperWeaponActive);
    }

    // ---- Enemy bullets and game over (frmSuitShoot.cs:3374-3422, :2138-2146) ----------------------------------------

    [Fact]
    public void EnemyBullets_DamageShieldThenHealth_GameOverOnTheStepAfterHealthHitsZero()
    {
        var m = New(8, NoSpawn());
        var n = 0;

        var first = new Bullet(m.Player.PlayerX, m.Player.PlayerY, 0, 0, RED);
        Assert.True(m.Pools.EnemyBullets.Add(first));
        m.Step(new StepTime(n++), Idle);

        Assert.False(first.Alive); // :3401
        Assert.True(m.Player.boolShipHit); // :3404
        Assert.True(m.Player.PlayerShield < GameConstants.PlayerShield); // shield first (:3409-3412)
        Assert.True(m.Player.PlayerHealth > GameConstants.PlayerHealth - BulletDamageToHealth);

        var reached = false;
        for (var i = 0; i < 30 && !reached; i++)
        {
            m.Pools.EnemyBullets.Add(new Bullet(m.Player.PlayerX, m.Player.PlayerY, 0, 0, RED));
            m.Step(new StepTime(n++), Idle);
            reached = m.Player.PlayerHealth == 0;
        }
        Assert.True(reached);

        // The hit comes in CollisionDetection (:2016), after UpdateEnergies (:2014) in the same step.
        Assert.True(m.Player.PlayerALIVE);
        Assert.False(m.GAME_Over);
        Assert.False(m.boolJustGameOver);

        m.Step(new StepTime(n++), Idle);
        Assert.False(m.Player.PlayerALIVE); // :2140
        Assert.True(m.GAME_Over); // :2145
        Assert.True(m.boolJustGameOver); // :2146

        m.Step(new StepTime(n++), Idle);
        Assert.True(m.GAME_Over);
    }

    // ---- Stage climb, weapon upgrades, final stage end (frmSuitShoot.cs:3061-3167) ----------------------------------

    [Fact]
    public void StageClimb_RaisesWeaponUpgrades_KillsAllOnFinalStage_EndsOnTime()
    {
        var m = New(9, NoSpawn());
        var n = 0;
        NastySuit? suit = null;

        for (var stage = 0; stage < GAME_NumberOfStages - 1; stage++)
        {
            Assert.Equal(stage, m.GAME_CurrentStage);
            if (stage == GAME_NumberOfStages - 2)
            {
                suit = new NastySuit(DIAMONDS, 50, 100, 0, 0, StageTable.SetUpGameProperties()[stage], false, new FastRandom(1));
                m.Pools.Enemies.Add(suit);
            }

            m.GAME_CurrentDistance = stage_Distance_Values[stage];
            m.Step(new StepTime(n++), Idle);

            var next = stage + 1;
            Assert.Equal(next, m.GAME_CurrentStage);
            var Gun = stageGunSelection[0, next] > stageGunSelection[0, next - 1]; // :3129
            var Power = stageGunSelection[1, next] > stageGunSelection[1, next - 1]; // :3130
            Assert.Equal((Gun || Power) && m.Player.PlayerALIVE, m.Events.OfType<WeaponUpgraded>().Any()); // :3133-3137
            Assert.Equal((GunType)stageGunSelection[0, next], m.Player.playerGunType); // :3166
            Assert.Equal(stageGunSelection[1, next], m.Player.playerPowerLevel); // :3167
            Assert.Equal((GAME_Stage)next, m.Spawn.GAME_CurrentFormationEnum); // :3120
        }

        Assert.Equal(GAME_NumberOfStages - 1, m.GAME_CurrentStage);
        Assert.NotNull(suit);
        Assert.False(suit!.ISALIVE); // :3111-3115
        Assert.True(suit.JUSTDIE);

        // Still in the pause after entering the last stage, so no final-row spawning runs; now the time runs out.
        m.GAME_CurrentTime = GAME_TotalTime;
        m.GAME_CurrentDistance = stage_Distance_Values[GAME_NumberOfStages - 1];
        Assert.True(m.Player.PlayerALIVE);
        m.Step(new StepTime(n++), Idle);

        Assert.True(m.GAME_Over); // :3067
        Assert.True(m.boolJustGameOver); // :3075
        Assert.True(m.boolCheckedTime); // :3076
        Assert.False(m.Player.PlayerALIVE); // EndOfGame :3073
        Assert.Equal(0.0, m.Player.PlayerHealth); // :3071
        Assert.Equal(0.0, m.Player.PlayerShield); // :3072
    }

    // ---- Paused (frmSuitShoot.cs:1913) ------------------------------------------------------------------------------

    [Fact]
    public void Paused_600Steps_ChangeNothing()
    {
        var m = New(10);
        var n = 0;
        for (var i = 0; i < 20; i++) m.Step(new StepTime(n++), Held(thrust: true, fire: true));
        m.Pools.EnemyBullets.Add(new Bullet(10, 10, 0, 50, RED));
        m.Pools.PowerUps.Add(new PowerUp(10, 10, PowerUp.PowerUpType.SUPERWEAPON, 100));

        object Snapshot() => (
            m.Player.PlayerX, m.Player.PlayerY, m.Player.PlayerYSpeed, m.Player.bulletTImeCount,
            m.GAME_CurrentDistance, m.GAME_CurrentTime, m.Spawn.EnemyDeploymentTimerCounter,
            m.GAME_CurrentPauseBetweenStages, m.PlayerScore,
            (m.Pools.Enemies.Count, m.Pools.PlayerBullets.Count, m.Pools.EnemyBullets.Count, m.Pools.PowerUps.Count),
            (m.Player.TimeCountSuperGun, m.Player.boolIsSuperGun, m.Player.PlayerHealth, m.Player.PlayerShield));

        Assert.True(m.Pools.PlayerBullets.Count > 0);
        Assert.True(m.Player.PlayerYSpeed > 0);
        var before = Snapshot();

        m.GAME_Paused = true;
        var held = Held(thrust: true, fire: true, superGun: true);
        for (var i = 0; i < 600; i++)
        {
            m.Step(new StepTime(n++), held);
            Assert.Empty(m.Events);
            Assert.Equal(before, Snapshot());
        }
    }

    // ---- PowerUp class, movement, cap and compaction (frmSuitShoot.cs:7480-7533, :3037-3041, :4861-4895) -----------

    [Fact]
    public void PowerUp_Ctor_SetsThe2009Fields()
    {
        var p = new PowerUp(12, -150, PowerUp.PowerUpType.SUPERWEAPON, 100); // :7495-7502
        Assert.Equal(12.0, p.XPos);
        Assert.Equal(-150.0, p.YPos);
        Assert.Equal(PowerUp.PowerUpType.SUPERWEAPON, p.Type);
        Assert.Equal(100, p.YSpeed);
        Assert.True(p.Alive);
    }

    [Fact]
    public void PowerUps_Fall_DieBelowTheScreen_CapAtFour_AndAreCompacted()
    {
        var m = New(13, NoSpawn());
        var falling = new PowerUp(50, 0, PowerUp.PowerUpType.SUPERWEAPON, 100);
        var leaving = new PowerUp(50, GAMEHEIGHT + 100, PowerUp.PowerUpType.SUPERWEAPON, 100);
        Assert.True(m.Pools.PowerUps.Add(falling));
        Assert.True(m.Pools.PowerUps.Add(leaving));
        Assert.Equal(MaxNumPowerUps, m.Pools.PowerUps.Capacity);

        const double frameTIME = StepTime.Seconds;
        var PlayerYSpeed = m.Player.PlayerYSpeed; // 0 at rest, after the step's Input too
        var y0 = falling.YPos;
        var y1 = leaving.YPos;
        m.Step(new StepTime(0), Idle);

        y0 += ((falling.YSpeed * frameTIME) + (PlayerYSpeed * DustSpeedScaler * frameTIME)); // :3039
        y1 += ((leaving.YSpeed * frameTIME) + (PlayerYSpeed * DustSpeedScaler * frameTIME));
        Assert.Equal(y0, falling.YPos);
        Assert.Equal(y1, leaving.YPos);
        Assert.True(falling.Alive);
        Assert.False(leaving.Alive); // :3040, past GAMEHEIGHT + 100
        Assert.Equal(1, m.Pools.PowerUps.Count); // compacted in the same step's UpdateArrays (:4861-4869)
        Assert.Same(falling, m.Pools.PowerUps[0]);

        for (var i = 0; i < 3; i++) Assert.True(m.Pools.PowerUps.Add(new PowerUp(50, 0, PowerUp.PowerUpType.SUPERWEAPON, 100)));
        Assert.False(m.Pools.PowerUps.Add(new PowerUp(50, 0, PowerUp.PowerUpType.SUPERWEAPON, 100))); // max 4 (:656, :3085)
        Assert.Equal(MaxNumPowerUps, m.Pools.PowerUps.Count);
    }

    // ---- Collision sizes (frmSuitShoot.cs:3289-3559) -----------------------------------------------------------------

    [Fact]
    public void CollisionHalves_AreThe2009IntDivisions()
    {
        Assert.Equal(3, BulletBlueWidth / 2);
        Assert.Equal(3, BulletBlueHeight / 2);
        Assert.Equal(9, EnemyWidth / 2);
        Assert.Equal(11, EnemyHeight / 2);
        Assert.Equal(13, ShipHitBoxWidth / 2);
        Assert.Equal(14, ShipHitBoxHeight / 2);
        Assert.Equal(11, StarWidth / 2);
        Assert.Equal(11, StarHeight / 2);
        Assert.Equal(50, ShipExplosionWidth / 2);
        Assert.Equal(50, ShipExplosionHeight / 2);
    }
}
