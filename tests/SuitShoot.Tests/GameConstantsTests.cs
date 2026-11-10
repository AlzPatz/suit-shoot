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
