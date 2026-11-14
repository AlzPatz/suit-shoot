using SuitShoot.Engine;
using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="PlayerModel"/> against the 2009 code (frmSuitShoot.cs). Every expected value is recomputed here with the
/// same double expressions in the same order as frmSuitShoot.cs, with frameTIME → StepTime.Seconds and the ms sources
/// → StepTime.Ms; nothing is a hand-rounded constant.
/// </summary>
public class PlayerModelTests
{
    private static InputState Input(
        bool left = false, bool right = false, bool thrust = false, bool fire = false, bool superGun = false,
        bool mouseLeft = false, bool mouseRight = false, bool mouseMoved = false, double mouseX = 0) =>
        new(left, right, thrust, fire, superGun, mouseLeft, mouseRight, mouseMoved, mouseX);

    private static PlayerModel Model() => new(new FastRandom(1));

    /// <summary>Steps <paramref name="steps"/> times from step <paramref name="first"/>; returns the next step number.</summary>
    private static int Run(PlayerModel model, InputState input, int steps, int first = 0)
    {
        for (var i = 0; i < steps; i++) model.Step(input, new StepTime(first + i));
        return first + steps;
    }

    [Fact]
    public void FreshModel_MatchesResetGameVariables()
    {
        var m = Model();
        Assert.Equal(1.0 * ((GAMEHEIGHT - ShipDistanceFromBottom) - (ShipHeight)), m.PlayerYInitial); // :1466
        Assert.Equal(405.0, m.PlayerYInitial);
        Assert.Equal(m.PlayerYInitial, m.PlayerY);
        Assert.Equal(150.0, m.PlayerX); // :1469
        Assert.Equal(TimeBetweenBullets[BLUE], m.bulletTImeCount); // :1471
        Assert.True(m.PlayerALIVE);
        Assert.Equal(GameConstants.PlayerHealth, m.PlayerHealth);
        Assert.Equal(GameConstants.PlayerShield, m.PlayerShield);
        Assert.Equal(GameConstants.RealGunEnergy, m.RealGunEnergy);
        Assert.Equal(BLUE, m.playerPowerLevel);
        Assert.Equal(GunType.SINGLE, m.playerGunType);
        Assert.Equal(0, m.PlayerNumberSuperBoost);
        Assert.False(m.boolIsSuperGun);
        Assert.False(m.boolShipHit);
        Assert.Equal(Math.Pow(MaxRealEnergy, 1 / 3d), m.MaxLinearEnergy); // :1164
        Assert.Equal(Math.Pow(PlayerMaxHealth, 1 / 3d), m.MaxLinearShield); // :1169 (computed from health in 2009)
    }

    [Fact]
    public void Walls_AreTheEdgesOfThePlayArea_Not2009s21And272()
    {
        // Deviation (decision 2026-11-11): 2009 walled the centre at (ShipWidth / 2) + 1 and
        // (GAMEWIDTH - FormEdgeBar) - (ShipWidth / 2) (frmSuitShoot.cs:6455-6462).
        Assert.Equal(21, (ShipWidth / 2) + 1);
        Assert.Equal(272, (GAMEWIDTH - FormEdgeBar) - (ShipWidth / 2));
        Assert.Equal(0, PlayerXMinimum);
        Assert.Equal(300, PlayerXMaximum);
    }

    /// <summary>
    /// Holding Left or Right from the centre for 120 steps (2 s): the ship's centre reaches the wall (0 or 300) exactly,
    /// never passes it, and each wall hit halves and reverses PlayerXSpeed (:6458, :6463), step for step against a
    /// mirror of :6435-6463 with the deviated walls.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ArrowHeld_ReachesTheWall_NeverPassesIt_AndEachWallHalvesAndReversesSpeed(bool right)
    {
        var m = Model();
        double x = 1.0 * (GAMEWIDTH / 2), v = 0;
        Assert.Equal(x, m.PlayerX);
        Assert.Equal(v, m.PlayerXSpeed);
        var wall = right ? 300.0 : 0.0;
        var wallHits = 0;

        for (var n = 0; n < 120; n++)
        {
            m.Step(Input(right: right, left: !right), new StepTime(n));

            if (right) v += (PlayerXAcceleration * StepTime.Seconds); // :6435
            else v -= (PlayerXAcceleration * StepTime.Seconds); // :6436
            x += (v * StepTime.Seconds); // :6441
            if (v < 0) { if (v < -HorizontalMaxSpeed) v = -HorizontalMaxSpeed; } // :6444-6446
            else { if (v > HorizontalMaxSpeed) v = HorizontalMaxSpeed; } // :6450
            var capped = v;
            var hit = false;
            if (x < 0) { x = 0; v = -v / 2; hit = true; } // :6455-6458, wall 0 (2009: 21)
            if (x > GAMEWIDTH) { x = GAMEWIDTH; v = -v / 2; hit = true; } // :6460-6463, wall 300 (2009: 272)

            Assert.Equal(x, m.PlayerX);
            Assert.Equal(v, m.PlayerXSpeed);
            Assert.InRange(m.PlayerX, 0.0, 300.0);
            if (hit)
            {
                wallHits++;
                Assert.Equal(wall, m.PlayerX);
                Assert.Equal(-capped / 2, m.PlayerXSpeed); // smash to a stop: halved and reversed
                Assert.Equal(right ? -1 : 1, Math.Sign(m.PlayerXSpeed));
            }
        }

        // From 150 the first hit comes after about 34 steps, then the ship bounces back to the wall again.
        Assert.True(wallHits >= 2, $"wall hits {wallHits}");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Released_BrakesWithoutFlippingSign(bool right)
    {
        var m = Model();
        var next = Run(m, Input(right: right, left: !right), 5);
        var prev = m.PlayerXSpeed;
        var sign = Math.Sign(prev);
        Assert.Equal(right ? 1 : -1, sign);

        for (var i = 0; i < 20; i++)
        {
            m.Step(Input(), new StepTime(next + i));
            var expected = prev / (1.0 + (HorizontalBrakingFactor * StepTime.Seconds)); // :6439
            Assert.Equal(expected, m.PlayerXSpeed);
            Assert.Equal(sign, Math.Sign(m.PlayerXSpeed));
            Assert.True(Math.Abs(m.PlayerXSpeed) < Math.Abs(prev), $"step {i}: {m.PlayerXSpeed} vs {prev}");
            prev = m.PlayerXSpeed;
        }
    }

    [Fact]
    public void FireBlueSingle60Steps_MatchesTheThresholdAndEnergy()
    {
        var m = Model();
        Assert.Equal(22, ShipHeight / 2); // bmpShip.Height / 2 (:6549, bmpShip = ShipNewSmallest)
        double count = TimeBetweenBullets[BLUE]; // :1471
        double energy = GameConstants.RealGunEnergy; // :1485
        int expectedShots = 0, totalShots = 0;

        for (var n = 0; n < 60; n++)
        {
            double x = m.PlayerX, y = m.PlayerY, ys = m.PlayerYSpeed;
            m.Step(Input(fire: true), new StepTime(n));

            var fires = count > (TimeBetweenBullets[BLUE]
                + ((TimeBetweenBullets[BLUE] * EnergySlowDownMultiple) * (1 - (energy / MaxRealEnergy)))); // :6538-6539
            if (fires)
            {
                energy -= BulletEnergyCost[BLUE]; // :6542
                if (energy < 1) energy = 1; // :6543
                count = 0; // :6545
                expectedShots++;
            }
            var lin = Math.Pow(energy, 1 / 3d); // :2108 (no recharge while firing, :2110)
            energy = lin * lin * lin; // :2123
            count += StepTime.Seconds; // :2995

            Assert.Equal(fires ? 1 : 0, m.Shots.Count);
            if (n == 0) Assert.Empty(m.Shots); // (0.16 / 1.5) > (0.16 / 1.5) is false
            if (n == 1) Assert.Single(m.Shots);
            foreach (var shot in m.Shots)
                Assert.Equal(new ShotEvent(x, y - (ShipHeight / 2), 0, speedBullet - ys, BLUE), shot); // :6549
            totalShots += m.Shots.Count;
        }

        Assert.Equal(expectedShots, totalShots);
        Assert.Equal(energy, m.RealGunEnergy);
        Assert.Equal(count, m.bulletTImeCount);
    }

    /// <summary>Holds FIRE and THRUST until the first shot; returns the shots and the state they were fired from.</summary>
    private static (ShotEvent[] Shots, double X, double Y, double YSpeed) FirstShot(PlayerModel m)
    {
        for (var n = 0; n < 10; n++)
        {
            double x = m.PlayerX, y = m.PlayerY, ys = m.PlayerYSpeed;
            m.Step(Input(fire: true, thrust: true), new StepTime(n));
            if (m.Shots.Count > 0) return (m.Shots.ToArray(), x, y, ys);
        }
        throw new InvalidOperationException("no shot in 10 steps");
    }

    [Fact]
    public void Double_FirstShotGivesTwoEvents()
    {
        var m = Model();
        m.SetStage(2);
        Assert.Equal((GunType)stageGunSelection[0, 2], m.playerGunType);
        Assert.Equal(GunType.DOUBLE, m.playerGunType);
        Assert.Equal(BLUE, m.playerPowerLevel);

        var (shots, x, y, ys) = FirstShot(m);
        Assert.NotEqual(0.0, ys);
        var expected = new[]
        {
            new ShotEvent(x - 4, y - 5, 0, speedBullet - ys, BLUE), // :6525
            new ShotEvent(x + 4, y - 5, 0, speedBullet - ys, BLUE), // :6526
        };
        Assert.Equal(expected, shots);
    }

    [Fact]
    public void Triple_FirstShotGivesThreeEvents()
    {
        var m = Model();
        m.SetStage(3);
        Assert.Equal((GunType)stageGunSelection[0, 3], m.playerGunType);
        Assert.Equal(GunType.TRIPLE, m.playerGunType);
        Assert.Equal(BLUE, m.playerPowerLevel);

        var (shots, x, y, ys) = FirstShot(m);
        Assert.NotEqual(0.0, ys);
        var expected = new[]
        {
            new ShotEvent(x, y - (ShipHeight / 2), 0, speedBullet - ys, BLUE), // :6493
            new ShotEvent(x - 8, y, 0, speedBullet - ys, BLUE), // :6494
            new ShotEvent(x + 8, y, 0, speedBullet - ys, BLUE), // :6495
        };
        Assert.Equal(expected, shots);
    }

    [Fact]
    public void ShieldRecharge_FromZero_ReachesFullOnTheComputedStep()
    {
        var m = Model();
        m.TakeBulletHit();
        m.TakeBulletHit();
        Assert.Equal(0.0, m.PlayerShield);
        Assert.Equal(GameConstants.PlayerHealth, m.PlayerHealth);

        var maxLin = Math.Pow(PlayerMaxHealth, 1 / 3d); // :1169 (MaxLinearShield from PlayerMaxHealth)
        var full = maxLin * maxLin * maxLin;
        double shield = 0;
        var fullStep = -1;

        for (var n = 0; n < 2000; n++)
        {
            m.Step(Input(), new StepTime(n));
            var lin = Math.Pow(shield, 1 / 3d); // :2164
            lin += StepTime.Seconds * (maxLin / (1.0 * PlayerShieldRechargeTime)); // :2167
            if (lin > maxLin) lin = maxLin; // :2169
            shield = lin * lin * lin; // :2209

            Assert.Equal(shield, m.PlayerShield);
            if (shield == full) { fullStep = n; break; }
            Assert.NotEqual(full, m.PlayerShield); // not full one step early
        }

        Assert.True(fullStep >= 0);
        Assert.Equal(full, m.PlayerShield);
        // Sanity only (provisional): a linear gauge refilled over 12 s fills in about 12·60 = 720 steps; the exact step
        // is the mirror's above, this range just guards against the wrong recharge time.
        Assert.InRange(fullStep + 1, 715, 725);
    }

    [Fact]
    public void HealthRecharge_From20_ReachesFullOnTheComputedStep()
    {
        var m = Model();
        m.TakeBulletHit();
        m.TakeBulletHit();
        for (var i = 0; i < 4; i++) m.TakeCollisionHit();
        Assert.Equal(0.0, m.PlayerShield);
        Assert.Equal(20.0, m.PlayerHealth);

        var maxLin = Math.Pow(PlayerMaxHealth, 1 / 3d); // :1167
        var full = maxLin * maxLin * maxLin;
        double health = 20;
        var fullStep = -1;

        for (var n = 0; n < 2000; n++)
        {
            m.Step(Input(), new StepTime(n));
            var lin = Math.Pow(health, 1 / 3d); // :2153
            lin += StepTime.Seconds * (maxLin / (1.0 * PlayerHealthRechargeTime)); // :2156
            if (lin > maxLin) lin = maxLin; // :2158
            health = lin * lin * lin; // :2200

            Assert.Equal(health, m.PlayerHealth);
            if (health == full) { fullStep = n; break; }
            Assert.NotEqual(full, m.PlayerHealth); // not full one step early
        }

        Assert.True(fullStep >= 0);
        Assert.Equal(full, m.PlayerHealth);
        Assert.True(m.PlayerALIVE);
    }

    private static void AssertHitFlags(PlayerModel m)
    {
        Assert.True(m.boolShipHit);
        Assert.Equal(0, m.ShipHitCount);
        Assert.Equal(0, m.shipJudderMovement);
    }

    [Fact]
    public void BulletDamage_ShieldFirstThenHealth()
    {
        var m = Model();
        m.TakeBulletHit();
        AssertHitFlags(m);
        Assert.Equal(50.0, m.PlayerShield);
        Assert.Equal(100.0, m.PlayerHealth);
        m.TakeBulletHit();
        AssertHitFlags(m);
        Assert.Equal(0.0, m.PlayerShield);
        Assert.Equal(100.0, m.PlayerHealth);
        m.TakeBulletHit();
        AssertHitFlags(m);
        Assert.Equal(0.0, m.PlayerShield);
        Assert.Equal(GameConstants.PlayerHealth - BulletDamageToHealth, m.PlayerHealth);
        Assert.Equal(70.0, m.PlayerHealth);
    }

    [Fact]
    public void BulletDamage_ShieldBelowDamage_LeavesShieldAndHitsHealth()
    {
        var m = Model();
        m.TakeCollisionHit();
        AssertHitFlags(m);
        m.TakeCollisionHit();
        AssertHitFlags(m);
        Assert.Equal(40.0, m.PlayerShield);
        Assert.Equal(100.0, m.PlayerHealth);

        m.TakeBulletHit(); // 40 < BulletDamageToShield: no partial absorb (:3409-3417)
        AssertHitFlags(m);
        Assert.Equal(40.0, m.PlayerShield);
        Assert.Equal(70.0, m.PlayerHealth);
    }

    [Fact]
    public void HitFlash_Lasts200MsBySumOfStepMs()
    {
        var m = Model();
        var n = Run(m, Input(), 5);
        m.TakeBulletHit();

        var sum = 0;
        var counted = 0;
        var cleared = false;
        for (; !cleared && counted < 100; n++)
        {
            m.Step(Input(), new StepTime(n));
            sum += new StepTime(n).Ms; // :1990
            counted++;
            Assert.InRange(Math.Abs(m.shipJudderMovement), 0, maxJudderMovement);
            if (sum <= ShipHitDuration) Assert.True(m.boolShipHit, $"step {counted}: sum {sum}");
            else
            {
                Assert.False(m.boolShipHit); // :2987 strict >
                cleared = true;
            }
        }

        Assert.True(cleared);
        Assert.Equal(13, counted); // any 12 consecutive Ms sum to exactly 200, so the 13th clears it
    }

    [Fact]
    public void MouseMove_SetsShipXThenWallsClamp()
    {
        var m = Model();
        m.Step(Input(mouseMoved: true, mouseX: 200), new StepTime(0));
        Assert.Equal(200.0, m.PlayerX);
        // Walls 0 and 300 (decision 2026-11-11; 2009 clamped these to 272 and 21, :6457, :6462).
        m.Step(Input(mouseMoved: true, mouseX: 290), new StepTime(1));
        Assert.Equal(290.0, m.PlayerX);
        m.Step(Input(mouseMoved: true, mouseX: 10), new StepTime(2));
        Assert.Equal(10.0, m.PlayerX);
        m.Step(Input(mouseMoved: true, mouseX: 300), new StepTime(3));
        Assert.Equal(300.0, m.PlayerX);
        m.Step(Input(mouseMoved: true, mouseX: 0), new StepTime(4));
        Assert.Equal(0.0, m.PlayerX);
        m.Step(Input(mouseMoved: true, mouseX: 310), new StepTime(5));
        Assert.Equal(300.0, m.PlayerX); // :6462
        m.Step(Input(mouseMoved: true, mouseX: -10), new StepTime(6));
        Assert.Equal(0.0, m.PlayerX); // :6457
    }

    [Fact]
    public void MouseLeft_FiresLikeSpace()
    {
        var mouse = Model();
        var key = Model();
        for (var n = 0; n < 2; n++)
        {
            mouse.Step(Input(mouseLeft: true), new StepTime(n));
            key.Step(Input(fire: true), new StepTime(n));
            Assert.Equal(key.Shots.ToArray(), mouse.Shots.ToArray());
        }
        Assert.Single(mouse.Shots); // step 1 fires
    }

    [Fact]
    public void MouseRight_ThrustsLikeUp()
    {
        var m = Model();
        m.Step(Input(mouseRight: true), new StepTime(0));
        var ys = 0 + YAcc * StepTime.Seconds; // :6562
        Assert.Equal(ys, m.PlayerYSpeed);
        Assert.Equal(m.PlayerYInitial - (maxDistanceMoveForward * (ys / MaxYSpeed)), m.PlayerY); // :2960
        Assert.Equal(405.0, m.PlayerYInitial);
    }

    [Fact]
    public void SuperGun_ActivatesAndEndsAfterTimeOfSuperGunMS()
    {
        var m = Model();
        m.CollectSuperBoost();
        Assert.Equal(1, m.PlayerNumberSuperBoost);

        m.Step(Input(superGun: true), new StepTime(0));
        Assert.True(m.boolIsSuperGun);
        Assert.Equal(0, m.PlayerNumberSuperBoost);
        Assert.Equal(YELLOW, m.playerPowerLevel);

        var sum = 0;
        var ended = false;
        for (var n = 1; n < 5000 && !ended; n++)
        {
            m.Step(Input(), new StepTime(n));
            sum += new StepTime(n).Ms; // :1929
            if (sum > TimeOfSuperGunMS) // :1931
            {
                Assert.False(m.boolIsSuperGun);
                Assert.Equal(stageGunSelection[1, 0], m.playerPowerLevel); // :1937
                Assert.Equal(BLUE, m.playerPowerLevel);
                ended = true;
            }
            else
            {
                Assert.True(m.boolIsSuperGun);
                Assert.Equal(YELLOW, m.playerPowerLevel);
            }
        }
        Assert.True(ended);
    }

    [Fact]
    public void CollectSuperBoost_CapsAtFour()
    {
        var m = Model();
        for (var i = 0; i < 6; i++) m.CollectSuperBoost();
        Assert.Equal(4, m.PlayerNumberSuperBoost); // :3570-3572
    }

    [Fact]
    public void Warnings_FreshModelEmitsNothing()
    {
        var m = Model();
        m.Step(Input(), new StepTime(0));
        Assert.Empty(m.Warnings);
    }

    [Fact]
    public void Warnings_ShieldAtZero_ShieldCriticalOnly()
    {
        var m = Model();
        m.TakeBulletHit();
        m.TakeBulletHit();
        m.Step(Input(), new StepTime(0));
        Assert.Contains(PlayerWarning.ShieldCritical, m.Warnings);
        Assert.DoesNotContain(PlayerWarning.HullCritical, m.Warnings);
    }

    [Fact]
    public void Warnings_HealthAt20_HullCriticalOnly()
    {
        var m = Model();
        m.TakeBulletHit();
        m.TakeBulletHit();
        for (var i = 0; i < 4; i++) m.TakeCollisionHit();
        m.Step(Input(), new StepTime(0));
        Assert.Contains(PlayerWarning.HullCritical, m.Warnings);
        Assert.DoesNotContain(PlayerWarning.ShieldCritical, m.Warnings);
    }
}
