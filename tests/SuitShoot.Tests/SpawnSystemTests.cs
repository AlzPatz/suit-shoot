using SuitShoot.Engine;
using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// Spawning against the 2009 AddEnemy (frmSuitShoot.cs:4015-4538), CalculateEnemiesToAdd (frmSuitShoot.cs:3631-4012)
/// and the deploy timer (frmSuitShoot.cs:2004). Expected values come from the same expressions as the code.
/// </summary>
public class SpawnSystemTests
{
    private static (SpawnSystem s, GamePools pools, StageProperties[] stages) New(int seed, int stage = 0)
    {
        var pools = new GamePools();
        var stages = StageTable.SetUpGameProperties();
        var s = new SpawnSystem(pools, stages, new FastRandom(seed));
        if (stage > 0) s.SetStage(stage);
        return (s, pools, stages);
    }

    /// <summary>One step in the 2009 order: the increment (frmSuitShoot.cs:2004) then the check (:3674 via :4570).</summary>
    private static void Step(SpawnSystem s, int n, double PlayerYSpeed = 0.0)
    {
        s.AddDeploymentTime(new StepTime(n));
        s.CalculateEnemiesToAdd(PlayerYSpeed);
    }

    private const double X0 = 150;
    private const double Y0 = -50;
    private const double Speed = 90;

    /// <summary>Adds the formation at (150, −50) on stage 0 and checks positions in pool order.</summary>
    private static void AssertFormation(Formation f, (double x, double y)[] expected)
    {
        var (s, pools, stages) = New(1);
        Assert.Equal(enemySpacing, stages[0].EnemySpacing); // stage 0 spacing is the global 28 (frmSuitShoot.cs:1220)
        Assert.Equal(28.0, enemySpacing);

        s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, f, false);

        Assert.Equal(expected.Length, pools.Enemies.Count);
        Assert.Equal(expected.Length, s.TotalEnemiesDeployedThisRound);
        for (var i = 0; i < expected.Length; i++)
        {
            var suit = pools.Enemies[i]!;
            Assert.Equal(expected[i].x, suit.XPosition);
            Assert.Equal(expected[i].y, suit.YPosition);
            Assert.Equal(DIAMONDS, suit.SuitType);
            Assert.Equal(Speed, suit.YSpeed);
        }
    }

    [Fact]
    public void Formation_Order_MatchesThe2009Enum()
    {
        // frmSuitShoot.cs:477; :3940 and :3952 cast rnd.Next(10) to Formation.
        Assert.Equal(
            new[] { "SINGLE", "PAIR", "TRIPLET", "SQUARE", "FOURLINE", "EIGHTLINE", "DIAMOND", "CLUSTER", "FULLLINE", "VERTICALSIXELINE" },
            Enum.GetNames<Formation>());
    }

    [Fact]
    public void Formation_SINGLE_OneSuitAtOrigin()
    {
        AssertFormation(Formation.SINGLE, [(X0, Y0)]); // frmSuitShoot.cs:4029
    }

    [Fact]
    public void Formation_PAIR_TwoInARow()
    {
        var x = X0;
        if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing); // frmSuitShoot.cs:4063
        AssertFormation(Formation.PAIR, Enumerable.Range(0, 2).Select(i => (x + (i * enemySpacing), Y0)).ToArray());
    }

    [Fact]
    public void Formation_TRIPLET_ThreeInARow()
    {
        var x = X0;
        if ((x + (2.0 * enemySpacing)) > GAMEWIDTH) x = x - (2.0 * enemySpacing); // frmSuitShoot.cs:4110
        AssertFormation(Formation.TRIPLET, Enumerable.Range(0, 3).Select(i => (x + (i * enemySpacing), Y0)).ToArray());
    }

    [Fact]
    public void Formation_SQUARE_TwoByTwo_RowsOuter()
    {
        var x = X0;
        if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing); // frmSuitShoot.cs:4241
        var expected = new List<(double, double)>();
        for (var j = 0; j < 2; j++) // frmSuitShoot.cs:4243
            for (var i = 0; i < 2; i++) // frmSuitShoot.cs:4245
                expected.Add((x + (i * enemySpacing), Y0 + (j * enemySpacing)));
        AssertFormation(Formation.SQUARE, expected.ToArray());
    }

    [Fact]
    public void Formation_FOURLINE_FourInARow()
    {
        var x = X0;
        if ((x + (3.0 * enemySpacing)) > GAMEWIDTH) x = x - (3.0 * enemySpacing); // frmSuitShoot.cs:4157
        AssertFormation(Formation.FOURLINE, Enumerable.Range(0, 4).Select(i => (x + (i * enemySpacing), Y0)).ToArray());
    }

    [Fact]
    public void Formation_EIGHTLINE_EightInARow_ShiftedOnScreen()
    {
        var x = X0;
        Assert.True((x + (7.0 * enemySpacing)) > GAMEWIDTH); // 346 > 300: this origin takes the shift
        if ((x + (7.0 * enemySpacing)) > GAMEWIDTH) x = x - (7.0 * enemySpacing); // frmSuitShoot.cs:4198
        AssertFormation(Formation.EIGHTLINE, Enumerable.Range(0, 8).Select(i => (x + (i * enemySpacing), Y0)).ToArray());
    }

    [Fact]
    public void Formation_DIAMOND_TwoSidesThenTwoMiddle()
    {
        var x = X0;
        if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing); // frmSuitShoot.cs:4287
        var expected = new List<(double, double)>();
        for (var j = 0; j < 2; j++) expected.Add((x + (j * enemySpacing), Y0)); // frmSuitShoot.cs:4289-4321
        for (var i = 0; i < 2; i++) expected.Add((x + (enemySpacing / 2), Y0 - (enemySpacing / 2) + (i * enemySpacing))); // frmSuitShoot.cs:4323-4357
        AssertFormation(Formation.DIAMOND, expected.ToArray());
    }

    [Fact]
    public void Formation_CLUSTER_SixThenTen()
    {
        var x = X0;
        if ((x + (5.0 * enemySpacing)) > GAMEWIDTH) x = x - (5.0 * enemySpacing); // frmSuitShoot.cs:4367
        var expected = new List<(double, double)>();
        for (var j = 0; j < 6; j++) expected.Add((x + (j * enemySpacing), Y0)); // frmSuitShoot.cs:4369-4400
        for (var k = 0; k < 5; k++) // frmSuitShoot.cs:4403
            for (var i = 0; i < 2; i++) // frmSuitShoot.cs:4405
                expected.Add((x + (k * enemySpacing) + (enemySpacing / 2), Y0 - (enemySpacing / 2) + (i * enemySpacing)));
        AssertFormation(Formation.CLUSTER, expected.ToArray());
    }

    [Fact]
    public void Formation_FULLLINE_AcrossTheScreen_IgnoresX()
    {
        var spacing = StageTable.SetUpGameProperties()[0].EnemySpacing;
        var count = (int)((1.0 * GAMEWIDTH) / (1.0 * spacing)) + 1; // frmSuitShoot.cs:4456-4457
        Assert.Equal(11, count);
        AssertFormation(Formation.FULLLINE,
            Enumerable.Range(0, count).Select(i => ((spacing / 2) + (i * (1.0 * spacing)), Y0)).ToArray()); // frmSuitShoot.cs:4489
    }

    [Fact]
    public void Formation_VERTICALSIXELINE_SixUpwards()
    {
        AssertFormation(Formation.VERTICALSIXELINE,
            Enumerable.Range(0, 6).Select(i => (X0, Y0 - (i * enemySpacing))).ToArray()); // frmSuitShoot.cs:4527
    }

    [Fact]
    public void Constructor_StartsInTheResetState()
    {
        var (s, _, stages) = New(1);
        Assert.Equal(0, s.EnemyDeploymentTimerCounter); // frmSuitShoot.cs:1496
        Assert.Equal(GAME_Stage.DIAMONDS_NO_FORMATION, s.GAME_CurrentFormationEnum); // frmSuitShoot.cs:1516
        Assert.False(s.boolIsFirstRowOfFinalRow); // frmSuitShoot.cs:1518
        Assert.Equal(0, s.TotalEnemiesDeployedThisRound); // frmSuitShoot.cs:1520
        Assert.False(s.boolJustStageChange); // frmSuitShoot.cs:553
        Assert.Equal(stages[0].MaxNumberOfEnemies, s.GAME_CurrentStageProperties.MaxNumberOfEnemies); // frmSuitShoot.cs:1740
        Assert.Equal(stages[0].TimeBetweenEnemies, s.GAME_CurrentStageProperties.TimeBetweenEnemies);
    }

    [Fact]
    public void Interval_AtRest_Is500_FirstDeployOnStep30()
    {
        var (s, pools, _) = New(1);
        var sum = 0;
        for (var n = 0; n <= 29; n++)
        {
            Step(s, n);
            sum += new StepTime(n).Ms;
            Assert.Equal(500, s.intTemp3); // frmSuitShoot.cs:3671, TimeBetweenEnemies 500 / (0/400 + 1)
            Assert.Equal(0, pools.Enemies.Count);
        }

        // The increment (frmSuitShoot.cs:2004) precedes the check (:3674, reached via :2015 -> :3047 -> :4570), so the
        // counter is compared after adding this step's Ms. After 30 steps the sum is exactly 500, which is not > 500;
        // the first deploy is on zero-based step 30 (the 31st step), when the sum is 516 > 500.
        Assert.Equal(500, sum);
        Assert.Equal(sum, s.EnemyDeploymentTimerCounter);

        Step(s, 30);
        sum += new StepTime(30).Ms;
        Assert.Equal(516, sum);
        Assert.Equal(1, pools.Enemies.Count);
        Assert.Equal(0, s.EnemyDeploymentTimerCounter); // frmSuitShoot.cs:3676
    }

    [Fact]
    public void Interval_Thrusting270_Is298()
    {
        var (s, _, _) = New(1);
        s.CalculateEnemiesToAdd(270.0);
        Assert.Equal((int)((1.0 * 500) / ((270.0 / ShipRestSpeed) + 1.0)), s.intTemp3); // frmSuitShoot.cs:3671
        Assert.Equal(298, s.intTemp3);
    }

    [Fact]
    public void Cap_Stage0_NeverAbove20_AndReaches20()
    {
        var (s, pools, stages) = New(1);
        Assert.Equal(20, stages[0].MaxNumberOfEnemies);
        for (var n = 0; n < 2000; n++)
        {
            Step(s, n);
            Assert.True(pools.Enemies.Count <= stages[0].MaxNumberOfEnemies, $"step {n}: {pools.Enemies.Count}");
        }

        Assert.Equal(20, pools.Enemies.Count);
    }

    [Fact]
    public void Cap_RoomChecks_With19Alive()
    {
        var (s, pools, _) = New(1);
        for (var i = 0; i < 19; i++) s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, Formation.SINGLE, false);
        Assert.Equal(19, pools.Enemies.Count);

        s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, Formation.PAIR, false); // frmSuitShoot.cs:4060: 19 < 19 fails
        s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, Formation.TRIPLET, false); // frmSuitShoot.cs:4107
        s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, Formation.CLUSTER, false); // frmSuitShoot.cs:4363
        s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, Formation.FULLLINE, false); // frmSuitShoot.cs:4461
        Assert.Equal(19, pools.Enemies.Count);
        Assert.Equal(19, s.TotalEnemiesDeployedThisRound);

        s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, Formation.SINGLE, false); // frmSuitShoot.cs:4022: 19 < 20
        Assert.Equal(20, pools.Enemies.Count);
        s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, Formation.SINGLE, false); // 20 < 20 fails
        Assert.Equal(20, pools.Enemies.Count);
        Assert.Equal(20, s.TotalEnemiesDeployedThisRound);
    }

    [Fact]
    public void Seed1_Stage0_OnlyDiamonds()
    {
        var (s, pools, _) = New(1);
        for (var n = 0; n < 600; n++) Step(s, n);
        Assert.True(pools.Enemies.Count > 0);
        for (var i = 0; i < pools.Enemies.Count; i++) Assert.Equal(DIAMONDS, pools.Enemies[i]!.SuitType);
    }

    [Fact]
    public void Seed1_Stage1_OnlyDiamondsAndClubs()
    {
        var (s, pools, _) = New(1, stage: 1);
        Assert.Equal(GAME_Stage.DIAMONDS_FORMATION_CLUBS_SINGLE, s.GAME_CurrentFormationEnum);
        for (var n = 0; n < 600; n++) Step(s, n);
        Assert.True(pools.Enemies.Count > 0);
        for (var i = 0; i < pools.Enemies.Count; i++)
        {
            var t = pools.Enemies[i]!.SuitType;
            Assert.True(t == DIAMONDS || t == CLUBS, $"suit {i} is type {t}");
        }
    }

    [Fact]
    public void SetStage_AppliesTheSpawnShareOfTheStageChange()
    {
        var (s, _, stages) = New(1);
        s.AddEnemy(DIAMONDS, X0, Y0, 0, Speed, Formation.SINGLE, false);
        s.AddDeploymentTime(new StepTime(0));
        Assert.Equal(1, s.TotalEnemiesDeployedThisRound);

        s.SetStage(1);
        Assert.True(s.boolJustStageChange); // frmSuitShoot.cs:3092
        Assert.Equal(0, s.TotalEnemiesDeployedThisRound); // frmSuitShoot.cs:3095
        Assert.False(s.boolIsFirstRowOfFinalRow); // only on the last stage (frmSuitShoot.cs:3103)
        Assert.Equal(GAME_Stage.DIAMONDS_FORMATION_CLUBS_SINGLE, s.GAME_CurrentFormationEnum); // frmSuitShoot.cs:3120
        Assert.Equal(stages[1].MaxNumberOfEnemies, s.GAME_CurrentStageProperties.MaxNumberOfEnemies); // frmSuitShoot.cs:3624

        s.CalculateEnemiesToAdd(0.0); // frmSuitShoot.cs:3633-3637 resets the timer once
        Assert.False(s.boolJustStageChange);
        Assert.Equal(0, s.EnemyDeploymentTimerCounter);
    }

    [Fact]
    public void FinalStage_RowsOfDiamonds()
    {
        var (s, pools, stages) = New(1, stage: GAME_NumberOfStages - 1);
        var st = stages[GAME_NumberOfStages - 1];
        Assert.Equal(GAME_Stage.DIAMONDS_IN_ROWS, s.GAME_CurrentFormationEnum);
        Assert.True(s.boolIsFirstRowOfFinalRow); // frmSuitShoot.cs:3107
        Assert.Equal(10.0, st.EnemySpacing);
        Assert.Equal(80.0, st.DIAMONDS_MinYSpeed);

        // A suit is still alive: the first row waits (frmSuitShoot.cs:3647) and the timer stays forced to 0 (:3643).
        var leftover = new NastySuit(DIAMONDS, X0, Y0, 0, Speed, st, false, new FastRandom(2));
        pools.Enemies.Add(leftover);
        for (var n = 0; n < 120; n++)
        {
            Step(s, n);
            Assert.Equal(1, pools.Enemies.Count);
            Assert.Equal(0, s.EnemyDeploymentTimerCounter);
        }

        // Empty the pool.
        leftover.ISALIVE = false;
        leftover.ISDEAD = true;
        pools.Enemies.Compact();
        Assert.Equal(0, pools.Enemies.Count);

        s.CalculateEnemiesToAdd(0.0);
        var row = (int)((1.0 * GAMEWIDTH) / (2.0 * st.EnemySpacing)); // frmSuitShoot.cs:4450-4451
        Assert.Equal(15, row);
        Assert.Equal(row, pools.Enemies.Count);
        for (var i = 0; i < row; i++)
        {
            var suit = pools.Enemies[i]!;
            Assert.Equal((st.EnemySpacing / 2) + (i * (2.0 * st.EnemySpacing)), suit.XPosition); // frmSuitShoot.cs:4489
            Assert.Equal(-50.0, suit.YPosition);
            Assert.Equal(st.DIAMONDS_MinYSpeed, suit.YSpeed);
            Assert.Equal(DIAMONDS, suit.SuitType);
        }

        Assert.Same(pools.Enemies[row - 1], s.EnemyTrackerReference); // frmSuitShoot.cs:3654
        Assert.False(s.boolIsFirstRowOfFinalRow);

        // No next row while the tracker's Y is <= -50 + 2 * EnemySpacing (frmSuitShoot.cs:3661, strict >).
        var threshold = -50 + (2.0 * st.EnemySpacing);
        Assert.Equal(-30.0, threshold);
        s.CalculateEnemiesToAdd(0.0);
        Assert.Equal(row, pools.Enemies.Count);
        s.EnemyTrackerReference!.YPosition = threshold;
        s.CalculateEnemiesToAdd(0.0);
        Assert.Equal(row, pools.Enemies.Count);
        Assert.Same(pools.Enemies[row - 1], s.EnemyTrackerReference); // re-linked to the same last suit (:3665)

        s.EnemyTrackerReference!.YPosition = -29.0;
        s.CalculateEnemiesToAdd(0.0);
        Assert.Equal(2 * row, pools.Enemies.Count);
        Assert.Equal(2 * row, s.TotalEnemiesDeployedThisRound);
        Assert.Same(pools.Enemies[2 * row - 1], s.EnemyTrackerReference); // frmSuitShoot.cs:3665
        Assert.Equal(0, s.EnemyDeploymentTimerCounter);
    }
}
