using System.Reflection;
using SuitShoot.Game;

namespace SuitShoot.Tests;

/// <summary><see cref="GameConstants"/> against frmSuitShoot.cs:25-732 and the derived values of :1136-1155.</summary>
public class GameConstantsTests
{
    [Fact]
    public void ScreenScoresAndPools_Match2009()
    {
        Assert.Equal(300, GameConstants.GAMEWIDTH);
        Assert.Equal(450, GameConstants.GAMEHEIGHT);
        Assert.Equal(60, GameConstants.BOTTOMBARHEIGHT);

        Assert.Equal(10, GameConstants.DIAMONDSCORE);
        Assert.Equal(20, GameConstants.CLUBSCORE);
        Assert.Equal(50, GameConstants.HEARTSSCORE);
        Assert.Equal(100, GameConstants.SPADESSCORE);

        Assert.Equal(700, GameConstants.MAXnumberOfEnemies);
        Assert.Equal(300, GameConstants.MaxnumberOfPbullets);
        Assert.Equal(100, GameConstants.MAXnumberOfEbullets);
    }

    [Fact]
    public void MovementEnergyAndPowerUp_Match2009()
    {
        Assert.Equal(400.0, GameConstants.ShipRestSpeed);
        Assert.Equal(-550.0, GameConstants.speedBullet);
        Assert.Equal(17.0, GameConstants.PlayerHealthRechargeTime);
        Assert.Equal(12.0, GameConstants.PlayerShieldRechargeTime);
        Assert.Equal(25000, GameConstants.TimeOfSuperGunMS);
        Assert.Equal(150, GameConstants.PowerUpYSpeed);
    }

    /// <summary>
    /// Easier guns, a deviation (decision 2026-11-14): 2009 had TimeBetweenBullets { 0.16, 0.08, 0.06 } (:492),
    /// EnergySlowDownMultiple 2.5 (:345) and BulletEnergyCost { 0.8, 0.4, 0.0 } (:493).
    /// </summary>
    [Fact]
    public void Guns_AreEasierThan2009_FasterFireHalfSlowDownHalfDrain()
    {
        double[] interval2009 = [0.16, 0.08, 0.06];
        double[] cost2009 = [0.8, 0.4, 0.0];

        Assert.Equal(new[] { 0.16 / 1.5, 0.08 / 1.5, 0.06 / 1.5 }, GameConstants.TimeBetweenBullets);
        Assert.Equal(1.25, GameConstants.EnergySlowDownMultiple);
        Assert.Equal(new[] { 0.8 / 3, 0.4 / 3, 0.0 }, GameConstants.BulletEnergyCost);
        Assert.Equal(2.5 / 2, GameConstants.EnergySlowDownMultiple);

        // The ratios go through a division and back, so they are compared to 1e-12 (the rounding is about 1e-17).
        for (var level = 0; level < 3; level++)
        {
            var interval = GameConstants.TimeBetweenBullets[level];
            Assert.True(Math.Abs((interval * 1.5) - interval2009[level]) < 1e-12, $"level {level}: interval {interval}");
        }

        foreach (var level in new[] { GameConstants.BLUE, GameConstants.RED })
        {
            var drain = GameConstants.BulletEnergyCost[level] / GameConstants.TimeBetweenBullets[level];
            var drain2009 = cost2009[level] / interval2009[level];
            Assert.True(Math.Abs(drain - (drain2009 / 2)) < 1e-12, $"level {level}: drain {drain} vs 2009 {drain2009}");
        }
    }

    [Fact]
    public void ShipSizeAndHitBox_AreComputedAs2009()
    {
        Assert.Equal(41, GameConstants.ShipWidth);
        Assert.Equal(45, GameConstants.ShipHeight);

        Assert.Equal(27, GameConstants.ShipHitBoxWidth);
        Assert.Equal(29, GameConstants.ShipHitBoxHeight);
        Assert.Equal((int)(0.6666 * 41), GameConstants.ShipHitBoxWidth);
        Assert.Equal((int)(0.6666 * 45), GameConstants.ShipHitBoxHeight);
    }

    [Fact]
    public void HeartsMoveBarrier_IsGameHeightTimesScreenPercentage()
    {
        // Same expression as frmSuitShoot.cs:1143, so bit-equal.
        Assert.Equal(450 * 0.3333, GameConstants.heartsMoveBarrier);
        Assert.True(Math.Abs(GameConstants.heartsMoveBarrier - 149.985) < 1e-9, $"{GameConstants.heartsMoveBarrier}");
    }

    [Fact]
    public void StageGunSelection_IsThe2009Table()
    {
        int[,] expected = { { 0, 0, 1, 2, 2, 0, 0, 1, 1, 2, 2, 2 }, { 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1 } };
        var actual = GameConstants.stageGunSelection;

        Assert.Equal(2, actual.GetLength(0));
        Assert.Equal(12, actual.GetLength(1));
        for (var row = 0; row < 2; row++)
        {
            for (var stage = 0; stage < 12; stage++)
            {
                Assert.True(expected[row, stage] == actual[row, stage], $"[{row},{stage}]: expected {expected[row, stage]}, got {actual[row, stage]}");
            }
        }
    }

    [Fact]
    public void GameTotalDistance_IsRestSpeedTimesTotalTime()
    {
        Assert.Equal(600000, GameConstants.GAME_TotalTime);
        Assert.Equal(12, GameConstants.GAME_NumberOfStages);
        Assert.Equal(240000000, GameConstants.GAME_TotalDistance);
        Assert.Equal((int)400.0 * 600000, GameConstants.GAME_TotalDistance);
    }

    [Fact]
    public void StageDistances_MatchThe2009LoopAndTheLiteral()
    {
        double[] portions = [1, 2, 2, 2, 3, 3, 2, 2, 2, 2, 2, 1];
        Assert.Equal(portions, GameConstants.stage_Portion_Values);

        // frmSuitShoot.cs:1150-1155 recomputed here.
        var total = (int)400.0 * 600000;
        double sum = 0;
        for (var i = 0; i < 12; i++) sum += portions[i];
        Assert.Equal(24.0, sum);

        var recomputed = new int[12];
        for (var j = 0; j < 12; j++)
        {
            if (j > 0)
                recomputed[j] = (int)(recomputed[j - 1] + ((portions[j] / sum) * total));
            else recomputed[j] = (int)((portions[j] / sum) * total);
        }

        Assert.Equal(recomputed, GameConstants.stage_Distance_Values);
        Assert.Equal(
            new[] { 10000000, 30000000, 50000000, 70000000, 100000000, 130000000, 150000000, 170000000, 190000000, 210000000, 230000000, 240000000 },
            GameConstants.stage_Distance_Values);
    }

    [Fact]
    public void FormWidthAdjustment_IsLeftOut_FormHeightAdjustmentIsKeptForTheMenuDust()
    {
        var names = typeof(GameConstants)
            .GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Select(m => m.Name)
            .ToList();

        Assert.DoesNotContain("FORMWIDTHADJUSTMENT", names);
        Assert.Contains("GAMEWIDTH", names); // the reflection sees the class's constants at all

        // frmSuitShoot.cs:54, read by ProcessDustBitsForMenus (:3248).
        Assert.Equal(26, GameConstants.FORMHEIGHTADJUSTMENT);
    }
}
