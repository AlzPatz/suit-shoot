using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>The per-stage tuning table, ported from SetUpGameProperties (frmSuitShoot.cs:1186-1388).</summary>
public static class StageTable
{
    /// <summary>
    /// frmSuitShoot.cs:1160-1161 and :1186-1388, verbatim: allocate the 12 stages, set every stage to the defaults,
    /// then override per stage in the <c>switch</c>. There are no defaults for the deployment probabilities, so any
    /// probability a stage doesn't set stays 0.
    /// </summary>
    public static StageProperties[] SetUpGameProperties()
    {
        var GAME_StageProperties = new StageProperties[GAME_NumberOfStages]; // frmSuitShoot.cs:1160

        //Temp formation Enum
        GAME_Stage tempFormationEnum; // frmSuitShoot.cs:1189
        //Set up all the game stage properties here for easier modification/tweakins
        for (int i = 0; i < GAME_NumberOfStages; i++) // frmSuitShoot.cs:1191
        {
            // frmSuitShoot.cs:1193-1198
            GAME_StageProperties[i].HEARTS_MoveProb = heartsMoveProb;
            GAME_StageProperties[i].HEARTS_MoveRate = heartsMoveRate;
            GAME_StageProperties[i].HEARTS_Accuracey = heartsAccuracey;
            GAME_StageProperties[i].HEARTS_MoveBarrier = heartsMoveBarrier; //Remember this is pre calced in the constrcutor above as % of screen
            GAME_StageProperties[i].HEARTS_MinYSpeed = heartsMinYSpeed;
            GAME_StageProperties[i].HEARTS_MaxYSpeed = heartsMaxYSpeed;

            // frmSuitShoot.cs:1200-1207
            GAME_StageProperties[i].SPADES_FireRate = spadesFireRate;
            GAME_StageProperties[i].SPADES_AvoidanceSpeedMultiple = spadesAvoidanceSpeed;
            GAME_StageProperties[i].SPADES_Accuracey = spadesAccuracey;
            GAME_StageProperties[i].SPADES_StateChangeDuration = spadesStateChangeDuration;
            GAME_StageProperties[i].SPADES_MaxXSpeed = spadesMaxXSpeed;
            GAME_StageProperties[i].SPADES_Acceleration = spadesAcceleration;
            GAME_StageProperties[i].SPADES_MinYSpeed = spadesMinYSpeed;
            GAME_StageProperties[i].SPADES_MaxYSpeed = spadesMaxYSpeed;

            // frmSuitShoot.cs:1209-1211
            GAME_StageProperties[i].CLUBS_InitialSpeed = clubInitialSpeed;
            GAME_StageProperties[i].CLUBS_MaxSpeed = clubsMaxSpeed;
            GAME_StageProperties[i].CLUBS_Acceleration = clubsAcceleration;

            // frmSuitShoot.cs:1213-1214
            GAME_StageProperties[i].DIAMONDS_MinYSpeed = diamondsMinYSpeed;
            GAME_StageProperties[i].DIAMONDS_MaxYSpeed = diamondsMaxYSpeed;

            // frmSuitShoot.cs:1216-1217
            GAME_StageProperties[i].MaxNumberOfEnemies = MAXnumberOfEnemies;
            GAME_StageProperties[i].TimeBetweenEnemies = timeBetweenEnemyDeployment; //Default time

            //Enemy Spacing
            GAME_StageProperties[i].EnemySpacing = enemySpacing; // frmSuitShoot.cs:1220
            //Default percentage for powerup
            GAME_StageProperties[i].percentageNeedForPowerUp = PercentageNeededForPowerup; // frmSuitShoot.cs:1222

            //Default messages
            GAME_StageProperties[i].stageDescription = "New Stage"; // frmSuitShoot.cs:1225
            GAME_StageProperties[i].stageMessage = "Incomming Attack"; // frmSuitShoot.cs:1226

            tempFormationEnum = (GAME_Stage)i; // frmSuitShoot.cs:1228

            //NOTE THERE ARE NO DEFAULTS FOR THE DEPLOYMENT PROBABILITIES - ALL MUST BE CODED BELOW

            switch (tempFormationEnum) //OVERRIDE THE DEFAULT SETTINGS TO TUNE EACH STAGE HERE===== // frmSuitShoot.cs:1232
            {
                case GAME_Stage.DIAMONDS_NO_FORMATION: // frmSuitShoot.cs:1234
                    GAME_StageProperties[i].stageDescription = "Wave One: Outer Colony";
                    GAME_StageProperties[i].stageMessage = "Warning...Entering Suit Space";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 20; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 80;
                    GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 110;
                    GAME_StageProperties[i].TimeBetweenEnemies = 500;
                    GAME_StageProperties[i].DIAMONDS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                    break;
                case GAME_Stage.DIAMONDS_FORMATION_CLUBS_SINGLE: // frmSuitShoot.cs:1243
                    GAME_StageProperties[i].stageDescription = "Wave Two: Increased Resistance";
                    GAME_StageProperties[i].stageMessage = "Multiple Suit Types Detected";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 30; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 90;
                    GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 130;
                    GAME_StageProperties[i].CLUBS_InitialSpeed = 100;
                    GAME_StageProperties[i].TimeBetweenEnemies = 500;
                    GAME_StageProperties[i].DIAMONDS_Prob = 0.3; //Cumulative prob ie will give to clubs if diamonds not hit (0-0.3)
                    GAME_StageProperties[i].CLUBS_Prob = 1.0;
                    break;
                case GAME_Stage.DIAMONDS_AND_CLUBS_FORMATION_HEARTS_SINGLE: // frmSuitShoot.cs:1254
                    GAME_StageProperties[i].stageDescription = "Wave Three: Kamakazi Defenders";
                    GAME_StageProperties[i].stageMessage = "Warning...Hearts detected on collision course";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 40; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 80;
                    GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 120;
                    GAME_StageProperties[i].CLUBS_InitialSpeed = 90;
                    GAME_StageProperties[i].HEARTS_MinYSpeed = 70;
                    GAME_StageProperties[i].HEARTS_MaxYSpeed = 180;
                    GAME_StageProperties[i].TimeBetweenEnemies = 350;
                    GAME_StageProperties[i].DIAMONDS_Prob = 0.3; //Cumulative prob ie will give to clubs if diamonds not hit (0-0.3)
                    GAME_StageProperties[i].CLUBS_Prob = 0.6;
                    GAME_StageProperties[i].HEARTS_Prob = 1.0;

                    break;
                case GAME_Stage.DIAMONDS_SHOWER: // frmSuitShoot.cs:1269
                    GAME_StageProperties[i].stageDescription = "Wave Four: Diamond Storm";
                    GAME_StageProperties[i].stageMessage = "Attention...Incomming Diamond Wave";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 60; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 110;
                    GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 250;
                    GAME_StageProperties[i].TimeBetweenEnemies = 40;
                    GAME_StageProperties[i].DIAMONDS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                    break;
                case GAME_Stage.HEARTS_SINGLE: // frmSuitShoot.cs:1278
                    GAME_StageProperties[i].stageDescription = "Wave Five: Hearts Defence";
                    GAME_StageProperties[i].stageMessage = "High Numbers of Kamakazi Defenders Detected";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 100; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].HEARTS_MinYSpeed = 80;
                    GAME_StageProperties[i].HEARTS_MaxYSpeed = 170;
                    GAME_StageProperties[i].TimeBetweenEnemies = 200;
                    GAME_StageProperties[i].HEARTS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                    break;
                case GAME_Stage.DIAMONDS_FORMATION_SPADES_SINGLE: // frmSuitShoot.cs:1287
                    GAME_StageProperties[i].stageDescription = "Wave Six: Dogfighters";
                    GAME_StageProperties[i].stageMessage = "Warning...Suits may Return Fire";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 75; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 80;
                    GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 120;
                    GAME_StageProperties[i].SPADES_MinYSpeed = 100;
                    GAME_StageProperties[i].SPADES_MaxYSpeed = 250;
                    GAME_StageProperties[i].SPADES_FireRate = 3000;

                    GAME_StageProperties[i].TimeBetweenEnemies = 200;
                    GAME_StageProperties[i].SPADES_Prob = 1.0;
                    GAME_StageProperties[i].DIAMONDS_Prob = 0.4;
                    break;
                case GAME_Stage.DIAMONDS_AND_CLUBS_SHOWER: // frmSuitShoot.cs:1301
                    GAME_StageProperties[i].stageDescription = "Wave Seven: Multiple Storm";
                    GAME_StageProperties[i].stageMessage = "Attention...Incomming Waves";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 65; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 150;
                    GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 200;
                    GAME_StageProperties[i].CLUBS_InitialSpeed = 110;
                    GAME_StageProperties[i].CLUBS_MaxSpeed = 250;

                    GAME_StageProperties[i].TimeBetweenEnemies = 20;
                    GAME_StageProperties[i].DIAMONDS_Prob = 0.5; //100% Chance (Although not used, as is assumed to be diamonds)
                    GAME_StageProperties[i].CLUBS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                    break;
                case GAME_Stage.DIAMONDS_HEARTS_CLUBS_SHOWER: // frmSuitShoot.cs:1314
                    GAME_StageProperties[i].stageDescription = "Wave Eight: Triple Storm";
                    GAME_StageProperties[i].stageMessage = "Attention...Incomming Waves";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 140; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 150;
                    GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 200;
                    GAME_StageProperties[i].CLUBS_InitialSpeed = 110;
                    GAME_StageProperties[i].CLUBS_MaxSpeed = 280;
                    GAME_StageProperties[i].HEARTS_MinYSpeed = 170;
                    GAME_StageProperties[i].HEARTS_MaxYSpeed = 230;

                    GAME_StageProperties[i].TimeBetweenEnemies = 70;
                    GAME_StageProperties[i].DIAMONDS_Prob = 0.4;
                    GAME_StageProperties[i].CLUBS_Prob = 0.7;
                    GAME_StageProperties[i].HEARTS_Prob = 1.0;
                    break;
                case GAME_Stage.CLUBS_SHOWER: // frmSuitShoot.cs:1330
                    GAME_StageProperties[i].stageDescription = "Wave Nine: Club Farm";
                    GAME_StageProperties[i].stageMessage = "Attention...Grouped Aggressors";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 100; //Max number of enemies at the end of that stage
                    GAME_StageProperties[i].CLUBS_InitialSpeed = 180;
                    GAME_StageProperties[i].CLUBS_MaxSpeed = 400;

                    GAME_StageProperties[i].TimeBetweenEnemies = 25;
                    GAME_StageProperties[i].CLUBS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                    break;
                case GAME_Stage.DIAMONDS_HEARTS_CLUBS_SHOWER_AND_SPADES_SINGLE: // frmSuitShoot.cs:1340
                    GAME_StageProperties[i].stageDescription = "Wave Ten: Storm Dogfight";
                    GAME_StageProperties[i].stageMessage = "Warning...Return Fire expected From within Storm";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 160; //Max number of enemies at the end of that stage

                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 100;
                    GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 150;
                    GAME_StageProperties[i].CLUBS_InitialSpeed = 80;
                    GAME_StageProperties[i].CLUBS_MaxSpeed = 250;
                    GAME_StageProperties[i].HEARTS_MinYSpeed = 150;
                    GAME_StageProperties[i].HEARTS_MaxYSpeed = 200;
                    GAME_StageProperties[i].SPADES_MinYSpeed = 100;
                    GAME_StageProperties[i].SPADES_MaxYSpeed = 250;
                    GAME_StageProperties[i].SPADES_FireRate = 3000;

                    GAME_StageProperties[i].TimeBetweenEnemies = 30;
                    GAME_StageProperties[i].DIAMONDS_Prob = 0.2;
                    GAME_StageProperties[i].CLUBS_Prob = 0.4;
                    GAME_StageProperties[i].HEARTS_Prob = 0.8;
                    GAME_StageProperties[i].SPADES_Prob = 1.0;
                    //Gonna have DIAMONDS AND CLUBS AS STUCTURES and HEARTS AS SHOWER and SPADES AS SINGLE

                    break;
                case GAME_Stage.SPADES_SHOWER: // frmSuitShoot.cs:1363
                    GAME_StageProperties[i].stageDescription = "Wave Eleven: Final Battle";
                    GAME_StageProperties[i].stageMessage = "Warning...Multiple, Highly Dangerous Suits Detected";
                    GAME_StageProperties[i].MaxNumberOfEnemies = 150; //Max number of enemies at the end of that stage

                    GAME_StageProperties[i].SPADES_MinYSpeed = 200;
                    GAME_StageProperties[i].SPADES_MaxYSpeed = 300;
                    GAME_StageProperties[i].SPADES_FireRate = 4000;

                    GAME_StageProperties[i].TimeBetweenEnemies = 60;
                    GAME_StageProperties[i].SPADES_Prob = 1.0; //Not used

                    break;
                case GAME_Stage.DIAMONDS_IN_ROWS: // frmSuitShoot.cs:1376
                    GAME_StageProperties[i].stageDescription = "Final Revenge: The Suit Farm Core";
                    GAME_StageProperties[i].stageMessage = "Destroy as much of the Breeding-Core as possible";
                    GAME_StageProperties[i].DIAMONDS_MinYSpeed = 80; //ALL MOVE THIS SPEED
                    GAME_StageProperties[i].TimeBetweenEnemies = 250;
                    GAME_StageProperties[i].EnemySpacing = 10;
                    GAME_StageProperties[i].MaxNumberOfEnemies = 700;

                    break;
            }
        }

        return GAME_StageProperties;
    }
}
