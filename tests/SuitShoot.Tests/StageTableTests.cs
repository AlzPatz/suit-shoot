using System.Reflection;
using SuitShoot.Game;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="StageTable.SetUpGameProperties"/> against the 2009 table (frmSuitShoot.cs:1186-1388): the enum order,
/// the strings byte for byte, and every field of every stage (defaults plus only the ticket's per-stage overrides).
/// </summary>
public class StageTableTests
{
    private static readonly string[] StageNames =
    [
        "DIAMONDS_NO_FORMATION",
        "DIAMONDS_FORMATION_CLUBS_SINGLE",
        "DIAMONDS_AND_CLUBS_FORMATION_HEARTS_SINGLE",
        "DIAMONDS_SHOWER",
        "HEARTS_SINGLE",
        "DIAMONDS_FORMATION_SPADES_SINGLE",
        "DIAMONDS_AND_CLUBS_SHOWER",
        "DIAMONDS_HEARTS_CLUBS_SHOWER",
        "CLUBS_SHOWER",
        "DIAMONDS_HEARTS_CLUBS_SHOWER_AND_SPADES_SINGLE",
        "SPADES_SHOWER",
        "DIAMONDS_IN_ROWS",
    ];

    /// <summary>The 12 (stageDescription, stageMessage) pairs, as written in the ticket.</summary>
    private static readonly (string Description, string Message)[] Strings =
    [
        ("Wave One: Outer Colony", "Warning...Entering Suit Space"),
        ("Wave Two: Increased Resistance", "Multiple Suit Types Detected"),
        ("Wave Three: Kamakazi Defenders", "Warning...Hearts detected on collision course"),
        ("Wave Four: Diamond Storm", "Attention...Incomming Diamond Wave"),
        ("Wave Five: Hearts Defence", "High Numbers of Kamakazi Defenders Detected"),
        ("Wave Six: Dogfighters", "Warning...Suits may Return Fire"),
        ("Wave Seven: Multiple Storm", "Attention...Incomming Waves"),
        ("Wave Eight: Triple Storm", "Attention...Incomming Waves"),
        ("Wave Nine: Club Farm", "Attention...Grouped Aggressors"),
        ("Wave Ten: Storm Dogfight", "Warning...Return Fire expected From within Storm"),
        ("Wave Eleven: Final Battle", "Warning...Multiple, Highly Dangerous Suits Detected"),
        ("Final Revenge: The Suit Farm Core", "Destroy as much of the Breeding-Core as possible"),
    ];

    /// <summary>The defaults every stage starts from (frmSuitShoot.cs:1193-1226, values from :416-444 and :295).</summary>
    private static StageProperties Defaults() => new()
    {
        HEARTS_MoveProb = 0.97,
        HEARTS_MoveRate = 2.0,
        HEARTS_Accuracey = 0.2,
        HEARTS_MoveBarrier = 450 * 0.3333,
        HEARTS_MinYSpeed = 50,
        HEARTS_MaxYSpeed = 200,
        HEARTS_Prob = 0,

        SPADES_FireRate = 10000,
        SPADES_AvoidanceSpeedMultiple = 3.0,
        SPADES_Accuracey = 0.7,
        SPADES_StateChangeDuration = 0.996,
        SPADES_MaxXSpeed = 75,
        SPADES_Acceleration = 2.5,
        SPADES_BulletSpeed = 0,
        SPADES_MinYSpeed = 50,
        SPADES_MaxYSpeed = 200,
        SPADES_Prob = 0,

        CLUBS_InitialSpeed = 60,
        CLUBS_MaxSpeed = 380,
        CLUBS_Acceleration = 4,
        CLUBS_Prob = 0,

        DIAMONDS_MinYSpeed = 50,
        DIAMONDS_MaxYSpeed = 100,
        DIAMONDS_Prob = 0,

        MaxNumberOfEnemies = 700,
        TimeBetweenEnemies = 1000,
        EnemySpacing = 28,
        percentageNeedForPowerUp = 0.6,

        stageDescription = "New Stage",
        stageMessage = "Incomming Attack",
    };

    /// <summary>Each stage: the defaults, the ticket's per-stage overrides, and the ticket's string pair.</summary>
    private static StageProperties[] Expected()
    {
        var d = Defaults();
        StageProperties[] stages =
        [
            // 0: 20 | 500 | D 1.0 | D 80–110
            d with { MaxNumberOfEnemies = 20, TimeBetweenEnemies = 500, DIAMONDS_Prob = 1.0, DIAMONDS_MinYSpeed = 80, DIAMONDS_MaxYSpeed = 110 },
            // 1: 30 | 500 | D 0.3, C 1.0 | D 90–130; C init 100
            d with
            {
                MaxNumberOfEnemies = 30, TimeBetweenEnemies = 500, DIAMONDS_Prob = 0.3, CLUBS_Prob = 1.0,
                DIAMONDS_MinYSpeed = 90, DIAMONDS_MaxYSpeed = 130, CLUBS_InitialSpeed = 100,
            },
            // 2: 40 | 350 | D 0.3, C 0.6, H 1.0 | D 80–120; C init 90; H 70–180
            d with
            {
                MaxNumberOfEnemies = 40, TimeBetweenEnemies = 350, DIAMONDS_Prob = 0.3, CLUBS_Prob = 0.6, HEARTS_Prob = 1.0,
                DIAMONDS_MinYSpeed = 80, DIAMONDS_MaxYSpeed = 120, CLUBS_InitialSpeed = 90,
                HEARTS_MinYSpeed = 70, HEARTS_MaxYSpeed = 180,
            },
            // 3: 60 | 40 | D 1.0 | D 110–250
            d with { MaxNumberOfEnemies = 60, TimeBetweenEnemies = 40, DIAMONDS_Prob = 1.0, DIAMONDS_MinYSpeed = 110, DIAMONDS_MaxYSpeed = 250 },
            // 4: 100 | 200 | H 1.0 | H 80–170
            d with { MaxNumberOfEnemies = 100, TimeBetweenEnemies = 200, HEARTS_Prob = 1.0, HEARTS_MinYSpeed = 80, HEARTS_MaxYSpeed = 170 },
            // 5: 75 | 200 | D 0.4, S 1.0 | D 80–120; S 100–250; S FireRate 3000
            d with
            {
                MaxNumberOfEnemies = 75, TimeBetweenEnemies = 200, DIAMONDS_Prob = 0.4, SPADES_Prob = 1.0,
                DIAMONDS_MinYSpeed = 80, DIAMONDS_MaxYSpeed = 120, SPADES_MinYSpeed = 100, SPADES_MaxYSpeed = 250,
                SPADES_FireRate = 3000,
            },
            // 6: 65 | 20 | D 0.5, C 1.0 | D 150–200; C init 110, max 250
            d with
            {
                MaxNumberOfEnemies = 65, TimeBetweenEnemies = 20, DIAMONDS_Prob = 0.5, CLUBS_Prob = 1.0,
                DIAMONDS_MinYSpeed = 150, DIAMONDS_MaxYSpeed = 200, CLUBS_InitialSpeed = 110, CLUBS_MaxSpeed = 250,
            },
            // 7: 140 | 70 | D 0.4, C 0.7, H 1.0 | D 150–200; C init 110, max 280; H 170–230
            d with
            {
                MaxNumberOfEnemies = 140, TimeBetweenEnemies = 70, DIAMONDS_Prob = 0.4, CLUBS_Prob = 0.7, HEARTS_Prob = 1.0,
                DIAMONDS_MinYSpeed = 150, DIAMONDS_MaxYSpeed = 200, CLUBS_InitialSpeed = 110, CLUBS_MaxSpeed = 280,
                HEARTS_MinYSpeed = 170, HEARTS_MaxYSpeed = 230,
            },
            // 8: 100 | 25 | C 1.0 | C init 180, max 400
            d with { MaxNumberOfEnemies = 100, TimeBetweenEnemies = 25, CLUBS_Prob = 1.0, CLUBS_InitialSpeed = 180, CLUBS_MaxSpeed = 400 },
            // 9: 160 | 30 | D 0.2, C 0.4, H 0.8, S 1.0 | D 100–150; C init 80, max 250; H 150–200; S 100–250; S FireRate 3000
            d with
            {
                MaxNumberOfEnemies = 160, TimeBetweenEnemies = 30,
                DIAMONDS_Prob = 0.2, CLUBS_Prob = 0.4, HEARTS_Prob = 0.8, SPADES_Prob = 1.0,
                DIAMONDS_MinYSpeed = 100, DIAMONDS_MaxYSpeed = 150, CLUBS_InitialSpeed = 80, CLUBS_MaxSpeed = 250,
                HEARTS_MinYSpeed = 150, HEARTS_MaxYSpeed = 200, SPADES_MinYSpeed = 100, SPADES_MaxYSpeed = 250,
                SPADES_FireRate = 3000,
            },
            // 10: 150 | 60 | S 1.0 | S 200–300; S FireRate 4000
            d with
            {
                MaxNumberOfEnemies = 150, TimeBetweenEnemies = 60, SPADES_Prob = 1.0,
                SPADES_MinYSpeed = 200, SPADES_MaxYSpeed = 300, SPADES_FireRate = 4000,
            },
            // 11: 700 | 250 | (none) | D min 80; EnemySpacing 10
            d with { MaxNumberOfEnemies = 700, TimeBetweenEnemies = 250, DIAMONDS_MinYSpeed = 80, EnemySpacing = 10 },
        ];

        for (var i = 0; i < stages.Length; i++)
        {
            stages[i].stageDescription = Strings[i].Description;
            stages[i].stageMessage = Strings[i].Message;
        }

        return stages;
    }

    [Fact]
    public void GameStage_HasTheTwelveStagesInOrder()
    {
        Assert.Equal(StageNames, Enum.GetNames<GAME_Stage>());
        Assert.Equal(0, (int)GAME_Stage.DIAMONDS_NO_FORMATION);
        Assert.Equal(11, (int)GAME_Stage.DIAMONDS_IN_ROWS);
    }

    [Fact]
    public void SetUpGameProperties_ReturnsTwelveStages()
    {
        Assert.Equal(12, StageTable.SetUpGameProperties().Length);
    }

    [Fact]
    public void StageProperties_HasThe2009FieldsInOrder()
    {
        // frmSuitShoot.cs:557-593, in declaration order.
        string[] fields =
        [
            "MaxNumberOfEnemies",
            "HEARTS_MoveProb", "HEARTS_MoveRate", "HEARTS_MoveBarrier", "HEARTS_Accuracey", "HEARTS_MinYSpeed",
            "HEARTS_MaxYSpeed", "HEARTS_Prob",
            "SPADES_FireRate", "SPADES_AvoidanceSpeedMultiple", "SPADES_Accuracey", "SPADES_StateChangeDuration",
            "SPADES_MaxXSpeed", "SPADES_Acceleration", "SPADES_BulletSpeed", "SPADES_MinYSpeed", "SPADES_MaxYSpeed",
            "SPADES_Prob",
            "CLUBS_InitialSpeed", "CLUBS_MaxSpeed", "CLUBS_Acceleration", "CLUBS_Prob",
            "DIAMONDS_MinYSpeed", "DIAMONDS_MaxYSpeed", "DIAMONDS_Prob",
            "EnemySpacing", "TimeBetweenEnemies",
            "stageMessage", "stageDescription",
            "percentageNeedForPowerUp",
        ];

        var actual = typeof(StageProperties)
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .OrderBy(f => f.MetadataToken)
            .Select(f => f.Name);

        Assert.Equal(fields, actual);
    }

    [Fact]
    public void SetUpGameProperties_EveryFieldOfEveryStageMatchesTheTable()
    {
        var expected = Expected();
        var actual = StageTable.SetUpGameProperties();
        Assert.Equal(expected.Length, actual.Length);

        var fields = typeof(StageProperties).GetFields(BindingFlags.Public | BindingFlags.Instance);
        for (var i = 0; i < expected.Length; i++)
        {
            foreach (var field in fields)
            {
                var want = field.GetValue(expected[i]);
                var got = field.GetValue(actual[i]);
                Assert.True(Equals(want, got), $"stage {i} ({(GAME_Stage)i}) {field.Name}: expected {want}, got {got}");
            }
        }
    }

    [Fact]
    public void SetUpGameProperties_StringsAreByteExact()
    {
        var stages = StageTable.SetUpGameProperties();

        Assert.Equal("Wave One: Outer Colony", stages[0].stageDescription);
        Assert.Equal("Warning...Entering Suit Space", stages[0].stageMessage);
        Assert.Equal("Wave Two: Increased Resistance", stages[1].stageDescription);
        Assert.Equal("Multiple Suit Types Detected", stages[1].stageMessage);
        Assert.Equal("Wave Three: Kamakazi Defenders", stages[2].stageDescription);
        Assert.Equal("Warning...Hearts detected on collision course", stages[2].stageMessage);
        Assert.Equal("Wave Four: Diamond Storm", stages[3].stageDescription);
        Assert.Equal("Attention...Incomming Diamond Wave", stages[3].stageMessage);
        Assert.Equal("Wave Five: Hearts Defence", stages[4].stageDescription);
        Assert.Equal("High Numbers of Kamakazi Defenders Detected", stages[4].stageMessage);
        Assert.Equal("Wave Six: Dogfighters", stages[5].stageDescription);
        Assert.Equal("Warning...Suits may Return Fire", stages[5].stageMessage);
        Assert.Equal("Wave Seven: Multiple Storm", stages[6].stageDescription);
        Assert.Equal("Attention...Incomming Waves", stages[6].stageMessage);
        Assert.Equal("Wave Eight: Triple Storm", stages[7].stageDescription);
        Assert.Equal("Attention...Incomming Waves", stages[7].stageMessage);
        Assert.Equal("Wave Nine: Club Farm", stages[8].stageDescription);
        Assert.Equal("Attention...Grouped Aggressors", stages[8].stageMessage);
        Assert.Equal("Wave Ten: Storm Dogfight", stages[9].stageDescription);
        Assert.Equal("Warning...Return Fire expected From within Storm", stages[9].stageMessage);
        Assert.Equal("Wave Eleven: Final Battle", stages[10].stageDescription);
        Assert.Equal("Warning...Multiple, Highly Dangerous Suits Detected", stages[10].stageMessage);
        Assert.Equal("Final Revenge: The Suit Farm Core", stages[11].stageDescription);
        Assert.Equal("Destroy as much of the Breeding-Core as possible", stages[11].stageMessage);

        // Byte-exact, not just string-equal under some normalisation.
        for (var i = 0; i < stages.Length; i++)
        {
            Assert.Equal(System.Text.Encoding.UTF8.GetBytes(Strings[i].Description), System.Text.Encoding.UTF8.GetBytes(stages[i].stageDescription));
            Assert.Equal(System.Text.Encoding.UTF8.GetBytes(Strings[i].Message), System.Text.Encoding.UTF8.GetBytes(stages[i].stageMessage));
        }
    }

    [Fact]
    public void SetUpGameProperties_KeepsDefaultsWhereAStageDoesNotOverride()
    {
        var stages = StageTable.SetUpGameProperties();

        // Stage 3 sets no HEARTS speeds; stage 11 sets no CLUBS max speed.
        Assert.Equal(50.0, stages[3].HEARTS_MinYSpeed);
        Assert.Equal(200.0, stages[3].HEARTS_MaxYSpeed);
        Assert.Equal(380.0, stages[11].CLUBS_MaxSpeed);

        foreach (var stage in stages)
        {
            Assert.Equal(0.0, stage.SPADES_BulletSpeed);
            Assert.Equal(450 * 0.3333, stage.HEARTS_MoveBarrier);
        }

        // Stage 11 sets no probability at all.
        Assert.Equal(0.0, stages[11].DIAMONDS_Prob);
        Assert.Equal(0.0, stages[11].CLUBS_Prob);
        Assert.Equal(0.0, stages[11].HEARTS_Prob);
        Assert.Equal(0.0, stages[11].SPADES_Prob);
    }
}
