using SuitShoot.Engine;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>The enemy formations, in 2009 order (frmSuitShoot.cs:475-478). The order matters: frmSuitShoot.cs:3940 and
/// :3952 cast <c>rnd.Next(10)</c> to a Formation.</summary>
public enum Formation // frmSuitShoot.cs:475
{
    SINGLE, PAIR, TRIPLET, SQUARE, FOURLINE, EIGHTLINE, DIAMOND, CLUSTER, FULLLINE, VERTICALSIXELINE // frmSuitShoot.cs:477
}

/// <summary>
/// Enemy spawning, ported from the 2009 form: the deploy timer (frmSuitShoot.cs:2004), CalculateEnemiesToAdd
/// (frmSuitShoot.cs:3631-4012) and AddEnemy (frmSuitShoot.cs:4015-4538), with the 2009 names. Pure: the player's
/// Y speed comes in as a method argument.
/// </summary>
/// <remarks>
/// Changes from 2009:
/// <list type="bullet">
/// <item><c>EnemySuits</c>/<c>numEnemies</c> are <see cref="GamePools.Enemies"/> and its Count. Each 2009
/// <c>EnemySuits[numEnemies] = new NastySuit(...); numEnemies++;</c> is one <c>pools.Enemies.Add(...)</c>, always after
/// the formation's 2009 room check against <c>MaxNumberOfEnemies</c>.</item>
/// <item>AddEnemy's 4-way suit switch only chose which stage fields to pass to the suit (e.g. frmSuitShoot.cs:4026-4053);
/// the NastySuit constructor takes the whole <see cref="StageProperties"/> and does that mapping, so the switch is not
/// repeated here.</item>
/// <item>The form's <c>rnd</c> (frmSuitShoot.cs:452) is the seeded <see cref="FastRandom"/> given to the constructor.
/// It is also handed to every NastySuit (2009 gave the suits their own instance, frmSuitShoot.cs:6873), so one seed
/// drives the whole spawn sequence.</item>
/// <item>The deploy timer adds the step's <see cref="StepTime.Ms"/> (the frame timer's elapsed ms in 2009).</item>
/// </list>
/// </remarks>
public sealed class SpawnSystem
{
    private readonly GamePools pools; // frmSuitShoot.cs:389, :412 (EnemySuits / numEnemies)
    private readonly StageProperties[] GAME_StageProperties; // frmSuitShoot.cs:596
    private readonly FastRandom rnd; // frmSuitShoot.cs:452

    /// <summary>frmSuitShoot.cs:375.</summary>
    public int EnemyDeploymentTimerCounter { get; private set; }

    /// <summary>frmSuitShoot.cs:600 (read by the stage change's power-up drop, frmSuitShoot.cs:3083).</summary>
    public int TotalEnemiesDeployedThisRound { get; private set; }

    /// <summary>frmSuitShoot.cs:520.</summary>
    public GAME_Stage GAME_CurrentFormationEnum { get; private set; }

    /// <summary>frmSuitShoot.cs:597.</summary>
    public StageProperties GAME_CurrentStageProperties { get; private set; }

    internal bool boolIsFirstRowOfFinalRow; // frmSuitShoot.cs:547
    internal NastySuit? EnemyTrackerReference; // frmSuitShoot.cs:548
    internal bool boolJustStageChange; // frmSuitShoot.cs:553

    /// <summary>The deploy interval of the last CalculateEnemiesToAdd call (frmSuitShoot.cs:458, set at :3671).</summary>
    internal int intTemp3 { get; private set; } // frmSuitShoot.cs:458

    // Scratch fields, kept as fields as 2009 declares them.
    private int intTemp; // frmSuitShoot.cs:456
    private int intTemp2; // frmSuitShoot.cs:457
    private double tempDouble; // frmSuitShoot.cs:460
    private Formation tempFormation; // frmSuitShoot.cs:461
    private double p; // frmSuitShoot.cs:480
    private double FullLineMultiplier; // frmSuitShoot.cs:542

    /// <summary>
    /// Starts in the state ResetGameVariables and the first game frame leave it in: timer 0 (frmSuitShoot.cs:1496),
    /// stage 0 (:1516), first-row flag false (:1518), deployed count 0 (:1520), no pending stage change (:553, never
    /// reset by ResetGameVariables) and the stage-0 properties (:1740).
    /// </summary>
    public SpawnSystem(GamePools pools, StageProperties[] GAME_StageProperties, FastRandom rnd)
    {
        this.pools = pools;
        this.GAME_StageProperties = GAME_StageProperties;
        this.rnd = rnd;

        EnemyDeploymentTimerCounter = 0; // frmSuitShoot.cs:1496
        GAME_CurrentFormationEnum = (GAME_Stage)0; // frmSuitShoot.cs:1516
        boolIsFirstRowOfFinalRow = false; // frmSuitShoot.cs:1518
        TotalEnemiesDeployedThisRound = 0; // frmSuitShoot.cs:1520
        boolJustStageChange = false; // frmSuitShoot.cs:553
        GAME_CurrentStageProperties = GAME_StageProperties[0]; // frmSuitShoot.cs:1740
    }

    /// <summary>
    /// The spawn share of UpdateGameStage's stage change (frmSuitShoot.cs:3091-3123), for the stage just entered.
    /// The kill-all loop on entering the final stage (frmSuitShoot.cs:3111-3115), the power-up drop, the messages and
    /// the gun change stay with the stage change itself (out of scope here).
    /// </summary>
    public void SetStage(int GAME_CurrentStage)
    {
        boolJustStageChange = true; // frmSuitShoot.cs:3092

        //Reset the Killing Counters
        TotalEnemiesDeployedThisRound = 0; // frmSuitShoot.cs:3095

        //Now if we hit the first level, then we let it know we have hit for the first time
        if (GAME_CurrentStage == GAME_NumberOfStages - 1) // frmSuitShoot.cs:3103
        {
            //Just hit end stage!!
            //Ensure diamonds is last stage for this too work!
            boolIsFirstRowOfFinalRow = true; // frmSuitShoot.cs:3107
        }

        //Ensure all properties are updated etc
        GAME_CurrentFormationEnum = (GAME_Stage)GAME_CurrentStage; // frmSuitShoot.cs:3120

        //UPdate Properties
        GAME_CurrentStageProperties = GAME_StageProperties[GAME_CurrentStage]; // frmSuitShoot.cs:3123 -> :3624
    }

    /// <summary>
    /// The deploy timer: <c>EnemyDeploymentTimerCounter += (int)(frameTimer.ElapsedMilliseconds) - frameFPSlasttime;</c>
    /// (frmSuitShoot.cs:2004), with the step's <see cref="StepTime.Ms"/>.
    /// </summary>
    /// <remarks>
    /// The 2009 order: this runs every not-paused step (also between stages), in the not-paused block before
    /// Input()/UpdateEnergies()/UpdateGame() (frmSuitShoot.cs:2004 precedes :2012-2015). The check against the
    /// interval runs later in the same step, in <see cref="CalculateEnemiesToAdd"/>, which UpdateGame reaches through
    /// UpdateArrays (frmSuitShoot.cs:3047) after the CalculateAI loop and only when not between stages
    /// (frmSuitShoot.cs:4568-4570). So: increment first, then check.
    /// </remarks>
    public void AddDeploymentTime(StepTime step)
    {
        EnemyDeploymentTimerCounter += step.Ms; // frmSuitShoot.cs:2004 (the frame timer's elapsed ms -> StepTime.Ms)
    }

    /// <summary>
    /// frmSuitShoot.cs:3631-4012 verbatim (CALLED FROM WITHIN UPADTE ARRAYS, frmSuitShoot.cs:4570), with the player's
    /// Y speed as an argument.
    /// </summary>
    public void CalculateEnemiesToAdd(double PlayerYSpeed)
    {
        if (boolJustStageChange) // frmSuitShoot.cs:3633
        {
            boolJustStageChange = false; // frmSuitShoot.cs:3635
            EnemyDeploymentTimerCounter = 0; //Reset enemy timer counter as 0 if changed stage // frmSuitShoot.cs:3636
        }


        //We must bypass this if doing the final stage as must make it look like are all ranked up one after the other
        if (GAME_CurrentFormationEnum == GAME_Stage.DIAMONDS_IN_ROWS) // frmSuitShoot.cs:3641
        {
            EnemyDeploymentTimerCounter = 0; // frmSuitShoot.cs:3643

            if (boolIsFirstRowOfFinalRow) //Draw first row no matter what // frmSuitShoot.cs:3645
            {
                if (!(pools.Enemies.Count > 0)) //Waiting till all others destroyed // frmSuitShoot.cs:3647
                {
                    boolIsFirstRowOfFinalRow = false; // frmSuitShoot.cs:3650
                    AddEnemy(DIAMONDS, 0, -50, 0,
                                 GAME_CurrentStageProperties.DIAMONDS_MinYSpeed
                              , Formation.FULLLINE, false); // frmSuitShoot.cs:3651-3653
                    EnemyTrackerReference = pools.Enemies[pools.Enemies.Count - 1]; //Link reference to the final one made // frmSuitShoot.cs:3654
                }
            }
            else
            {
                //Once last enemy suit is down far enough add another!!
                // frmSuitShoot.cs:3661. The first branch always runs before this one, so the tracker is set (as in 2009).
                if (EnemyTrackerReference!.YPosition > (-50 + (2.0 * GAME_CurrentStageProperties.EnemySpacing)))
                    AddEnemy(DIAMONDS, 0, -50, 0,
                            GAME_CurrentStageProperties.DIAMONDS_MinYSpeed
                         , Formation.FULLLINE, false); // frmSuitShoot.cs:3662-3664
                // frmSuitShoot.cs:3665, verbatim: re-linked every final-stage step, even when no row was added (with an
                // empty pool this indexes -1 and throws, as 2009 did).
                EnemyTrackerReference = pools.Enemies[pools.Enemies.Count - 1]; //Link reference to the final one made
            }
        }

        //NOW THE REST OF THEM - IF TIME TO DEPLOY AGAIN - DEPLOY AGAIN!!!

        intTemp3 = (int)((1.0 * GAME_CurrentStageProperties.TimeBetweenEnemies) / ((PlayerYSpeed / ShipRestSpeed) + 1.0)); // frmSuitShoot.cs:3671
        //Scale intTemp3 between
        //We must scale this timer so if moving faster see more enemies!
        if (EnemyDeploymentTimerCounter > intTemp3) // frmSuitShoot.cs:3674
        {
            EnemyDeploymentTimerCounter = 0; // frmSuitShoot.cs:3676

            //Dependent on Game Stage
            switch (GAME_CurrentFormationEnum) //TUNE THE EVENTS IN EACH STAGE HERE - SUCH AS ENEMY DEPLOYMENT=== // frmSuitShoot.cs:3680
            {


                case GAME_Stage.DIAMONDS_NO_FORMATION: // frmSuitShoot.cs:3684
                    //Add enemy (will check if enough space in method called AddEnemy()
                    //Just add normal diamond
                    AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                        (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                        + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), Formation.SINGLE, true); // frmSuitShoot.cs:3688-3690
                    break;



                case GAME_Stage.DIAMONDS_FORMATION_CLUBS_SINGLE: // frmSuitShoot.cs:3695
                    tempDouble = rnd.NextDouble(); // frmSuitShoot.cs:3696
                    if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob) // frmSuitShoot.cs:3698
                    {
                        //Deploy Diamond Form

                        //Choose formation (TRIPLET, SQUARE, DIAMOND)-(2,3,6)
                        intTemp2 = rnd.Next(3); // frmSuitShoot.cs:3703
                        switch (intTemp2) // frmSuitShoot.cs:3704-3712
                        {
                            case 0: tempFormation = Formation.TRIPLET;
                                break;
                            case 1: tempFormation = Formation.SQUARE;
                                break;
                            case 2: tempFormation = Formation.DIAMOND;
                                break;
                        }

                        AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                            (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                            + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), tempFormation, false); // frmSuitShoot.cs:3714-3716
                    }
                    else
                    {
                        //Deploy single club
                        AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, Formation.SINGLE, false); // frmSuitShoot.cs:3722
                    }
                    break;



                case GAME_Stage.DIAMONDS_AND_CLUBS_FORMATION_HEARTS_SINGLE: // frmSuitShoot.cs:3728

                    tempDouble = rnd.NextDouble(); // frmSuitShoot.cs:3730
                    if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob) // frmSuitShoot.cs:3732
                    {
                        //Deploy Diamond Formation

                        //Choose formation (TRIPLET, SQUARE, DIAMOND)-(2,3,6)
                        intTemp2 = rnd.Next(3); // frmSuitShoot.cs:3737
                        switch (intTemp2) // frmSuitShoot.cs:3738-3746
                        {
                            case 0: tempFormation = Formation.TRIPLET;
                                break;
                            case 1: tempFormation = Formation.SQUARE;
                                break;
                            case 2: tempFormation = Formation.DIAMOND;
                                break;
                        }

                        AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                            (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                            + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), tempFormation, false); // frmSuitShoot.cs:3748-3750
                    }
                    else if (tempDouble < GAME_CurrentStageProperties.CLUBS_Prob) // frmSuitShoot.cs:3752
                    {
                        //Deploy CLUBS Formation

                        //Choose formation (TRIPLET, SQUARE, DIAMOND, FOURLINE, CLUSTER)-(2,3,6,4,7)
                        intTemp2 = rnd.Next(5); // frmSuitShoot.cs:3757
                        switch (intTemp2) // frmSuitShoot.cs:3758-3770
                        {
                            case 0: tempFormation = Formation.TRIPLET;
                                break;
                            case 1: tempFormation = Formation.SQUARE;
                                break;
                            case 2: tempFormation = Formation.DIAMOND;
                                break;
                            case 3: tempFormation = Formation.FOURLINE;
                                break;
                            case 4: tempFormation = Formation.CLUSTER;
                                break;
                        }

                        AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, tempFormation, false); // frmSuitShoot.cs:3772
                    }
                    else
                    {
                        //Deploy single heart
                        AddEnemy(HEARTS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0
                            , ((rnd.NextDouble() * (GAME_CurrentStageProperties.HEARTS_MaxYSpeed - GAME_CurrentStageProperties.HEARTS_MinYSpeed))
                        + GAME_CurrentStageProperties.HEARTS_MinYSpeed)
                        , Formation.SINGLE, false); // frmSuitShoot.cs:3778-3781

                    }

                    break;


                case GAME_Stage.DIAMONDS_SHOWER: // frmSuitShoot.cs:3788
                    AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                       (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                       + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), Formation.SINGLE, true); // frmSuitShoot.cs:3789-3791
                    break;
                case GAME_Stage.HEARTS_SINGLE: // frmSuitShoot.cs:3793
                    //Deploy HEART Formation

                    //Choose formation (TRIPLET, SQUARE, DIAMOND, FOURLINE, CLUSTER, FULLINE, VERTICALSIX)-(2,3,6,4,7,8,9)
                    intTemp2 = rnd.Next(7); // frmSuitShoot.cs:3797
                    switch (intTemp2) // frmSuitShoot.cs:3798-3814
                    {
                        case 0: tempFormation = Formation.TRIPLET;
                            break;
                        case 1: tempFormation = Formation.SQUARE;
                            break;
                        case 2: tempFormation = Formation.DIAMOND;
                            break;
                        case 3: tempFormation = Formation.FOURLINE;
                            break;
                        case 4: tempFormation = Formation.CLUSTER;
                            break;
                        case 5: tempFormation = Formation.FULLLINE;
                            break;
                        case 6: tempFormation = Formation.VERTICALSIXELINE;
                            break;
                    }

                    AddEnemy(HEARTS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                        (rnd.NextDouble() * (GAME_CurrentStageProperties.HEARTS_MaxYSpeed - GAME_CurrentStageProperties.HEARTS_MinYSpeed))
                        + GAME_CurrentStageProperties.HEARTS_MinYSpeed), tempFormation, false); // frmSuitShoot.cs:3816-3818
                    break;



                case GAME_Stage.DIAMONDS_FORMATION_SPADES_SINGLE: // frmSuitShoot.cs:3823
                    tempDouble = rnd.NextDouble(); // frmSuitShoot.cs:3824
                    if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob) // frmSuitShoot.cs:3826
                    {
                        //Deploy Diamond Form

                        //Choose formation (TRIPLET, SQUARE, DIAMOND, FOURLINE, CLUSTER, FULLINE, VERTICALSIX)-(2,3,6,4,7,8,9)
                        intTemp2 = rnd.Next(7); // frmSuitShoot.cs:3831
                        switch (intTemp2) // frmSuitShoot.cs:3832-3848
                        {
                            case 0: tempFormation = Formation.TRIPLET;
                                break;
                            case 1: tempFormation = Formation.SQUARE;
                                break;
                            case 2: tempFormation = Formation.DIAMOND;
                                break;
                            case 3: tempFormation = Formation.FOURLINE;
                                break;
                            case 4: tempFormation = Formation.CLUSTER;
                                break;
                            case 5: tempFormation = Formation.FULLLINE;
                                break;
                            case 6: tempFormation = Formation.VERTICALSIXELINE;
                                break;
                        }

                        AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                            (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                            + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), tempFormation, false); // frmSuitShoot.cs:3850-3852
                    }
                    else
                    {
                        //Deploy single spade
                        AddEnemy(SPADES, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (GAME_CurrentStageProperties.SPADES_MinYSpeed +
                            (rnd.NextDouble() * (GAME_CurrentStageProperties.SPADES_MaxYSpeed - GAME_CurrentStageProperties.SPADES_MinYSpeed))), Formation.SINGLE, false); // frmSuitShoot.cs:3858-3859
                    }
                    break;


                case GAME_Stage.DIAMONDS_AND_CLUBS_SHOWER: // frmSuitShoot.cs:3864
                    tempDouble = rnd.NextDouble(); // frmSuitShoot.cs:3865
                    if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob) // frmSuitShoot.cs:3867
                    {

                        AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                           (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                           + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), Formation.SINGLE, true); // frmSuitShoot.cs:3870-3872
                    }
                    else
                    {

                        AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, Formation.SINGLE, false); // frmSuitShoot.cs:3877
                    }
                    break;



                case GAME_Stage.DIAMONDS_HEARTS_CLUBS_SHOWER: // frmSuitShoot.cs:3883

                    tempDouble = rnd.NextDouble(); // frmSuitShoot.cs:3885
                    if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob) // frmSuitShoot.cs:3887
                    {
                        AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                           (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                           + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), Formation.SINGLE, true); // frmSuitShoot.cs:3889-3891
                    }
                    else if (tempDouble < GAME_CurrentStageProperties.CLUBS_Prob) // frmSuitShoot.cs:3893
                    {
                        AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, Formation.SINGLE, false); // frmSuitShoot.cs:3895
                    }
                    else
                    {
                        //Hearts
                        AddEnemy(HEARTS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                                                  (rnd.NextDouble() * (GAME_CurrentStageProperties.HEARTS_MaxYSpeed - GAME_CurrentStageProperties.HEARTS_MinYSpeed))
                                                  + GAME_CurrentStageProperties.HEARTS_MinYSpeed), Formation.SINGLE, false); // frmSuitShoot.cs:3900-3902
                    }

                    break;


                case GAME_Stage.CLUBS_SHOWER: // frmSuitShoot.cs:3908
                    intTemp2 = rnd.Next(7); // frmSuitShoot.cs:3909
                    switch (intTemp2) // frmSuitShoot.cs:3910-3926
                    {
                        case 0: tempFormation = Formation.TRIPLET;
                            break;
                        case 1: tempFormation = Formation.SQUARE;
                            break;
                        case 2: tempFormation = Formation.DIAMOND;
                            break;
                        case 3: tempFormation = Formation.FOURLINE;
                            break;
                        case 4: tempFormation = Formation.CLUSTER;
                            break;
                        case 5: tempFormation = Formation.FULLLINE;
                            break;
                        case 6: tempFormation = Formation.VERTICALSIXELINE;
                            break;
                    }
                    AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, tempFormation, false); // frmSuitShoot.cs:3927
                    break;


                case GAME_Stage.DIAMONDS_HEARTS_CLUBS_SHOWER_AND_SPADES_SINGLE: // frmSuitShoot.cs:3931
                    tempDouble = rnd.NextDouble(); // frmSuitShoot.cs:3932
                    if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob) // frmSuitShoot.cs:3934
                    {
                        //Deploy Diamond Formation

                        //Choose formation (TRIPLET, SQUARE, DIAMOND)-(2,3,6)
                        intTemp2 = rnd.Next(10); // frmSuitShoot.cs:3939
                        tempFormation = (Formation)intTemp2; // frmSuitShoot.cs:3940

                        AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                            (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                            + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), tempFormation, false); // frmSuitShoot.cs:3942-3944
                    }
                    else if (tempDouble < GAME_CurrentStageProperties.CLUBS_Prob) // frmSuitShoot.cs:3946
                    {
                        //Deploy CLUBS Formation

                        //Choose formation ALL
                        intTemp2 = rnd.Next(10); // frmSuitShoot.cs:3951
                        tempFormation = (Formation)intTemp2; // frmSuitShoot.cs:3952

                        AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, tempFormation, false); // frmSuitShoot.cs:3954
                    }
                    else if (tempDouble < GAME_CurrentStageProperties.HEARTS_Prob) // frmSuitShoot.cs:3956
                    {
                        //Choose formation (TRIPLET, SQUARE, DIAMOND)-(2,3,6)
                        intTemp2 = rnd.Next(3); // frmSuitShoot.cs:3959
                        switch (intTemp2) // frmSuitShoot.cs:3960-3968
                        {
                            case 0: tempFormation = Formation.TRIPLET;
                                break;
                            case 1: tempFormation = Formation.SQUARE;
                                break;
                            case 2: tempFormation = Formation.DIAMOND;
                                break;
                        }
                        //Deploy single heart
                        AddEnemy(HEARTS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0
                            , ((rnd.NextDouble() * (GAME_CurrentStageProperties.HEARTS_MaxYSpeed - GAME_CurrentStageProperties.HEARTS_MinYSpeed))
                        + GAME_CurrentStageProperties.HEARTS_MinYSpeed)
                        , tempFormation, false); // frmSuitShoot.cs:3971-3974

                    }
                    else
                    {
                        //Spades
                        AddEnemy(SPADES, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (GAME_CurrentStageProperties.SPADES_MinYSpeed +
                            (rnd.NextDouble() * (GAME_CurrentStageProperties.SPADES_MaxYSpeed - GAME_CurrentStageProperties.SPADES_MinYSpeed))), Formation.SINGLE, false); // frmSuitShoot.cs:3980-3981
                    }

                    break;


                case GAME_Stage.SPADES_SHOWER: // frmSuitShoot.cs:3987
                    AddEnemy(SPADES, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (GAME_CurrentStageProperties.SPADES_MinYSpeed +
                          (rnd.NextDouble() * (GAME_CurrentStageProperties.SPADES_MaxYSpeed - GAME_CurrentStageProperties.SPADES_MinYSpeed))), Formation.SINGLE, false); // frmSuitShoot.cs:3988-3989
                    break;
                case GAME_Stage.DIAMONDS_IN_ROWS: //WILL NEVER GET HERE, THIS IS CAUGHT ABOVE // frmSuitShoot.cs:3991
                    AddEnemy(DIAMONDS, 0, -50, 0,
                          GAME_CurrentStageProperties.DIAMONDS_MinYSpeed
                       , Formation.FULLLINE, false); // frmSuitShoot.cs:3992-3994
                    break;
            }
        }
        // frmSuitShoot.cs:3998-4010 was a commented-out block (an older random suit/formation deploy); not ported.
    }

    /// <summary>
    /// frmSuitShoot.cs:4015-4538 verbatim: add <paramref name="numFormation"/> at (<paramref name="x"/>,
    /// <paramref name="y"/>), each formation behind its 2009 room check against the stage's MaxNumberOfEnemies.
    /// Formations other than FULLLINE space their suits by the global enemySpacing (frmSuitShoot.cs:442, 28.0); FULLLINE
    /// uses the stage's EnemySpacing and ignores <paramref name="x"/>.
    /// </summary>
    public void AddEnemy(int suit, double x, double y, double xspeed, double yspeed, Formation numFormation, bool boolRandomYSpeed)
    {
        switch (numFormation) // frmSuitShoot.cs:4018
        {
            case Formation.SINGLE: // frmSuitShoot.cs:4020
                if (pools.Enemies.Count < GAME_CurrentStageProperties.MaxNumberOfEnemies) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4022
                {
                    TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4024

                    pools.Enemies.Add(new NastySuit(suit, x, y, xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4026-4055
                }
                break;

            case Formation.PAIR: // frmSuitShoot.cs:4059
                if (pools.Enemies.Count < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 1)) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4060
                {
                    //Make sure x is on screen
                    if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing); // frmSuitShoot.cs:4063


                    for (int i = 0; i < 2; i++) // frmSuitShoot.cs:4066
                    {
                        if (pools.Enemies.Count < GAME_CurrentStageProperties.MaxNumberOfEnemies) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4068
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4070

                            pools.Enemies.Add(new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4072-4099
                        }
                    }
                }
                break;


            case Formation.TRIPLET: // frmSuitShoot.cs:4106
                if (pools.Enemies.Count < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 3)) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4107
                {
                    //Make sure x is on screen
                    if ((x + (2.0 * enemySpacing)) > GAMEWIDTH) x = x - (2.0 * enemySpacing); // frmSuitShoot.cs:4110

                    for (int i = 0; i < 3; i++) // frmSuitShoot.cs:4112
                    {
                        TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4114

                        pools.Enemies.Add(new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4116-4144

                    }
                }

                break;



            case Formation.FOURLINE: // frmSuitShoot.cs:4153
                if (pools.Enemies.Count < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 4)) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4154
                {
                    //Make sure x is on screen
                    if ((x + (3.0 * enemySpacing)) > GAMEWIDTH) x = x - (3.0 * enemySpacing); // frmSuitShoot.cs:4157

                    for (int i = 0; i < 4; i++) // frmSuitShoot.cs:4159
                    {
                        TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4161
                        pools.Enemies.Add(new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4162-4189
                    }
                }
                break;

            case Formation.EIGHTLINE: // frmSuitShoot.cs:4194
                if (pools.Enemies.Count < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 8)) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4195
                {
                    //Make sure x is on screen
                    if ((x + (7.0 * enemySpacing)) > GAMEWIDTH) x = x - (7.0 * enemySpacing); // frmSuitShoot.cs:4198


                    for (int i = 0; i < 8; i++) // frmSuitShoot.cs:4201
                    {
                        TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4203
                        pools.Enemies.Add(new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4204-4232
                    }
                }
                break;

            case Formation.SQUARE: // frmSuitShoot.cs:4237
                if (pools.Enemies.Count < GAME_CurrentStageProperties.MaxNumberOfEnemies - 4) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4238
                {
                    //Make sure x is on screen
                    if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing); // frmSuitShoot.cs:4241

                    for (int j = 0; j < 2; j++) // frmSuitShoot.cs:4243
                    {
                        for (int i = 0; i < 2; i++) // frmSuitShoot.cs:4245
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4247
                            pools.Enemies.Add(new NastySuit(suit, x + (i * enemySpacing), y + (j * enemySpacing), xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4248-4275
                        }
                    }

                }
                break;


            case Formation.DIAMOND: // frmSuitShoot.cs:4283
                if (pools.Enemies.Count < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 4)) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4284
                {
                    //Make sure x is on screen
                    if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing); // frmSuitShoot.cs:4287

                    for (int j = 0; j < 2; j++) //LEFT AND RIGHT // frmSuitShoot.cs:4289
                    {
                        TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4291
                        pools.Enemies.Add(new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4292-4320
                    }

                    for (int i = 0; i < 2; i++) // frmSuitShoot.cs:4323
                    {
                        if (pools.Enemies.Count < GAME_CurrentStageProperties.MaxNumberOfEnemies) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4325
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4327
                            pools.Enemies.Add(new NastySuit(suit, x + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4328-4355
                        }
                    }
                }
                break;

            case Formation.CLUSTER: // frmSuitShoot.cs:4361

                if (pools.Enemies.Count < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 16)) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4363
                {

                    //Make sure x is on screen
                    if ((x + (5.0 * enemySpacing)) > GAMEWIDTH) x = x - (5.0 * enemySpacing); // frmSuitShoot.cs:4367

                    for (int j = 0; j < 6; j++) //LEFT AND RIGHT // frmSuitShoot.cs:4369
                    {
                        TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4371
                        pools.Enemies.Add(new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4372-4399
                    }


                    for (int k = 0; k < 5; k++) // frmSuitShoot.cs:4403
                    {
                        for (int i = 0; i < 2; i++) // frmSuitShoot.cs:4405
                        {
                            if (pools.Enemies.Count < GAME_CurrentStageProperties.MaxNumberOfEnemies) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4407
                            {
                                TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4409
                                pools.Enemies.Add(new NastySuit(suit, x + (k * enemySpacing) + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4410-4437
                            }

                        }
                    }
                }
                break;



            case Formation.FULLLINE: // frmSuitShoot.cs:4447
                if (GAME_CurrentFormationEnum == GAME_Stage.DIAMONDS_IN_ROWS) // frmSuitShoot.cs:4448
                {
                    p = ((1.0 * GAMEWIDTH) / (2.0 * GAME_CurrentStageProperties.EnemySpacing)); // frmSuitShoot.cs:4450
                    intTemp = (int)p; // frmSuitShoot.cs:4451
                    FullLineMultiplier = 2.0; // frmSuitShoot.cs:4452
                }
                else
                {
                    p = ((1.0 * GAMEWIDTH) / (1.0 * GAME_CurrentStageProperties.EnemySpacing)); // frmSuitShoot.cs:4456
                    intTemp = (int)p + 1; // frmSuitShoot.cs:4457
                    FullLineMultiplier = 1.0; // frmSuitShoot.cs:4458
                }

                if (pools.Enemies.Count < (GAME_CurrentStageProperties.MaxNumberOfEnemies - intTemp)) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4461
                {


                    for (int i = 0; i < intTemp; i++) // frmSuitShoot.cs:4465
                    {
                        TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4467
                        pools.Enemies.Add(new NastySuit(suit, (GAME_CurrentStageProperties.EnemySpacing / 2) + (i * (FullLineMultiplier * GAME_CurrentStageProperties.EnemySpacing)), y, xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4468-4495
                    }
                }
                break;

            case Formation.VERTICALSIXELINE: // frmSuitShoot.cs:4500
                if (pools.Enemies.Count < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 6)) //Automatic Check to ensure we have room for more enemies // frmSuitShoot.cs:4501
                {
                    for (int i = 0; i < 6; i++) // frmSuitShoot.cs:4503
                    {
                        TotalEnemiesDeployedThisRound++; //Add to number deployed // frmSuitShoot.cs:4505
                        pools.Enemies.Add(new NastySuit(suit, x, y - (i * enemySpacing), xspeed, yspeed, GAME_CurrentStageProperties, boolRandomYSpeed, rnd)); // frmSuitShoot.cs:4506-4533
                    }
                }
                break;
        }
    }
}
