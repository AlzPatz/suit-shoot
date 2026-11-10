using SuitShoot.Engine;
using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// The CalculateAI ref arguments, held as fields so they can be passed by ref, with the values UpdateGame passes
/// (frmSuitShoot.cs:3000-3002): frameTIME → StepTime.Seconds, timeBetweenExplosionFrames, ENEMIESMOVEAFTERHIT,
/// enemyBulletSpeed, and the shared tempBullet of frmSuitShoot.cs:393.
/// </summary>
internal sealed class AiArgs
{
    public double PlayerX = 150;
    public double PlayerY = 405;
    public double PlayerXSpeed = 0;
    public double FrameTIME = StepTime.Seconds;
    public double TimeBetweenFrames = timeBetweenExplosionFrames;
    public bool MoveAfterHit = ENEMIESMOVEAFTERHIT;
    public double PlayerYSpeed = 0;
    public Bullet TempBullet = new(0, 0, 0, 0, 0); // frmSuitShoot.cs:393
    public double BulletSpeedMulti = enemyBulletSpeed;
    public bool PlayerAlive = true;

    public void Step(NastySuit suit, int n) =>
        suit.CalculateAI(ref PlayerX, ref PlayerY, ref PlayerXSpeed, ref FrameTIME, ref TimeBetweenFrames,
            ref MoveAfterHit, ref PlayerYSpeed, ref TempBullet, ref BulletSpeedMulti, ref PlayerAlive, new StepTime(n));
}

/// <summary>
/// The four suits' movement against same-arithmetic mirrors of frmSuitShoot.cs:6966-7293 (frameTIME = StepTime.Seconds).
/// No expected value is a hand-rounded constant.
/// </summary>
public class NastySuitTests
{
    private static StageProperties Stage0() => StageTable.SetUpGameProperties()[0];

    [Fact]
    public void Diamond_FallsAtItsYSpeed_ForSixtySteps()
    {
        var stage = Stage0();
        const double v = 87.5, x0 = 123, y0 = -20;
        var suit = new NastySuit(DIAMONDS, x0, y0, 0, v, stage, false, new FastRandom(7));
        var args = new AiArgs();
        Assert.Equal(v, suit.YSpeed); // rndSpeed false keeps the given speed (frmSuitShoot.cs:6951)

        var y = y0;
        for (var n = 0; n < 60; n++)
        {
            args.Step(suit, n);
            y += (v * StepTime.Seconds) + (0.0 * StepTime.Seconds); // frmSuitShoot.cs:7261
            Assert.Equal(y, suit.YPosition);
            Assert.Equal(x0, suit.XPosition);
        }
    }

    [Fact]
    public void Club_KeepsX_AndSpeedsUpOnlyFromTheStepAfterThePlayerCrosses()
    {
        var stage = Stage0();
        const double x0 = 150, y0 = 100;
        Assert.True(y0 > NastySuit.NOACTIONBARRIERCLUBS * GAMEHEIGHT); // below the club barrier (frmSuitShoot.cs:7241)
        var suit = new NastySuit(CLUBS, x0, y0, 0, 0, stage, false, new FastRandom(5));
        Assert.Equal(stage.CLUBS_InitialSpeed, suit.YSpeed); // frmSuitShoot.cs:6948

        var args = new AiArgs { PlayerX = 50 };
        Assert.True(Math.Abs(args.PlayerX - x0) >= NastySuit.HalfWIDTHOFCLUBVPLAYERXCHECK);

        var y = y0;
        var ys = stage.CLUBS_InitialSpeed;
        var n = 0;
        for (; n < 30; n++)
        {
            args.Step(suit, n);
            y += (ys * StepTime.Seconds) + (0.0 * StepTime.Seconds); // frmSuitShoot.cs:7254
            Assert.Equal(x0, suit.XPosition);
            Assert.Equal(stage.CLUBS_InitialSpeed, suit.YSpeed);
            Assert.Equal(y, suit.YPosition);
        }

        // The player moves over the club: the crossing step sets clubAttacking (frmSuitShoot.cs:7243-7246) without
        // changing the speed; every later step adds cAcc, capped at cMaxSpeed (frmSuitShoot.cs:7234-7235).
        args.PlayerX = x0;
        args.Step(suit, n++);
        y += (ys * StepTime.Seconds) + (0.0 * StepTime.Seconds);
        Assert.Equal(stage.CLUBS_InitialSpeed, suit.YSpeed);
        Assert.Equal(y, suit.YPosition);
        Assert.Equal(x0, suit.XPosition);

        var capped = false;
        for (var i = 0; i < 150; i++, n++)
        {
            var before = suit.YSpeed;
            args.Step(suit, n);
            ys += stage.CLUBS_Acceleration; // frmSuitShoot.cs:7234
            if (ys > stage.CLUBS_MaxSpeed) ys = stage.CLUBS_MaxSpeed; // frmSuitShoot.cs:7235
            y += (ys * StepTime.Seconds) + (0.0 * StepTime.Seconds); // frmSuitShoot.cs:7254

            Assert.Equal(ys, suit.YSpeed);
            Assert.Equal(y, suit.YPosition);
            Assert.Equal(x0, suit.XPosition);
            Assert.True(suit.YSpeed <= stage.CLUBS_MaxSpeed, $"step {n}: {suit.YSpeed}");
            Assert.True(suit.YSpeed > before || suit.YSpeed == stage.CLUBS_MaxSpeed, $"step {n}: no acceleration");
            if (suit.YSpeed == stage.CLUBS_MaxSpeed) capped = true;
        }

        Assert.True(capped, "the run never reached CLUBS_MaxSpeed");
    }

    [Fact]
    public void Heart_AboveTheMoveBarrier_NeverHomes_ForFiftySeeds()
    {
        var stage = Stage0();
        Assert.Equal(GAMEHEIGHT * heartsMoveScreenPercentage, stage.HEARTS_MoveBarrier); // frmSuitShoot.cs:1143, :1196
        const double x0 = 150, y0 = 100;
        Assert.True(y0 <= stage.HEARTS_MoveBarrier);

        for (var seed = 0; seed < 50; seed++)
        {
            var suit = new NastySuit(HEARTS, x0, y0, 0, 0, stage, false, new FastRandom(seed));
            var args = new AiArgs { PlayerX = 60 };
            for (var n = 0; n < 300; n++)
            {
                args.Step(suit, n);
                Assert.Equal(0.0, suit.XSpeed);
                Assert.Equal(x0, suit.XPosition);
            }
        }
    }

    [Fact]
    public void Heart_BelowTheMoveBarrier_MatchesTheLotteryMirror()
    {
        var stage = Stage0();
        const int seed = 12345;
        const double x0 = 150, y0 = 160, v = 5;
        Assert.True(y0 > stage.HEARTS_MoveBarrier);

        var suit = new NastySuit(HEARTS, x0, y0, 0, v, stage, false, new FastRandom(seed));
        var args = new AiArgs { PlayerX = 60, PlayerY = 405 };

        var rnd = new FastRandom(seed);
        var noMoveBarrier = GAMEHEIGHT * NastySuit.NOACTIONBARRIERHEARTS; // frmSuitShoot.cs:6924
        bool active = false;
        double x = x0, y = y0, xs = 0, xacc = 0;
        var activatedAt = -1;

        for (var n = 0; n < 1000; n++)
        {
            args.Step(suit, n);

            // frmSuitShoot.cs:7147-7169
            if (!active && !(y <= stage.HEARTS_MoveBarrier) && y < noMoveBarrier)
            {
                var d = rnd.NextDouble();
                if (d > stage.HEARTS_MoveProb)
                {
                    active = true;
                    activatedAt = n;
                    var t = ((double)((args.PlayerY - y) / (v)));
                    xacc = (2.0 * ((x - args.PlayerX) / (Math.Pow(t, 2.0))));
                    xacc = xacc * (1.0 + (((rnd.NextDouble() * stage.HEARTS_Accuracey) - (stage.HEARTS_Accuracey / 2.0))));
                    xacc = xacc * -1.0;
                }
            }

            xs += (xacc * StepTime.Seconds); // frmSuitShoot.cs:7220
            x += (xs * StepTime.Seconds); // frmSuitShoot.cs:7223
            y += (v * StepTime.Seconds) + (0.0 * StepTime.Seconds); // frmSuitShoot.cs:7224

            Assert.True(y < noMoveBarrier, $"step {n}: left the lottery band");
            Assert.Equal(xs, suit.XSpeed);
            Assert.Equal(x, suit.XPosition);
            Assert.Equal(y, suit.YPosition);
        }

        Assert.True(activatedAt >= 0, "the heart never activated");
        Assert.NotEqual(0.0, suit.XSpeed);
    }
}

/// <summary>
/// Q2: the three counters add the step's StepTime.Ms (frmSuitShoot.cs:6979, :6988, :6989) and keep the 2009 resets.
/// </summary>
public class NastySuitQ2Tests
{
    private static StageProperties Stage0() => StageTable.SetUpGameProperties()[0];

    [Fact]
    public void Spade_TimeSinceLastBullet_GrowsByStepMs_ThousandAfterSixty()
    {
        var stage = Stage0();
        Assert.Equal(spadesFireRate, stage.SPADES_FireRate); // 10000: no reset can happen within 1000 ms
        var suit = new NastySuit(SPADES, 150, 100, 0, 0, stage, false, new FastRandom(3));
        var args = new AiArgs { PlayerX = 60 };

        Assert.Equal(0, suit.timeSinceLastBullet);
        for (var n = 0; n < 60; n++)
        {
            var before = suit.timeSinceLastBullet;
            args.Step(suit, n);
            Assert.Equal(before + new StepTime(n).Ms, suit.timeSinceLastBullet);
        }

        Assert.Equal(1000, suit.timeSinceLastBullet);
    }

    [Theory]
    [InlineData(SPADES)]
    [InlineData(HEARTS)]
    [InlineData(CLUBS)]
    [InlineData(DIAMONDS)]
    public void TimerSinceLastAction_ResetWhileMoving_GrowsByStepMsWhenFrozen(int suitType)
    {
        var stage = Stage0();

        // (a) Alive, MoveAfterHit = ENEMIESMOVEAFTERHIT: every suit's case ends with a reset
        // (frmSuitShoot.cs:7136, :7225, :7255, :7262).
        var moving = new NastySuit(suitType, 150, 100, 0, 50, stage, false, new FastRandom(11));
        var args = new AiArgs { PlayerX = 60 };
        for (var n = 0; n < 60; n++)
        {
            args.Step(moving, n);
            Assert.Equal(0, moving.timerSinceLastAction);
        }

        // (b) Hit (ISALIVE false) and MoveAfterHit false: only the Q2 line at frmSuitShoot.cs:6979 runs.
        var frozen = new NastySuit(suitType, 150, 100, 0, 50, stage, false, new FastRandom(11)) { ISALIVE = false };
        var frozenArgs = new AiArgs { PlayerX = 60, MoveAfterHit = false };
        for (var n = 0; n < 60; n++)
        {
            var before = frozen.timerSinceLastAction;
            frozenArgs.Step(frozen, n);
            Assert.Equal(before + new StepTime(n).Ms, frozen.timerSinceLastAction);
        }

        Assert.Equal(1000, frozen.timerSinceLastAction);
    }

    [Fact]
    public void Spade_PastTheFireThreshold_ResetsAndFiresThroughTempBullet()
    {
        var stage = Stage0() with { SPADES_FireRate = 0 };
        const double y0 = 100;
        Assert.True(y0 < GAMEHEIGHT * NastySuit.NOACTIONBARRIERSPADES); // may fire (frmSuitShoot.cs:7101)
        var suit = new NastySuit(SPADES, 150, y0, 0, 0, stage, false, new FastRandom(99));
        var args = new AiArgs { PlayerX = 60, PlayerY = 405 };

        var shots = 0;
        for (var n = 0; n < 3000; n++)
        {
            args.TempBullet.XSpeed = 0; // frmSuitShoot.cs:3000
            var before = suit.timeSinceLastBullet;
            var bx = suit.XPosition;
            var by = suit.YPosition;
            var grown = before + new StepTime(n).Ms; // Q2 (frmSuitShoot.cs:6988)
            var crossed = grown > stage.SPADES_FireRate; // frmSuitShoot.cs:7095

            args.Step(suit, n);

            Assert.Equal(crossed ? 0 : grown, suit.timeSinceLastBullet); // frmSuitShoot.cs:7098
            if (args.TempBullet.XSpeed != 0) // frmSuitShoot.cs:3004
            {
                shots++;
                Assert.True(crossed, $"step {n}: shot without crossing the threshold");
                // Fired before the position update (frmSuitShoot.cs:7108-7109, :7133-7134).
                Assert.Equal(bx, args.TempBullet.XPosition);
                Assert.Equal(by + NastySuit.DISTANCEBELOWENEMYTOPLACEBULLET, args.TempBullet.YPosition);
            }
        }

        // 1 % per crossing (frmSuitShoot.cs:7103): a miss over 3000 crossings is about 1e-13 for any seed.
        Assert.True(shots > 0, "no shot in 3000 crossings");
    }
}
