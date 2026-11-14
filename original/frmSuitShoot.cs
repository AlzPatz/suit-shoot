using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Windows.Forms;
//Embedded ****
using System.Reflection;
//SOunds
using System.Media;



namespace PatsPokerPal
{
    public partial class frmSuitShoot : Form
    {
        //Game Variables
        //==================================================================================================================================================

        //GLobal Close Variable
        public bool ALIVE = true;

        //Sound Stuff
        SoundPlayer SP = new SoundPlayer(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.WAVS.Test.wav"));
        SoundPlayer HP = new SoundPlayer(Application.StartupPath + "\\happy.wav");
        SoundPlayer GP = new SoundPlayer(Application.StartupPath + "\\git.wav");

        private int lastmousex = 0;
       
        //AntiAlias
        private bool boolAA = false;
        //Trig Tables as would rather array lookup values than get poor old pc to do it (although it prob checks its own tables, but its just old school habit)
        public double[] SinTable = new double[360];
        public double[] CosTable = new double[360];

        private static string HighScoreFileName = string.Format(Application.StartupPath +  "\\HScore.ppp");

        private static HighScoreTable Highscoretable = new HighScoreTable();
        private static int NumberOfHighScoresInTable = 10;
        private static string[] HighScoreNames = new string[NumberOfHighScoresInTable];
        private static int[] HighScoreScores = new int[NumberOfHighScoresInTable];
        private static int[] ValidationCodes = new int[NumberOfHighScoresInTable];

        //Screen Size
        private static int GAMEWIDTH = 300;
        private static int GAMEHEIGHT = 450;

        private static int BOTTOMBARHEIGHT = 60;
        private static int FORMWIDTHADJUSTMENT = 5; //Accounting for the edges of the form
        private static int FORMHEIGHTADJUSTMENT = 26;

        private int TOPBARHEIGHT = 60;

        //Placement
        private int ShipDistanceFromBottom = 0;
        private double maxDistanceMoveForward = 22;
        private double PlayerYInitial; //Set at start so have reference when movign ship around (dont have to do long calc each frame)

        private int FormEdgeBar = 8;
        private int EnemeySpawnEdges = 5; //Sets how far from each side of level enemies can spawn

        //Max Number of Enemies and Bullets
        private int MAXnumberOfEnemies = 700; //DEFINES SIZE OF ARRAY - ENSURE LARGER THAN THE MOST SUITS WILL DISPLAY AT ONCE
        private int MaxnumberOfPbullets = 300;
        private int MAXnumberOfEbullets = 100;


        //Graphics object
        Graphics graphics;

        //Suit Types
        private const int SPADES = 0;
        private const int HEARTS = 1;
        private const int CLUBS = 2;
        private const int DIAMONDS = 3;
        //Bullet types
        private const int BLUE = 0;
        private const int RED = 1;
        private const int YELLOW = 2;

        //Bitmaps

        //Back Buffer
        private Bitmap bmpBackBuffer;
        //Sprites
        private Bitmap bmpBigShip;
        private Bitmap bmpBigShipHit;

        private Bitmap bmpLargeShip;
        private Bitmap bmpShip;
        private Bitmap bmpShip1;
        private Bitmap bmpShip2;

        private Bitmap bmpShipHit;
        private Bitmap bmpShipHit1;
        private Bitmap bmpShipHit2;

        private Bitmap bmpBulletBlue;
        private Bitmap bmpBulletRed;
        private Bitmap bmpBulletYellow;

        private Bitmap bmpSpades;
        private Bitmap bmpClubs;
        private Bitmap bmpHearts;
        private Bitmap bmpDiamonds;

        private Bitmap bmpExplosion1;
        private Bitmap bmpExplosion2;
        private Bitmap bmpExplosion3;
        private Bitmap bmpExplosion4;
        private Bitmap bmpExplosion5;
        private Bitmap bmpExplosion6;
        private Bitmap bmpExplosion7;
        private Bitmap bmpExplosion8;
        private Bitmap bmpExplosion9;
        private Bitmap bmpExplosion10;

        private Bitmap bmpShipExplosion1;
        private Bitmap bmpShipExplosion2;
        private Bitmap bmpShipExplosion3;
        private Bitmap bmpShipExplosion4;
        private Bitmap bmpShipExplosion5;
        private Bitmap bmpShipExplosion6;
        private Bitmap bmpShipExplosion7;
        private Bitmap bmpShipExplosion8;
        private Bitmap bmpShipExplosion9;
        private Bitmap bmpShipExplosion10;


        private Bitmap bmpBottomBar;
        private Bitmap bmpTopBar;

        private Bitmap bmpStar; //For the Star icon item

        private bool boolFadingToBlack = false; //Used to trigger fading to black
        private bool boolFadeComplete = false;
        public const int IN = 0;
        public const int OUT = 1;
        private int fadeDirection = IN;

        private double fadeSpeed = 0.7;
        private double doublefadeAlphaCount;
        private int fadeAlphaCount = 0;

        private double timeBetweenExplosionFrames = 0.06;

        //BackGround Stars
        private Bitmap bmpStars;

        //TitleScreen and Menu
        private Bitmap bmpApeLikePresents;
        private Bitmap bmpAGameBy;
        private Bitmap bmpSuitShootTitle;
        private Bitmap bmpBigSpade;
        private Bitmap bmpSuitShootMenu;

        private static Bitmap bmpApe;

        private Bitmap bmpHighScoreFrame;

        private Bitmap bmpInstructionScreen;

        private Bitmap bmpGrating;

        private Bitmap bmpMMlogo;
        private double MMbouncespeed = 0.8;
        private double MMbouncecount = 0;


        //Buttons
        private Bitmap bmpStartWhite;
        private Bitmap bmpStartRed;
        private Bitmap bmpHighScoresWhite;
        private Bitmap bmpHighScoresRed;
        private Bitmap bmpExitWhite;
        private Bitmap bmpExitRed;

        //Fonts

        private Font fontTopBorder = new Font("Arial", 8);
        private Font fontBottomBorderSetText = new Font("Arial", 5);
        private Font fontBottomBorder = new Font("Arial", 7);
        private Font fontHighScoreTable = new Font("Xirod", 8);
        private Font fontEnterName = new Font("Xirod", 8);
        private Font fontRetry = new Font("Xirod", 6);
        private Font fontPause = new Font("Xirod", 7);
        private Font fontGAMEOVER = new Font("Arial", 11);

        private Font fontLevelChange = new Font("Arial", 9);
        private Font fontPowerUpCollected = new Font("Arial", 8);
        private Font fontWeaponUpgrade = new Font("Arial", 8);
        private Font fontLowShieldsAndHull = new Font("Arial", 8);
        private Font fontLowWeapon = new Font("Arial", 7);
        private Font fontTimeLeft = new Font("Arial", 7);

        //Flashing Text Objects
        private FlashingTextDisplay[] ScreenMessages;
        private int MaxNumFlashingScreenMessages = 20;
        private int numScreenMessages = 0;

        //These stop multiple messages being drawn

        //Moved to FlashingTextDisplays
        /*
        public bool boolIsLowShield = false;
        public bool boolIsLowHealth = false;
        public bool boolIsLowWeapon = false;
        public bool boolIsPowerUp = false;
        */

        private bool cHealth = false; //Used when comparing what is critical 
        private bool cShield = false;

        private double speedLevelChange = 0.0025;
        private double speedPowerUpCollected = 0.01;
        private double speedWeaponUpgrade = 0.01;
        private double speedLowShieldsAndHull = 0.005;
        private double speedLowWeapon = 0.005;
        private double speedTimeLeft = 0.004;//Irrelevant as will be solid
        private double speedSuperGunActive = 0.003;//Irrelevant as will be solid

        private int timeLevelChange = 2500;
        private int timePowerUpCollected = 1500;
        private int timeWeaponUpgrade = 1500;
        private int timeLowShieldsAndHull = 100;
        private int timeLowWeapon = 500;
        private int timeTimeLeft = 1000; //Will end up repeating as solid anyway
        private int timeSuperGunActive = 100;

        private SolidBrush brushLevelChange = new SolidBrush(Color.WhiteSmoke);
        private SolidBrush brushPowerUpCollected = new SolidBrush(Color.Yellow);
        private SolidBrush brushWeaponUpgrade = new SolidBrush(Color.Red);
        private SolidBrush brushLowShieldsAndHull = new SolidBrush(Color.Red);
        private SolidBrush brushLowWeapon = new SolidBrush(Color.Red);
        private SolidBrush brushTimeLeft = new SolidBrush(Color.Cyan);
        private SolidBrush brushSuperGunActive = new SolidBrush(Color.Cyan);

        private int LevelChangex = GAMEWIDTH / 2;
        private int PowerUpCollectedx = GAMEWIDTH / 2;
        private int WeaponUpgradex = GAMEWIDTH / 2;
        private int LowShieldsAndHullx = GAMEWIDTH - 50;
        private int LowWeaponx = 30;
        private int TimeLeftx = GAMEWIDTH / 2;
        private int TimeSGx = GAMEWIDTH / 2;

        private int LevelChangey = GAMEHEIGHT / 2;
        private int PowerUpCollectedy = GAMEHEIGHT - 20;
        private int WeaponUpgradey = 3 * (GAMEHEIGHT / 4);
        private int LowShieldsAndHully = GAMEHEIGHT - 7;
        private int LowWeapony = GAMEHEIGHT - 7;
        private int TimeLefty = 70;
        private int TimeSGy = GAMEHEIGHT - 60;

        //Bullet stuff
        private double bulletTImeCount; //Set to time betwen player bullets so can fire straight away! in constructor

        private bool ENEMIESMOVEAFTERHIT = true;
        private bool CONSTANTBULLETSPEED = false;
        public bool STARBACKGROUND = true;
        public bool SCROLLINGBACKGROUND = true;
        public bool GAMEOVERFLASH = false;


        public bool boolTripleFire = true;

        //POsition Variables
        private double PlayerX;
        private double PlayerY;
        private double PlayerXSpeed;
        private double PlayerYSpeed;

        //Score
        private int PlayerScore = 0;
        private int DIAMONDSCORE = 10;
        private int CLUBSCORE = 20;
        private int HEARTSSCORE = 50;
        private int SPADESSCORE = 100;

        //Alive
        private bool PlayerALIVE = true;

        //Health
        private double PlayerMaxHealth = 100;
        private double PlayerMaxShield = 100;
        private double PlayerHealth = 100.0;
        private double PlayerShield = 100.0;
        private double PlayerHealthRechargeTime = 17;
        private double PlayerShieldRechargeTime = 12;

        //Powerup
        private double PercentageNeededForPowerup = 0.6; //DEFAULT FOR EACH LEVEL, MAY BE CHANGED LEVEL TO LEVEL

        //For the gauges
        private double MaxLinearHealth;
        private double MaxLinearShield;
        private double LinearHealth;
        private double LinearShield;

        //Animation of Hit
        private int ShipHitDuration = 200; //Milliseconds ship will go red for
        private int ShipHitCount = 0; //Resets when ship hit
        private bool boolShipHit = false; //sets when ship is hit
        //For judder
        private int shipJudderMovement = 0; //records how far in judder has moved!
        private int maxJudderMovement = 5;
        private int maxJudderStep = 5;
        //Size variables
        private int ShipWidth;
        private int ShipHeight;
        private double ShipHitBoxFactor = 0.6666;
        private int ShipHitBoxWidth;
        private int ShipHitBoxHeight;

        private int EnemyWidth;
        private int EnemyHeight;

        //Movement
        private double PlayerXAcceleration = 1500;
        private double HorizontalBrakingFactor = 3.5;
        private double HorizontalMaxSpeed = 300;

        //Vertical Movement
        private double YAcc = 240; //Acceleration or deceleration
        private double YDec = 1; //Linear BRaking (to help hit zero quicker)
        private double ShipBrakingFactor = 1.4; //Curved BRaking
        private double MaxYSpeed = 270;
        //Now done by distance
        private double ShipRestSpeed = 400;

        //Bullets
        private double speedBullet = -550;

        //Bullet Energy
        private double RealGunEnergy = 100;
        private double LinearGunEnergy;
        private double MaxRealEnergy = 100;
       
        private double MaxLinearEnergy;
        private int RechargeTime = 3;
        private bool boolJustChangedMaxGunEnergy = false;
        private double EnergySlowDownMultiple = 2.5;

        //Damage Variables
        private int CollisionDamageToHealth = 20;
        private int CollisionDamageToShield = 30;
        private int BulletDamageToHealth = 30;
        private int BulletDamageToShield = 50;

        //Animation
        private int playerFrame = 0;
        private int playerExplosionFrame = 1;
        private int numPlayerExplosionFrames = 10;
        private int playerExplosionFrameTimer = 0;
        private int playerMillisecsBetweenExplosionFrames = 30;

        //Timings
        private System.Diagnostics.Stopwatch frameTimer = new System.Diagnostics.Stopwatch();
        private int timeBetweenPlayerFrame = 0; //Counts time between frames
        private int setTimeBetweenFrames = 100; //Number of milliseconds between frame swtich
        private int timerLastFrameTime = 0;
        //Global Frame Timing Variables
        private int frameCurrentTime = 0;
        private int frameLastTime = 0;
        private double frameTIME = 0;
        //FPS TIMER
        private int frameFPSmillisecondssum = 0;
        private int frameFPScount = 0;
        private int frameFPSlasttime = 0;
        private double FPS = 0;

        private int EnemyDeploymentTimerCounter = 0;

        //Key first presses??

        //Button Bools
        private bool LEFT = false;
        private bool RIGHT = false;
        private bool THRUST = false;
        private bool FIRE = false;
        private bool SUPERGUN = false;

        private bool running = false;

        //Enemy Variables
        private NastySuit[] EnemySuits;
        private Bullet[] PlayerBullets;
        private Bullet[] EnemyBullets;

        private Bullet tempBullet = new Bullet(0, 0, 0, 0, 0);

        private Particle[] particles; //Will store number of particles
        private int MaxNumParticles = 350;
        private int numParticles = 0;

        //Thrust particle things
        private ExhaustParticle[] exParticles; //Will store number of particles
        private int MaxNumExParticles = 200;
        private int numExParticles = 0;

        private int exhaustwidth = 6;
        
        private int MaxNumParticlesFromEnemy = 50;
        private int MinNumParticlesFromEnemy = 15;
        private int numParticlesWhenDie = 100;

        private int numPBullets = 0; //Holds number of them on screen
        private int numEBullets = 0;
        private int numEnemies = 0;

        //Enemy Behaviour Variables (DEFAULTS - BEFORE MODIFIED FOR EACH STAGE)
        //----------------------------------------------------------------------
        private double heartsMoveProb = 0.97;
        private double heartsMoveRate = 2.0;
        private double heartsMoveBarrier; //Assigned Below using variable just below
        private double heartsAccuracey = 0.2; //(how far away from proper acceleration need towards player is acheived), ie (Acc = AccNeed * (1 + between +/-heartsAccuraceyAs%))
        private double heartsMoveScreenPercentage = 0.3333;
        private double heartsMinYSpeed = 50;
        private double heartsMaxYSpeed = 200;

        private double spadesFireRate = 10000.0;
        private double spadesAvoidanceSpeed = 3.0;
        private double spadesAccuracey = 0.7;
        private double spadesStateChangeDuration = 0.996;
        private double spadesMaxXSpeed = 75;
        private double spadesAcceleration = 2.5;
        private double spadesMinYSpeed = 50;
        private double spadesMaxYSpeed = 200;


        private double clubInitialSpeed = 60.0;
        private double clubsMaxSpeed = 380.0;
        private double clubsAcceleration = 4;

        private double diamondsMinYSpeed = 50.0;
        private double diamondsMaxYSpeed = 100.0;

        private double enemyBulletSpeed = 200;
        private double enemySpacing = 28.0; //Spacing between enemies in formation

        private int timeBetweenEnemyDeployment = 1000; //Default milli secs between enemy deployment
        //-------------------------------------------------------------------------

        private double blankAttribute = 0.0;



        //Random Number Generator
        private FastRandom rnd = new FastRandom();

        //Temp bool for array arrange and other little jobs
        private bool boolTemp = false;
        private int intTemp = 0;
        private int intTemp2 = 0;
        private int intTemp3 = 0; //Just another in case, so dont wanna overlap any of these
        private int intTemp4 = 0;
        private double tempDouble = 0;
        private Formation tempFormation;


        //Random Dust Bits
        private int MinDustSpeed = 250;
        private int MaxDustSpeed = 400;
        private DustBit[] dustBits;
        private int MAXnumberOfDustBits = 200;
        private double dustBitDensity = 0.150; //1 = will make bit every chance, 0 = never (Random.NextDouble() used)//Chance at zero spee dof dust bit
        private int numDustBits = 0;
        private double DustSpeedScaler = 1.8; //Dust is effected by speed this many more times than the suits
        private double DustDensityWithSpeedScaler = 0.450; //At max speech the chance of a dust bit being made per frame

        //Lets use a enum just for fun to allow us to easily produce formations of enemies
        public enum Formation
        {
            SINGLE, PAIR, TRIPLET, SQUARE, FOURLINE, EIGHTLINE, DIAMOND, CLUSTER, FULLLINE, VERTICALSIXELINE
        }

        private double p = 0; //Just to get fulline to work!!

        //Weapon Enums
        public enum GunType
        {
            SINGLE, DOUBLE, TRIPLE
        }

        public int playerPowerLevel = BLUE; //0 -Blue, 1 Red, 2 Yellow etc
        public GunType playerGunType = GunType.SINGLE;

        //Bullet times for BLUE, RED, YELLOW
        private double[] TimeBetweenBullets = { 0.16, 0.08, 0.06 };
        private double[] BulletEnergyCost = { 0.8, 0.4, 0.0 };
        //Gun types for the levels (TypexPower)
        private int[,] stageGunSelection = { { 0, 0, 1, 2, 2, 0, 0, 1, 1, 2, 2, 2 }, { 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1 } };

        //GAME SETUP VARIABLES
        //=====================================================================================================
        private int GAME_TotalTime = 600000; //Milliseconds of game (Average as is now done on distance)
        private int GAME_TotalDistance; //Length of game, initialised, based on the total time of the game

        private int GAME_PsuedoDistance = 10000; //Million Units in length
        private int GAME_CurrentPSuedoDistanceLeft;

        private int GAME_NumberOfStages = 12;

        private int GAME_PauseBetweenStagesMS = 1500;
        private int GAME_CurrentPauseBetweenStages = 0;
        private bool boolCurrentlyBetweenStages = false;

        private int GAME_CurrentTime = 0; //Tracking time and distance
        private int GAME_CurrentDistance = 0;

        private int GAME_CurrentStage = 0;

        //private bool GAME_Start = false;
        private bool GAME_End = false; //end of after game, to title screen
        private bool GAME_Over = false; //end of game
        private bool boolJustGameOver = false; //to single has only jsut ended
        private GAME_Stage GAME_CurrentFormationEnum = (GAME_Stage)0; //Set to first stage

        //Just a holder for information on the first fade in 
        private bool boolInitialFadeInComplete = false;

        private enum GAME_Stage
        {
            //The 12 different 'levels' (0 to 11)           //Bullet Change Notes
            DIAMONDS_NO_FORMATION,                          //Single Blue
            DIAMONDS_FORMATION_CLUBS_SINGLE,
            DIAMONDS_AND_CLUBS_FORMATION_HEARTS_SINGLE,     //Double Blue
            DIAMONDS_SHOWER,                                //Triple Blue
            HEARTS_SINGLE,
            DIAMONDS_FORMATION_SPADES_SINGLE,               //Single Red
            DIAMONDS_AND_CLUBS_SHOWER,
            DIAMONDS_HEARTS_CLUBS_SHOWER,                   //Double Red
            CLUBS_SHOWER,
            DIAMONDS_HEARTS_CLUBS_SHOWER_AND_SPADES_SINGLE, //Triple Red
            SPADES_SHOWER,
            DIAMONDS_IN_ROWS,
        }

        private double FullLineMultiplier = 0.0;


        //TO GET FINAL STAGE WORKING
        //Bool which sees if it is the final row of the last stage
        private bool boolIsFirstRowOfFinalRow = false;
        private NastySuit EnemyTrackerReference;

        private double[] stage_Portion_Values = { 1, 2, 2, 2, 3, 3, 2, 2, 2, 2, 2, 1 }; //Used to then calculate relative percentages, below
        private int[] stage_Distance_Values = new int[12];

        private bool boolJustStageChange = false;

        public struct StageProperties
        {
            public int MaxNumberOfEnemies;

            public double HEARTS_MoveProb;
            public double HEARTS_MoveRate;
            public double HEARTS_MoveBarrier;
            public double HEARTS_Accuracey;
            public double HEARTS_MinYSpeed;
            public double HEARTS_MaxYSpeed;
            public double HEARTS_Prob;

            public double SPADES_FireRate;
            public double SPADES_AvoidanceSpeedMultiple;
            public double SPADES_Accuracey;
            public double SPADES_StateChangeDuration;
            public double SPADES_MaxXSpeed;
            public double SPADES_Acceleration;
            public double SPADES_BulletSpeed;
            public double SPADES_MinYSpeed;
            public double SPADES_MaxYSpeed;
            public double SPADES_Prob;

            public double CLUBS_InitialSpeed;
            public double CLUBS_MaxSpeed;
            public double CLUBS_Acceleration;
            public double CLUBS_Prob;

            public double DIAMONDS_MinYSpeed;
            public double DIAMONDS_MaxYSpeed;
            public double DIAMONDS_Prob;

            public double EnemySpacing; //Spacing between enemies in formation
            public int TimeBetweenEnemies;

            public string stageMessage;
            public string stageDescription;

            public double percentageNeedForPowerUp;
        }

        public StageProperties[] GAME_StageProperties; //Set up later (constuctor)
        private StageProperties GAME_CurrentStageProperties;

        //Keeping track of % kill ratio
        private int TotalEnemiesDeployedThisRound = 0;
        private int TotalEnemiesKilledThisRound = 0;

        //Simple structure (Should have prob used rectangle lol!) that will hold guage details (note colours are manually coded later)
        //Also this is so overkill, just errored for some reason till i did this then i thought, **** ****!
        public struct Gauge
        {
            private int x;
            private int y;
            private int width;
            private int height;

            public Gauge(int X, int Y, int W, int H)
            {
                this.x = X;
                this.y = Y;
                this.width = W;
                this.height = H;
            }

            public int XPos
            {
                get { return x; }
                set { x = value; }
            }

            public int YPos
            {
                get { return y; }
                set { y = value; }
            }
            public int Width
            {
                get { return width; }
                set { width = value; }
            }
            public int Height
            {
                get { return height; }
                set { height = value; }
            }
        }

        //Interface Locations (Set up in constructor)
        public Gauge Gun;
        public Gauge Health;
        public Gauge Shield;

        //Power ups
        public enum PowerUpType
        {
            SUPERWEAPON
        }

        private int PowerUpYSpeed = 150;

        private static int MaxNumPowerUps = 4;
        private int PlayerNumberSuperBoost = 0;//Number of super weapon allowances
        private int GAME_numPowerups = 0;//stores the number around
        private PowerUp[] GAME_PowerUps = new PowerUp[MaxNumPowerUps];

        //Superboost gun stuff
        private bool boolIsSuperGun = false;
        private int TimeOfSuperGunMS = 25000;
        private int TimeCountSuperGun = 0;

        //Color factor, going to just consistnetly roate this from 0 to 255 and 0 again (if NumPowergun>0)
        private int PowerGunColorComponent = 0;
        private double doublePowerGunColorComponent = 0.0;
        private double PowerGunIndicationPulseSpeed = 1.4;
        private int PowerGunColorDirection = 1; //Direction of pulse

        //Some Brushes for the gun
        private SolidBrush SuperGunBrush;

        //VARIABLES::::
        //------
      
        //PLayer Colour Switching Stuff
        private SolidBrush WeaponPulseBrush;
        private int WeaponPulseColourComponent = 0;
        private double doubleWeaponPulseColourComponent = 0.0;
        private double WeaponPulseSpeed = 1.4;
        private int WeaponPulseColorDirection = 1; //Direction of pulse

        //Engine Colour Switching Stuff
        private LinearGradientBrush EngineBrush;
        private int EnginePulseCount = 0;
        private double doubleEnginePulseCount = 0;
        private double EnginePulseSpeed = 0.03;
        private int EnginePulseColorDirection = 1; //Direction of pulse

        //To control the flashes
        private double WeaponMarkFlashCount = 0;
        private bool WeaponMarkOn = false;
        private double WeaponMarkFlashSpeed = 0.01;

        //=====================================================================================================


        //Game State
        public enum PROGRAM_STATE
        {
            TITLESCREEN, MENU, GAME
        }

        PROGRAM_STATE PROGRAM_State = PROGRAM_STATE.TITLESCREEN; //We start at title screen
        private bool GAME_JustStarted = false; //Used to mark first pass through of loop in game mode


        //Temporay
        public bool boolMoveLevel = false;



        //=====================================================================================================
        //TITLESCREEN AND MENU VARIABLES

        private bool finishtitle = false;
        private int lengthApePic = 2700;
        private int lengthApe = 4000;
        private int lengthCreated = 8000;
        private int lengthTitle = 7000;
        private int screen = -1;
        private int timer = 0;
        private int timeamount = 0;
        private int initialpause = 1000;
        private int middlepause = 1000;
        private int middlepausecreatedby = 3000;
        private bool fadeInandOut = false;
        private int middlepausecount = 0;
        //Ape
        private int ApeY = -100;
        private int ApeX;
        private int ApeYStop;
        private int ApeYSpeed = 4;
        private int ApeWobbleTime = 200;
        private int ApeWobbleCount = 0;
        private bool ApeWobbleState = false;
        private int maxApeJudderStep = 1;
        private int maxApeJudderMovement = 1;
        private int ApeJudderMovement = 0;
        private bool ApeWobbleFinish = false;
        private int ApeWaitCount = 0;

        private bool stagejuststarted = true;
        private bool boolDoingStars = false;

        private double bigspadeY;
        private double bigspadeSpeed = 0;
        private double bigspadeAcc = 0.05;
        private bool BigSpadeMove = false;
        private bool BigSpadeGone = false;
        private int BigSpadeWaitCount = 0;
        private int BigSpadeWait = 2000;

        //Border
        private int menuBorderY = GAMEHEIGHT + BOTTOMBARHEIGHT + 200;
        private int menuBorderSpeed = 8;
        private bool boolBorderDone = false;

        //Options
        private int menuItemMoveComplete = 0; //None complete

        private int menuItemShakeCount = 0;
        private int menuItemShakeTime = 90;

        private static int menItemSpacing = 50;
        private int menuStartY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - menItemSpacing;
        private int menuHighScoreY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2);
        private int menuExitY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) + menItemSpacing;
        private int StartX = -200;
        private int HighScoreX = -200;
        private int ExitX = -200;

        private int menuItemMoveSpeed = 3;
        private int maxMenuJudderStep = 2;
        private int maxMenuJudderMovement = 1;
        private int MenuJudderMovement = 0;
        private bool boolMenuItemsComplete = false;

        //Title Screen
        private bool boolInitialTitleFadeInComplete = false;

        //When going to start screen
        private bool boolMovingToStart = false;
        //=====================================================================================================

        //=====================================================================================================
        //Main Menu Variables
        private int numOptionSelected = 0; //generics for menus (ie 0 is first time etc)

        private int numCurrentMenu = 0; //Start at Main

        private bool boolMainMenuNeedsOptionsAnimation = false;

        private bool boolJustGotToStartScreen = false; //Used so i know when i have just have to start fading in the instructions screen

        private const int menuMAIN = 0;
        private const int menuGAME = 1;
        private const int menuHIGHSCORES = 2;
        private const int menuEXIT = 3;

        private bool boolJustGotToMenu = true;
        private bool boolTransistionComplete = false;
        private bool boolLeavingScreen = false;

        private int HighScoreTableX = -500;
        private int HighScoreTableY = (GAMEHEIGHT / 2) + 30;
        private int HighScoreTableSpeed = 3;

        private bool boolTableInComplete = false;

        private int hsRankx = 7;
        private int hsNamex = 28;
        private int hsScorex = 142;
        private int hsLineSpacing = 27;
        private int hsYAdjust = -30;

        private SolidBrush myTopScoreBrush;
        private double TopScoreColourCount = 0;
        private double TopScoreColourRate = 1.3;
        private int TopScoreColourDirection = +1;

        //=====================================================================================================


        //End Game Screen Variables
        private bool boolHaveHighScore = false;
        private int highscorePosition = 0;


        private bool boolAtEnd = false;

        private bool boolJustReachedPoint = false;
        private bool boolNameComplete = false;

        private string highscoreNAME = "";
        private int maxNumberCharactersInName = 9;

        private bool boolCheckedTime = false;
        private bool boolLastPressWorked = false;


        private const int GAMEOVER = 0;
        private const int ENTERNAME = 1;
        private const int HIGHSCORE = 2;

        private bool boolFinishedGratingOpenAnitmation = false;
        private double countGratingOpen = 0.0;
        private double gratingOpenSpeed = 0.005;

        private int gratingX = GAMEWIDTH / 2;
        private int gratingY = GAMEHEIGHT / 2;

        //End game stuff
        private int countTimeUntilExit = 0;
        private int totalTImeUntilExit = 30000;
        private int secondsLeftUntilExit = 0;
        private bool boolretry = false;

        //Retry Text
        private double textRetryFlashCount = 0;
        private double textRetryFlashSpeed = 0.004;
        private bool textRetryDisplay = false;

        //Controlling Fade
        private bool boolJustHitGameFinalEnd = false;
        private bool boolEntryMade = false; //Ensures cant reelect retry or quit when chosen and fading

        //Pause after death
        private bool boolPausingAfterDeath = false;
        private int countWaitAfterDeath = 0;
        private int timeToWaitAfterDeath = 3000;

        //Pausing the Game
        private bool GAME_Paused = false;
        private double textPauseFlashCount = 0;
        private double textPauseFlashSpeed = 0.006;

        private bool textPauseDisplay = false;

        private double dstarBackGroundPos = 0.0;
        private double dstarBackGroundSpeed = 0.00015;
        private int istarBackGroundPos = 0;

        private double textGAMEOVERFlashCount = 0;
        private double textGAMEOVERFlashSpeed = 0.006;
        private bool textGODisplay = false;

        private SolidBrush gameoverBrush;
        private double gameoverFadeSpeed = 0.22;
        private double countgameoverFade = 0;
        private int goFadeDirection = +1;


        //Shield Stuff
        //SV:::
        private ColorBlend colorBlend = new ColorBlend();
        private PathGradientBrush shieldbrush;
        private int ShieldSize = 60;

        private Color[] colors = {
                           Color.FromArgb(0, 0,0, 0),    // BOUNADRY COLOUR
                           Color.FromArgb(60, 0,255, 0), 
                           Color.FromArgb(20, 0, 255, 0),
                           Color.FromArgb(0, 0, 0, 0),   //
                           Color.FromArgb(0, 0, 0, 0)};   // CENTRE COLOUR

        private float[] relativePositions = {
                           0f,       // BOUNDARY
                           0.2f,     
                           0.22f,
                           0.5f,
                           1.0f};    // CENTRE

        private double shieldAlphaFactor = 1.0; //1.0 for top opaqueness
   
        private double shieldRed = 0.0;
        private double shieldGreen = 0.0;
        private double shieldAlphaSpeed;
        private double shieldAlphaDefaultSpeed=1.0;	
        private double shieldAlphaDir = +1;
        private double shieldminAlpha = 0.5;

        private double shieldangle = 0.0;
        private double shieldanglespeed = 200.0;
        private double shieldangleextraspeed = 800.0;
        private double maxshielddistance = 6.0;
        private double shielddistance = 0.0;


        //----
        //==================================================================================================================================================
        //==================================================================================================================================================
        //End of Variables
        //==================================================================================================================================================
        //==================================================================================================================================================


        //CONSTRUCTOR OF THE FORM
        public frmSuitShoot()
        {
            InitializeComponent();
            //Set Size
            this.Width = GAMEWIDTH + FORMWIDTHADJUSTMENT;
            this.Height = GAMEHEIGHT + BOTTOMBARHEIGHT + FORMHEIGHTADJUSTMENT;
            //Set Backbuffer
            this.SetStyle(ControlStyles.DoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);

        }

        private void frmSuitShoot_Load(object sender, EventArgs e)
        {
            //Calcualte dem trig tables
            for(int i = 0; i<360;i++)
            {
                SinTable[i] = Math.Sin(((2.0*Math.PI) / 360.0) * (1.0 * i));
                CosTable[i] = Math.Cos(((2.0*Math.PI) / 360.0) * (1.0 * i));

                //Console.WriteLine("{0}: Sin={1},Cos={2}", i, SinTable[i], CosTable[i]);
            }
            //LOAD THE BITMAPS AND OTHER ONE TIME OBJECTS

            //Define the size of the Enemy and Bullet Arrays
            EnemySuits = new NastySuit[MAXnumberOfEnemies];
            PlayerBullets = new Bullet[MaxnumberOfPbullets];
            EnemyBullets = new Bullet[MAXnumberOfEbullets];
            //Start up particles
            particles = new Particle[MaxNumParticles];
            exParticles = new ExhaustParticle[MaxNumExParticles];

            //Dust bits
            dustBits = new DustBit[MAXnumberOfDustBits];

            //Screen Messages 
            ScreenMessages = new FlashingTextDisplay[MaxNumFlashingScreenMessages];

            //Back Buffer
            bmpBackBuffer = new Bitmap(GAMEWIDTH, GAMEHEIGHT + BOTTOMBARHEIGHT);
            //Sprites

      

            bmpLargeShip = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipLarge.bmp"));

            bmpBigShip = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipNewSmalll.bmp"));
            bmpBigShipHit = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipNewSmalllHit.bmp"));
            bmpBulletBlue = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.BulletBlue.bmp"));
            bmpBulletRed = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.BulletRed.bmp"));
            bmpBulletYellow = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.BulletYellow.bmp"));
            bmpSpades = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Spades.bmp"));
            bmpClubs = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Clubs.bmp"));
            bmpHearts = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Hearts.bmp"));
            bmpDiamonds = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Diamonds.bmp"));

            //Set up variable to use later
            EnemyWidth = bmpSpades.Width;
            EnemyHeight = bmpSpades.Height;

            bmpExplosion1 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion1.bmp"));
            bmpExplosion2 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion2.bmp"));
            bmpExplosion3 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion3.bmp"));
            bmpExplosion4 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion4.bmp"));
            bmpExplosion5 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion5.bmp"));
            bmpExplosion6 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion6.bmp"));
            bmpExplosion7 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion7.bmp"));
            bmpExplosion8= new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion8.bmp"));
            bmpExplosion9 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion9.bmp"));
            bmpExplosion10 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Explosion10.bmp"));

            bmpShipExplosion1 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp1.bmp"));
            bmpShipExplosion2 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp2.bmp"));
            bmpShipExplosion3 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp3.bmp"));
            bmpShipExplosion4 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp4.bmp"));
            bmpShipExplosion5 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp5.bmp"));
            bmpShipExplosion6 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp6.bmp"));
            bmpShipExplosion7 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp7.bmp"));
            bmpShipExplosion8 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp8.bmp"));
            bmpShipExplosion9 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp9.bmp"));
            bmpShipExplosion10 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipExp10.bmp"));

            bmpBottomBar = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.BottomBar.bmp"));
            bmpTopBar = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TopBar.bmp"));

            //TitleScreen and Menu
            bmpApeLikePresents = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.ApeLikeTitle.bmp"));
            bmpAGameBy = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.CreatedByAlex.bmp"));
            bmpSuitShootTitle = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.ShootSuit.bmp"));
            bmpBigSpade = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.BigSpade.bmp"));
            bmpSuitShootMenu = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.ShootSuitBorder.bmp"));

            bmpMMlogo = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.MM.bmp"));
            bmpApe = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.Ape2.bmp"));
            bmpInstructionScreen = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.tempInstructionScreen.bmp"));

            bmpHighScoreFrame = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.HighScoreFrame.bmp"));
            bmpGrating = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.Grating.bmp"));


            //Buttons
            bmpStartWhite = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.StartWhie.bmp"));
            bmpStartRed = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.StartRed.bmp"));
            bmpHighScoresWhite = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.HighScoresWhite.bmp"));
            bmpHighScoresRed = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.HighScoresRed.bmp"));
            bmpExitWhite = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.ExitWhite.bmp"));
            bmpExitRed = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.TitleScreen.ExitRed.bmp"));


            //Stars 
            bmpStars = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.StarsMine3.bmp"));

            //Power up star
            bmpStar = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.Star.bmp"));
            
            //Make Transparent
            bmpBulletRed.MakeTransparent(Color.Black);

            bmpLargeShip.MakeTransparent(Color.FromArgb(255, 0, 255, 0));
            bmpBigShip.MakeTransparent(Color.FromArgb(255,0,255,0));
            bmpBigShipHit.MakeTransparent(Color.FromArgb(255, 0, 255, 0));

            bmpMMlogo.MakeTransparent(Color.FromArgb(255,0,255,0));

            //int sizes = 40;
            bmpShip = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipNewSmallest.bmp"));
            bmpShip1 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipNewSmallest.bmp"));
            bmpShip2 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipNewSmallest.bmp"));
            bmpShipHit = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipNewSmallestHit.bmp"));
            bmpShipHit1 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipNewSmallestHit.bmp"));
            bmpShipHit2 = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("PatsPokerPal.Bitmaps.ShipNewSmallestHit.bmp"));

           
            bmpShip.MakeTransparent(Color.FromArgb(255,0,255,0));
            bmpShip1.MakeTransparent(Color.FromArgb(255, 0, 255, 0));
            bmpShip2.MakeTransparent(Color.FromArgb(255, 0, 255, 0));
            bmpShipHit.MakeTransparent(Color.FromArgb(255, 0, 255, 0));
            bmpShipHit1.MakeTransparent(Color.FromArgb(255, 0, 255, 0));
            bmpShipHit2.MakeTransparent(Color.FromArgb(255, 0, 255, 0));
          

            bmpBulletBlue.MakeTransparent(Color.Black);
            bmpBulletRed.MakeTransparent(Color.Black);
            bmpBulletYellow.MakeTransparent(Color.Black);
            bmpSpades.MakeTransparent(Color.Black);
            bmpClubs.MakeTransparent(Color.Black);
            bmpHearts.MakeTransparent(Color.Black);
            bmpDiamonds.MakeTransparent(Color.Black);

            bmpStar.MakeTransparent(Color.Black);

            bmpExplosion1.MakeTransparent(Color.Black);
            bmpExplosion2.MakeTransparent(Color.Black);
            bmpExplosion3.MakeTransparent(Color.Black);
            bmpExplosion4.MakeTransparent(Color.Black);
            bmpExplosion5.MakeTransparent(Color.Black);
            bmpExplosion6.MakeTransparent(Color.Black);
            bmpExplosion7.MakeTransparent(Color.Black);
            bmpExplosion8.MakeTransparent(Color.Black);
            bmpExplosion9.MakeTransparent(Color.Black);
            bmpExplosion10.MakeTransparent(Color.Black);


            bmpShipExplosion1.MakeTransparent(Color.Black);
            bmpShipExplosion2.MakeTransparent(Color.Black);
            bmpShipExplosion3.MakeTransparent(Color.Black);
            bmpShipExplosion4.MakeTransparent(Color.Black);
            bmpShipExplosion5.MakeTransparent(Color.Black);
            bmpShipExplosion6.MakeTransparent(Color.Black);
            bmpShipExplosion7.MakeTransparent(Color.Black);
            bmpShipExplosion8.MakeTransparent(Color.Black);
            bmpShipExplosion9.MakeTransparent(Color.Black);
            bmpShipExplosion10.MakeTransparent(Color.Black);

            bmpBottomBar.MakeTransparent(Color.Black);
            //bmpTopBar.MakeTransparent(Color.Black);  //No Need

            //TitleScreen and Menu
            bmpApeLikePresents.MakeTransparent(Color.Black);
            bmpAGameBy.MakeTransparent(Color.Black);
            bmpSuitShootTitle.MakeTransparent(Color.Black);
            bmpSuitShootMenu.MakeTransparent(Color.Black);
            bmpBigSpade.MakeTransparent(Color.Black);

            bmpApe.MakeTransparent(Color.Black);
            bmpHighScoreFrame.MakeTransparent(Color.Black);
            bmpInstructionScreen.MakeTransparent(Color.Black);
            bmpGrating.MakeTransparent(Color.White);

            //Buttons
            bmpStartWhite.MakeTransparent(Color.Black);
            bmpStartRed.MakeTransparent(Color.Black);
            bmpHighScoresWhite.MakeTransparent(Color.Black);
            bmpHighScoresRed.MakeTransparent(Color.Black);

            //Set Ship dimensions
            ShipWidth = bmpShip.Width;
            ShipHeight = bmpShip.Height;

            ShipHitBoxWidth = (int)(ShipHitBoxFactor * 1.0 * ShipWidth);
            ShipHitBoxHeight = (int)(ShipHitBoxFactor * 1.0 * ShipHeight);

            //Set up hearts move barrier
            heartsMoveBarrier = GAMEHEIGHT * heartsMoveScreenPercentage;

            //Set up the Distance
            GAME_TotalDistance = (int)ShipRestSpeed * GAME_TotalTime; //TOTAL DISTANCE IF NO SHIP ACCELERATION

            //Set up the relative level lengths
            //Sum up all the lengths
            for (int i = 0; i < GAME_NumberOfStages; i++) tempDouble += stage_Portion_Values[i];
            for (int j = 0; j < GAME_NumberOfStages; j++)
            {
                if (j > 0) //If not the first stage
                    stage_Distance_Values[j] = (int)(stage_Distance_Values[j - 1] + ((stage_Portion_Values[j] / tempDouble) * GAME_TotalDistance)); //remmeber double must be cumulative to 1.0
                else stage_Distance_Values[j] = (int)((stage_Portion_Values[j] / tempDouble) * GAME_TotalDistance);

            }

            //Set up Game Properties stuct
            GAME_StageProperties = new StageProperties[GAME_NumberOfStages];
            SetUpGameProperties();

            //Sort out bullet energy set up
            MaxLinearEnergy = Math.Pow(MaxRealEnergy, 1 / 3d);
            LinearGunEnergy = Math.Pow(RealGunEnergy, 1 / 3d);

            MaxLinearHealth = Math.Pow(PlayerMaxHealth, 1 / 3d);
            LinearHealth = Math.Pow(PlayerHealth, 1 / 3d);
            MaxLinearShield = Math.Pow(PlayerMaxHealth, 1 / 3d);
            LinearShield = Math.Pow(PlayerHealth, 1 / 3d);

            //Set up gauge properties
            Gun = new Gauge(10, GAMEHEIGHT + 14, 46, 39);
            Health = new Gauge(GAMEWIDTH - 37, GAMEHEIGHT + 10, 30, 45);
            Shield = new Gauge(GAMEWIDTH - 44, GAMEHEIGHT + 28, 13, 30);

            //Some stuff for Intro Menu
            ApeX = (GAMEWIDTH / 2) - (bmpApe.Width / 2);
            ApeYStop = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - (bmpApe.Height / 2) - 15;

           
           
        }

        //Method here as is important with set up
        private void SetUpGameProperties()
        {
            //Temp formation Enum
            GAME_Stage tempFormationEnum;
            //Set up all the game stage properties here for easier modification/tweakins
            for (int i = 0; i < GAME_NumberOfStages; i++)
            {
                GAME_StageProperties[i].HEARTS_MoveProb = heartsMoveProb;
                GAME_StageProperties[i].HEARTS_MoveRate = heartsMoveRate;
                GAME_StageProperties[i].HEARTS_Accuracey = heartsAccuracey;
                GAME_StageProperties[i].HEARTS_MoveBarrier = heartsMoveBarrier; //Remember this is pre calced in the constrcutor above as % of screen
                GAME_StageProperties[i].HEARTS_MinYSpeed = heartsMinYSpeed;
                GAME_StageProperties[i].HEARTS_MaxYSpeed = heartsMaxYSpeed;

                GAME_StageProperties[i].SPADES_FireRate = spadesFireRate;
                GAME_StageProperties[i].SPADES_AvoidanceSpeedMultiple = spadesAvoidanceSpeed;
                GAME_StageProperties[i].SPADES_Accuracey = spadesAccuracey;
                GAME_StageProperties[i].SPADES_StateChangeDuration = spadesStateChangeDuration;
                GAME_StageProperties[i].SPADES_MaxXSpeed = spadesMaxXSpeed;
                GAME_StageProperties[i].SPADES_Acceleration = spadesAcceleration;
                GAME_StageProperties[i].SPADES_MinYSpeed = spadesMinYSpeed;
                GAME_StageProperties[i].SPADES_MaxYSpeed = spadesMaxYSpeed;

                GAME_StageProperties[i].CLUBS_InitialSpeed = clubInitialSpeed;
                GAME_StageProperties[i].CLUBS_MaxSpeed = clubsMaxSpeed;
                GAME_StageProperties[i].CLUBS_Acceleration = clubsAcceleration;

                GAME_StageProperties[i].DIAMONDS_MinYSpeed = diamondsMinYSpeed;
                GAME_StageProperties[i].DIAMONDS_MaxYSpeed = diamondsMaxYSpeed;

                GAME_StageProperties[i].MaxNumberOfEnemies = MAXnumberOfEnemies;
                GAME_StageProperties[i].TimeBetweenEnemies = timeBetweenEnemyDeployment; //Default time

                //Enemy Spacing
                GAME_StageProperties[i].EnemySpacing = enemySpacing;
                //Default percentage for powerup
                GAME_StageProperties[i].percentageNeedForPowerUp = PercentageNeededForPowerup;

                //Default messages
                GAME_StageProperties[i].stageDescription = "New Stage";
                GAME_StageProperties[i].stageMessage = "Incomming Attack";

                tempFormationEnum = (GAME_Stage)i;

                //NOTE THERE ARE NO DEFAULTS FOR THE DEPLOYMENT PROBABILITIES - ALL MUST BE CODED BELOW

                switch (tempFormationEnum) //OVERRIDE THE DEFAULT SETTINGS TO TUNE EACH STAGE HERE=====
                {
                    case GAME_Stage.DIAMONDS_NO_FORMATION:
                        GAME_StageProperties[i].stageDescription = "Wave One: Outer Colony";
                        GAME_StageProperties[i].stageMessage = "Warning...Entering Suit Space";
                        GAME_StageProperties[i].MaxNumberOfEnemies = 20; //Max number of enemies at the end of that stage
                        GAME_StageProperties[i].DIAMONDS_MinYSpeed = 80;
                        GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 110;
                        GAME_StageProperties[i].TimeBetweenEnemies = 500;
                        GAME_StageProperties[i].DIAMONDS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                        break;
                    case GAME_Stage.DIAMONDS_FORMATION_CLUBS_SINGLE:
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
                    case GAME_Stage.DIAMONDS_AND_CLUBS_FORMATION_HEARTS_SINGLE:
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
                    case GAME_Stage.DIAMONDS_SHOWER:
                        GAME_StageProperties[i].stageDescription = "Wave Four: Diamond Storm";
                        GAME_StageProperties[i].stageMessage = "Attention...Incomming Diamond Wave";
                        GAME_StageProperties[i].MaxNumberOfEnemies = 60; //Max number of enemies at the end of that stage
                        GAME_StageProperties[i].DIAMONDS_MinYSpeed = 110;
                        GAME_StageProperties[i].DIAMONDS_MaxYSpeed = 250;
                        GAME_StageProperties[i].TimeBetweenEnemies = 40;
                        GAME_StageProperties[i].DIAMONDS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                        break;
                    case GAME_Stage.HEARTS_SINGLE:
                        GAME_StageProperties[i].stageDescription = "Wave Five: Hearts Defence";
                        GAME_StageProperties[i].stageMessage = "High Numbers of Kamakazi Defenders Detected";
                        GAME_StageProperties[i].MaxNumberOfEnemies = 100; //Max number of enemies at the end of that stage
                        GAME_StageProperties[i].HEARTS_MinYSpeed = 80;
                        GAME_StageProperties[i].HEARTS_MaxYSpeed = 170;
                        GAME_StageProperties[i].TimeBetweenEnemies = 200;
                        GAME_StageProperties[i].HEARTS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                        break;
                    case GAME_Stage.DIAMONDS_FORMATION_SPADES_SINGLE:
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
                    case GAME_Stage.DIAMONDS_AND_CLUBS_SHOWER:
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
                    case GAME_Stage.DIAMONDS_HEARTS_CLUBS_SHOWER:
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
                    case GAME_Stage.CLUBS_SHOWER:
                        GAME_StageProperties[i].stageDescription = "Wave Nine: Club Farm";
                        GAME_StageProperties[i].stageMessage = "Attention...Grouped Aggressors";
                        GAME_StageProperties[i].MaxNumberOfEnemies = 100; //Max number of enemies at the end of that stage
                        GAME_StageProperties[i].CLUBS_InitialSpeed = 180;
                        GAME_StageProperties[i].CLUBS_MaxSpeed = 400;

                        GAME_StageProperties[i].TimeBetweenEnemies = 25;
                        GAME_StageProperties[i].CLUBS_Prob = 1.0; //100% Chance (Although not used, as is assumed to be diamonds)
                        break;
                    case GAME_Stage.DIAMONDS_HEARTS_CLUBS_SHOWER_AND_SPADES_SINGLE:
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
                    case GAME_Stage.SPADES_SHOWER:
                        GAME_StageProperties[i].stageDescription = "Wave Eleven: Final Battle";
                        GAME_StageProperties[i].stageMessage = "Warning...Multiple, Highly Dangerous Suits Detected";
                        GAME_StageProperties[i].MaxNumberOfEnemies = 150; //Max number of enemies at the end of that stage

                        GAME_StageProperties[i].SPADES_MinYSpeed = 200;
                        GAME_StageProperties[i].SPADES_MaxYSpeed = 300;
                        GAME_StageProperties[i].SPADES_FireRate = 4000;

                        GAME_StageProperties[i].TimeBetweenEnemies = 60;
                        GAME_StageProperties[i].SPADES_Prob = 1.0; //Not used

                        break;
                    case GAME_Stage.DIAMONDS_IN_ROWS:
                        GAME_StageProperties[i].stageDescription = "Final Revenge: The Suit Farm Core";
                        GAME_StageProperties[i].stageMessage = "Destroy as much of the Breeding-Core as possible";
                        GAME_StageProperties[i].DIAMONDS_MinYSpeed = 80; //ALL MOVE THIS SPEED
                        GAME_StageProperties[i].TimeBetweenEnemies = 250;
                        GAME_StageProperties[i].EnemySpacing = 10;
                        GAME_StageProperties[i].MaxNumberOfEnemies = 700;

                        break;
                }

            }
        }

        private void ResetMainMenuVariables()
        {

            numOptionSelected = 0; //generics for menus (ie 0 is first time etc)
            numCurrentMenu = 0; //Start at Main
            boolMainMenuNeedsOptionsAnimation = false;
            boolJustGotToStartScreen = false; //Used so i know when i have just have to start fading in the instructions screen
            boolJustGotToMenu = true;
            boolTransistionComplete = false;
            boolLeavingScreen = false;
            HighScoreTableX = -500;
            HighScoreTableY = (GAMEHEIGHT / 2) + 30;
            boolTableInComplete = false;
            TopScoreColourCount = 0;
            TopScoreColourDirection = +1;

            //Not going to main menu!
            boolMovingToStart = false;

        }

        private void ResetTitleScreenVariables() //To do before going back through the title screen loop
        {
            finishtitle = false;
            screen = -1;
            timer = 0;
            timeamount = 0;
            initialpause = 1000;
            middlepause = 1000;
            fadeInandOut = false;
            middlepausecount = 0;
            //Ape
            ApeY = -100;
            ApeWobbleCount = 0;
            ApeWobbleState = false;
            ApeJudderMovement = 0;
            ApeWobbleFinish = false;
            ApeWaitCount = 0;

            stagejuststarted = true;
            boolDoingStars = false;

            bigspadeY = GAMEHEIGHT - (bmpLargeShip.Height / 2) - 150;
            bigspadeSpeed = 0;
            BigSpadeMove = false;
            BigSpadeGone = false;
            BigSpadeWaitCount = 0;

            //Border
            menuBorderY = GAMEHEIGHT + BOTTOMBARHEIGHT + 200;
            boolBorderDone = false;

            //Options
            menuItemMoveComplete = 0; //None complete

            menuItemShakeCount = 0;

            menuStartY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - menItemSpacing;
            menuHighScoreY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2);
            menuExitY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) + menItemSpacing;
            StartX = -200;
            HighScoreX = -200;
            ExitX = -200;

            menuItemMoveSpeed = 3;
            MenuJudderMovement = 0;
            boolMenuItemsComplete = false;

            //Title Screen
            boolInitialTitleFadeInComplete = false;
        }


        private void ResetGameVariables() //To do before starting each game
        {
            //Initial player starting places
            PlayerYInitial = 1.0 * ((GAMEHEIGHT - ShipDistanceFromBottom) - (ShipHeight));
            PlayerY = PlayerYInitial;

            PlayerX = 1.0 * (GAMEWIDTH / 2);
            //Set so can fire right away
            bulletTImeCount = TimeBetweenBullets[BLUE];

            //Reset Counters
            numDustBits = 0;
            numEBullets = 0;
            numEnemies = 0;

            //MAYBE REMOVE SOME OF THE EXPLICIT VALUE DECLARATIONS FROM THE VARIABLE DECLARATIONS AT START OF CODE (FOR TIDYNESS)
            PlayerScore = 0;
            PlayerALIVE = true;
            PlayerHealth = 100;
            PlayerShield = 100; //Reset these

            ShipHitCount = 0;
            RealGunEnergy = 100; //set linear too
            boolJustChangedMaxGunEnergy = false;
            playerFrame = 0;
            playerExplosionFrame = 1;
            playerExplosionFrameTimer = 0;
            timeBetweenPlayerFrame = 0;
            timerLastFrameTime = 0;
            frameCurrentTime = 0;
            frameLastTime = 0;
            frameTIME = 0;

            EnemyDeploymentTimerCounter = 0;

            boolTemp = false;
            intTemp = 0;
            intTemp2 = 0;
            tempDouble = 0;


            playerPowerLevel = BLUE;
            playerGunType = GunType.SINGLE;

            GAME_CurrentPauseBetweenStages = 0;
            boolCurrentlyBetweenStages = false;

            GAME_CurrentTime = 0;
            GAME_CurrentDistance = 0;
            GAME_CurrentStage = 0;



            GAME_CurrentFormationEnum = (GAME_Stage)0;

            boolIsFirstRowOfFinalRow = false;
            //Re set counts of stages
            TotalEnemiesDeployedThisRound = 0;
            TotalEnemiesKilledThisRound = 0;

            //Resset super gun stuff
            PlayerNumberSuperBoost = 0;//Number of super weapon allowances
            GAME_numPowerups = 0;//stores the number around
            TimeCountSuperGun = 0;

            doublePowerGunColorComponent = 0.0;
            PowerGunColorComponent = 0;

            boolIsSuperGun = false;
            GAME_JustStarted = false;
            GAME_Over = false;
            GAME_End = false;
            boolJustGameOver = false;

            boolLastPressWorked = false;

            boolCheckedTime = false; //Ensure dont keep looking at the end of the game time

            //Reset and remove
            for (int i = 0; i < MAXnumberOfEnemies; i++)
            {
                EnemySuits[i] = null;

            }
            numEnemies = 0;
            for (int i = 0; i < MaxnumberOfPbullets; i++)
            {
                PlayerBullets[i] = null;

            }
            numPBullets = 0;

            for (int i = 0; i < MAXnumberOfEbullets; i++)
            {
                EnemyBullets[i] = null;

            }
            numEBullets = 0;

            for (int i = 0; i < MAXnumberOfDustBits; i++)
            {
                dustBits[i] = null;

            }
            numDustBits = 0;

            for (int i = 0; i < MaxNumFlashingScreenMessages; i++)
            {
                ScreenMessages[i] = null;

            }
            numScreenMessages = 0;

            for (int i = 0; i < MaxNumParticles; i++)
            {
                particles[i] = null;

            }
            numParticles = 0;

            for (int i = 0; i < MaxNumExParticles; i++)
            {
                exParticles[i] = null;

            }
            numExParticles = 0;


            //Highscores etc
            boolHaveHighScore = false;
            highscorePosition = 0;
            boolAtEnd = false;
            boolJustReachedPoint = false;
            highscoreNAME = "";
            boolCheckedTime = false;
            boolLastPressWorked = false;
            HighScoreTableX = -500;
            HighScoreTableY = (GAMEHEIGHT / 2) + 30;
            HighScoreTableSpeed = 3;
            boolTableInComplete = false;
            TopScoreColourCount = 0;

            //Menus and End Interface Etc
            boolFinishedGratingOpenAnitmation = false;
            countGratingOpen = 0.0;
            //End game stuff
            countTimeUntilExit = 0;
            secondsLeftUntilExit = 0;
            boolretry = false;
            //Retry Text
            textRetryFlashCount = 0;
            textRetryDisplay = false;
            //Controlling Fade
            boolJustHitGameFinalEnd = false;
            boolEntryMade = false; //Ensures cant reelect retry or quit when chosen and fading
            //Pause after death
            boolPausingAfterDeath = false;
            countWaitAfterDeath = 0;
            //Pausing the Game
            GAME_Paused = false;
            textPauseFlashCount = 0;
            textPauseDisplay = false;

            //Start scrolling, Game over words
            dstarBackGroundPos = 0.0;
            istarBackGroundPos = 0;
            textGAMEOVERFlashCount = 0;
            textGODisplay = false;
            countgameoverFade = 0;
            goFadeDirection = +1;

            FlashingTextDisplay.boolIsLowHealthOrShield = false;
            FlashingTextDisplay.boolIsLowWeapon = false;
            FlashingTextDisplay.boolIsPowerUp = false;
            FlashingTextDisplay.boolIsTimeLeft = false;
            FlashingTextDisplay.boolIsSuperGun = false;

            cHealth = false;
            cShield = false;


            //Engine Colour Switching Stuff
            EnginePulseCount = 0;
            doubleEnginePulseCount = 0;
            EnginePulseColorDirection = 1; //Direction of pulse

            //To control the flashes
            WeaponMarkFlashCount = 0;
            WeaponMarkOn = false;

        }

        private void frmSuitShoot_FormClosing(object sender, FormClosingEventArgs e)
        {
            //Make this variable false so that can be read from frmPokerPalLite so as knows whether to open another form or not
            running = false; //end the loop
            ALIVE = false;
            this.Dispose();
        }


        //GAME LOOP
        //==============================================================
        private void GameLoop()
        {
            //START THE GLOBAL TIMER
            frameTimer.Start();

            do
            {

                //Capture Frame Time
                frameCurrentTime = (int)frameTimer.ElapsedMilliseconds;
                //Calculate time since last frame
                frameTIME = (1.0 * (frameCurrentTime - frameLastTime)) / 1000.0;
                timeamount = frameCurrentTime - frameLastTime;

                //Check for end of Game (will reset title variables here aswell!!)
                if (GAME_End)
                {
                    if (boolJustHitGameFinalEnd)
                    {
                        //Set up fade
                        fadeAlphaCount = 0;
                        doublefadeAlphaCount = 0.0;
                        fadeDirection = OUT;
                        boolFadeComplete = false;
                        boolFadingToBlack = true;

                        boolJustHitGameFinalEnd = false;

                    }
                    //Fade out then do this ****

                    if (boolFadeComplete)
                    {

                        if (boolretry)
                        {
                            ResetGameVariables(); //Not need but might aswell do here to ensure all reset
                            GAME_JustStarted = true;
                            PROGRAM_State = PROGRAM_STATE.GAME;
                        }
                        else
                        {
                            ResetTitleScreenVariables();
                            PROGRAM_State = PROGRAM_STATE.TITLESCREEN;
                        }
                        GAME_End = false;
                    }
                }


                //SWITCH THE PROGRAM STATE WE ARE IN
                //=========================================================================================
                switch (PROGRAM_State)
                {
                    case PROGRAM_STATE.TITLESCREEN:
                        RunTitleScreen();
                        if (finishtitle) PROGRAM_State = PROGRAM_STATE.MENU; //Move to the menu (finishtitle is set in the RunTitleScree() method
                        ResetMainMenuVariables(); //Ensure menu works all ok!
                        break;

                    case PROGRAM_STATE.MENU:
                        RunMainMenu();

                        break;

                    case PROGRAM_STATE.GAME:

                        if (GAME_JustStarted)
                        {
                            //Start Song
                            GP.PlayLooping();

                            GAME_JustStarted = false;
                            //Set Properties to first stage
                            GAME_CurrentStageProperties = GAME_StageProperties[0];
                            //Reset all Game Variables
                            ResetGameVariables();
                            //Reset the Big Clock count
                            frameTimer.Reset();
                            frameTimer.Start();
                            //For the FPS COunter
                            frameFPSlasttime = 0;

                            //Start the first fade in
                            boolFadeComplete = false;
                            boolFadingToBlack = true;
                            fadeDirection = IN;
                            fadeAlphaCount = 0;
                            doublefadeAlphaCount = 0.0;
                            boolInitialFadeInComplete = false;

                        }

                        //Just ensure all is reset after the first fade
                        if ((!boolInitialFadeInComplete) && (boolFadeComplete))
                        {
                            boolFadingToBlack = false;
                            boolInitialFadeInComplete = true;
                            //Give first level message
                            //We have reached the new level so we should write the description to the screen!
                            if (numScreenMessages < MaxNumFlashingScreenMessages - 1) //Adding two messages!
                            {
                                ScreenMessages[numScreenMessages] = new FlashingTextDisplay(LevelChangex, LevelChangey, GAME_CurrentStageProperties.stageDescription
                                            , speedLevelChange, timeLevelChange, ref fontLevelChange, ref brushLevelChange, false, 0);

                                ScreenMessages[numScreenMessages + 1] = new FlashingTextDisplay(LevelChangex, LevelChangey + 20, GAME_CurrentStageProperties.stageMessage
                                            , speedLevelChange, timeLevelChange, ref fontLevelChange, ref brushLevelChange, false, 0);

                                numScreenMessages += 2;

                            }

                        }

                        //What to do if on the game over screen
                        if (GAME_Over)
                        {
                            if (boolJustGameOver)
                            {
                                //This is used jsut to give a pause between the player dying and the end of the game
                                countWaitAfterDeath = 0; //reset timer
                                //Have just reached game over point
                                boolJustGameOver = false;
                                boolPausingAfterDeath = true;
                            }

                            if (boolPausingAfterDeath)
                            {
                                countWaitAfterDeath += timeamount;
                                if (countWaitAfterDeath > timeToWaitAfterDeath)
                                {
                                    //Reset Variables
                                    boolJustReachedPoint = false;
                                    boolNameComplete = false;

                                    PlayerALIVE = false; //Destroy the ship!

                                    boolPausingAfterDeath = false;


                                    //Check position and table etc
                                    highscorePosition = Highscoretable.CalculatePositionInTable(ref PlayerScore, ref HighScoreScores, ref NumberOfHighScoresInTable);
                                    if (highscorePosition < NumberOfHighScoresInTable)
                                    {
                                        boolHaveHighScore = true;
                                    }
                                    else
                                    {
                                        boolHaveHighScore = false;
                                    }

                                    if (!boolHaveHighScore)
                                    {
                                        boolAtEnd = true;
                                        countGratingOpen = 0.0;
                                        boolFinishedGratingOpenAnitmation = false;
                                    }

                                    boolJustReachedPoint = true; //Will set the next stage in motion
                                }
                            }

                            if ((boolHaveHighScore) && (!boolAtEnd))
                            {
                                //Enter in name (Done from key press form events)
                                if (boolNameComplete)
                                {
                                    boolFinishedGratingOpenAnitmation = false;

                                    //Let's close the grating
                                    countGratingOpen -= gratingOpenSpeed * timeamount;
                                    if (countGratingOpen < 0.0)
                                    {
                                        countGratingOpen = 0.0;
                                        boolAtEnd = true;
                                        boolJustReachedPoint = true;

                                    }

                                }

                                //Open Grating
                                if ((!boolFinishedGratingOpenAnitmation) && (!boolNameComplete))
                                {
                                    countGratingOpen += gratingOpenSpeed * timeamount;
                                    if (countGratingOpen > 1.0)
                                    {
                                        boolFinishedGratingOpenAnitmation = true;
                                        countGratingOpen = 1.0;
                                    }
                                }
                            }

                            if (boolAtEnd)
                            {
                                if (boolJustReachedPoint)
                                {
                                    boolJustReachedPoint = false;

                                    //End of Game count down reset
                                    countTimeUntilExit = 0;


                                    if (boolHaveHighScore)
                                    {
                                        //Write High Score to file

                                        Highscoretable.AddScoreAndReSortArray(ref NumberOfHighScoresInTable, ref HighScoreScores
                                                                    , ref HighScoreNames, ref ValidationCodes, ref PlayerScore, ref highscoreNAME, ref highscorePosition);
                                        //Write the table
                                        Highscoretable.WriteToTable(ref HighScoreFileName, ref NumberOfHighScoresInTable, ref HighScoreNames, ref HighScoreScores);

                                        //Console.WriteLine("Position : " + highscorePosition.ToString());
                                    }

                                    //Reset HighScoreTabelPosition
                                    HighScoreTableX = -500;
                                    HighScoreTableY = (GAMEHEIGHT / 2) + 30;
                                }

                                //Update countdown time
                                countTimeUntilExit += timeamount;
                                secondsLeftUntilExit = (totalTImeUntilExit - countTimeUntilExit) / 1000;

                                HighScoreTableX += HighScoreTableSpeed * timeamount;
                                if (HighScoreTableX > GAMEWIDTH / 2)
                                {
                                    HighScoreTableX = GAMEWIDTH / 2;
                                    boolTableInComplete = true;
                                }

                                //If time runs out we simply restart the whole program
                                //Do final countdown
                                if ((secondsLeftUntilExit < 0) && (!boolFadingToBlack))
                                {
                                    boolJustHitGameFinalEnd = true;
                                    GAME_End = true;
                                    boolretry = false;
                                }

                                //To ensure no negative count on screen
                                if (secondsLeftUntilExit < 0) secondsLeftUntilExit = 0;

                            }
                        }

                        //THE STUFF THAT CANNOT BE DONE PAUSED!
                        if (!GAME_Paused)
                        {

                            //If Dead Update Explosion Frame Counter
                            if (!PlayerALIVE)
                            {
                                playerExplosionFrameTimer += frameCurrentTime - frameLastTime;
                                PowerGunColorComponent = 0;

                            }
                            else
                            {
                                //UPdate timer if supergun being used
                                if (boolIsSuperGun)
                                {
                                    playerPowerLevel = YELLOW;//ensure on correct power level
                                    TimeCountSuperGun += frameCurrentTime - frameLastTime;

                                    if (TimeCountSuperGun > TimeOfSuperGunMS)
                                    {
                                        //Stop the gun
                                        boolIsSuperGun = false;
                                        TimeCountSuperGun = 0;
                                        //Reset Power Levek
                                        playerPowerLevel = stageGunSelection[1, GAME_CurrentStage]; //This stages power level
                                    }
                                    //Console.WriteLine("Power Level: " + playerPowerLevel + " , TimeLeftForSuperGun: " + (TimeOfSuperGunMS - TimeCountSuperGun).ToString());

                                    //Now if using super gun, write to screen!
                                    if (((numScreenMessages < MaxNumFlashingScreenMessages)) && (!FlashingTextDisplay.boolIsSuperGun) && (PlayerALIVE))
                                    {
                                        ScreenMessages[numScreenMessages] = new FlashingTextDisplay(TimeSGx, TimeSGy, "SUPER WEAPON ACTIVE: F*CK EM UP!"
                                                    , speedSuperGunActive, timeSuperGunActive, ref fontTimeLeft, ref brushSuperGunActive, true, 5);
                                        numScreenMessages++;
                                        FlashingTextDisplay.boolIsSuperGun = true;
                                    }
                                }

                                //Update PowerGun Colour Pulse Timer
                                doublePowerGunColorComponent += (PowerGunIndicationPulseSpeed * (1.0 * PowerGunColorDirection) * (frameTIME * 1000.0));
                                PowerGunColorComponent = (int)doublePowerGunColorComponent;
                                //Update PowerGun Colour Pulse Timer
                                doubleWeaponPulseColourComponent += (WeaponPulseSpeed * (1.0 * WeaponPulseColorDirection) * (frameTIME * 1000.0));
                                WeaponPulseColourComponent = (int)doubleWeaponPulseColourComponent;
                                //Update PowerGun Colour Pulse Timer
                                doubleEnginePulseCount += (EnginePulseSpeed * (1.0 * EnginePulseColorDirection) * (frameTIME * 1000.0));
                                EnginePulseCount = (int)doubleEnginePulseCount;


                                //Check if too high or low
                                if (PowerGunColorComponent > 255) { doublePowerGunColorComponent = 255.0; PowerGunColorComponent = 255; PowerGunColorDirection = PowerGunColorDirection * -1; }
                                if (PowerGunColorComponent < 0) { doublePowerGunColorComponent = 0.0; PowerGunColorComponent = 0; PowerGunColorDirection = PowerGunColorDirection * -1; }
                                //Check if too high or low
                                if (WeaponPulseColourComponent > 255) { doubleWeaponPulseColourComponent = 255.0; WeaponPulseColourComponent = 255; WeaponPulseColorDirection = WeaponPulseColorDirection * -1; }
                                if (WeaponPulseColourComponent < 0) { doubleWeaponPulseColourComponent = 0.0; WeaponPulseColourComponent = 0; WeaponPulseColorDirection = WeaponPulseColorDirection * -1; }
                                //Check if too high or low

                                /*
                                if (EnginePulseCount > 30) { doubleEnginePulseCount = 30.0; EnginePulseCount = 30; EnginePulseColorDirection = EnginePulseColorDirection * -1; }
                                if (EnginePulseCount < 0) { doubleEnginePulseCount = 0.0; EnginePulseCount = 0; EnginePulseColorDirection = EnginePulseColorDirection * -1; }
                                 */
                                 if (EnginePulseCount > 30) { doubleEnginePulseCount = 0.0; EnginePulseCount = 0; EnginePulseColorDirection = EnginePulseColorDirection * -1; }

                                //Update the Weapon Lights flashing thing
                                 WeaponMarkFlashCount += (WeaponMarkFlashSpeed * (frameTIME * 1000.0));
                                 if (WeaponMarkFlashCount > 1.0)
                                 {
                                     WeaponMarkFlashCount = 0.0;
                                     if (WeaponMarkOn) WeaponMarkOn = false;
                                     else WeaponMarkOn = true;
                                 }
                                 
                                //Check if too high or low

                            }


                            if (boolShipHit) ShipHitCount += timeamount; //Update counter of hit if hit



                            //UPdate Current Time
                            GAME_CurrentTime += timeamount;
                            //Update Current Distance 
                            GAME_CurrentDistance += (int)((ShipRestSpeed + PlayerYSpeed) * (frameTIME * 1000)); //* 1000 top rebase frameTIME to milliseconds

                            //Update Pseudo Distance Calculation (Distance to start of last stage!)
                            GAME_CurrentPSuedoDistanceLeft = GAME_PsuedoDistance - (int)((1.0 * GAME_CurrentDistance / (1.0 * stage_Distance_Values[GAME_NumberOfStages - 2])) * 1.0 * GAME_PsuedoDistance);
                            if (GAME_CurrentPSuedoDistanceLeft < 0) GAME_CurrentPSuedoDistanceLeft = 0;

                            //Also update enemy deployment counter
                            EnemyDeploymentTimerCounter += (int)(frameTimer.ElapsedMilliseconds) - frameFPSlasttime;
                            //And the stage pause bit!
                            if (boolCurrentlyBetweenStages)
                            {
                                GAME_CurrentPauseBetweenStages += (int)(frameTimer.ElapsedMilliseconds) - frameFPSlasttime;
                            }

                            //GAME COMPONENTS
                            Input();
                            SoundManger();
                            UpdateEnergies();
                            UpdateGame();
                            CollisionDetection();
                            AddDustBits();

                            RIGHT = false;
                            LEFT = false;

                        } //END OF IF NOT PAUSED
                        break;

                }
                //END OF GAME STATE SWITCH

                //Process fading
                if (boolFadingToBlack)
                {
                    if (!boolFadeComplete)
                    {
                        doublefadeAlphaCount += fadeSpeed * 1.0 * (int)((frameTimer.ElapsedMilliseconds) - frameFPSlasttime);
                        if (doublefadeAlphaCount > 255.0)
                        {
                            doublefadeAlphaCount = 255.0;
                            boolFadeComplete = true; //rem still have to set boolfadingtoblack to false, when wanna see again
                            //If fading in then can safely say this is the end of the fade
                            //if (fadeDirection == IN) boolFadingToBlack = false;
                        }
                    }
                    if (fadeDirection == OUT)
                    {
                        fadeAlphaCount = (int)doublefadeAlphaCount;
                    }
                    else//IN
                    {
                        fadeAlphaCount = 255 - (int)doublefadeAlphaCount;
                    }

                }

                //This function holds stuff for all states of the Game
                if (!GAME_JustStarted) AnimateAndDraw(); //Ensures we dont get a wrap over frame of game before reset


                //FPS Calculation
                frameFPScount++;
                frameFPSmillisecondssum += (int)(frameTimer.ElapsedMilliseconds) - frameFPSlasttime;
                frameFPSlasttime = (int)frameTimer.ElapsedMilliseconds;

                if (frameFPSmillisecondssum > 1000)
                {
                    FPS = 1000.0 * (1.0 * frameFPScount / frameFPSmillisecondssum);
                    //lblFPS.Text = FPS.ToString("#0.00"); //Will draw to screen in main game
                    //Reset Count
                    frameFPSmillisecondssum = 0;
                    frameFPScount = 0;
                }

                //Store last frame time
                frameLastTime = frameCurrentTime;


                //Let windows do its **** (im hoping my keypresses are done here, so can ensure that after pause start at the beginning
                Application.DoEvents();
            }
            while (running);
            frameTimer.Stop();
        }

        //==============================================================
        //Do the sounds
        private void SoundManger()
        {

        }
        
        
        
        
        //==============================================================

        //Update Gun Energies
        private void UpdateEnergies()
        {
            //GUN ENERGY
            //MUST OPTIMIZE THIS SQRT/3RDROOT ****!!
            if (boolJustChangedMaxGunEnergy)
            {
                boolJustChangedMaxGunEnergy = false;
                //MaxLinearEnergy = Math.Sqrt(MaxRealEnergy);
                MaxLinearEnergy = Math.Pow(MaxRealEnergy, 1 / 3d);

            }

            //LinearGunEnergy = Math.Sqrt(RealGunEnergy);
            LinearGunEnergy = Math.Pow(RealGunEnergy, 1 / 3d);

            if (!FIRE)
            {
                //Recharge if not firing
                if (PlayerALIVE)
                {
                    LinearGunEnergy += frameTIME * (MaxLinearEnergy / (1.0 * RechargeTime));
                }
                else LinearGunEnergy = 0; //if dead no energy in anything

                if (LinearGunEnergy > MaxLinearEnergy) LinearGunEnergy = MaxLinearEnergy;
                //RealGunEnergy = LinearGunEnergy * LinearGunEnergy;
            }

            RealGunEnergy = LinearGunEnergy * LinearGunEnergy * LinearGunEnergy;
            //Check if need to say something
            if (((((1.0 * RealGunEnergy) / (1.0 * MaxRealEnergy)) < 0.2) && PlayerALIVE) && (!FlashingTextDisplay.boolIsLowWeapon))
            {
                if ((numScreenMessages < MaxNumFlashingScreenMessages))
                {
                    ScreenMessages[numScreenMessages] = new FlashingTextDisplay(LowWeaponx, LowWeapony, "LOW POWER", speedLowWeapon, timeLowWeapon
                        , ref fontLowWeapon, ref brushLowWeapon, true, 4);
                    numScreenMessages++;
                    FlashingTextDisplay.boolIsLowWeapon = true;
                }
            }


            //Just before we update energies lets make sure that we are not dead
            if ((PlayerHealth <= 0) && (!GAME_Over))
            {
                PlayerALIVE = false;
                PlayerXSpeed = 0; //Stop it so doesnt look silly
                //Set sheild to nothing 
                PlayerShield = 0;
                //End the Game!
                GAME_Over = true;
                boolJustGameOver = true;
            }



            //HEALTH ENERGY
            //LinearGunEnergy = Math.Sqrt(RealGunEnergy);
            LinearHealth = Math.Pow(PlayerHealth, 1 / 3d);

            //Recharge
            if (PlayerALIVE) LinearHealth += frameTIME * (MaxLinearHealth / (1.0 * PlayerHealthRechargeTime));

            if (LinearHealth > MaxLinearHealth) LinearHealth = MaxLinearHealth;
            //RealGunEnergy = LinearGunEnergy * LinearGunEnergy;


            //SHIELD ENERGY
            //LinearGunEnergy = Math.Sqrt(RealGunEnergy);
            LinearShield = Math.Pow(PlayerShield, 1 / 3d);

            //Recharge
            if (PlayerALIVE) LinearShield += frameTIME * (MaxLinearShield / (1.0 * PlayerShieldRechargeTime));

            if (LinearShield > MaxLinearShield) LinearShield = MaxLinearShield;
            //RealGunEnergy = LinearGunEnergy * LinearGunEnergy;


            if (!PlayerALIVE)
            {
                //if dead we need animate the explosion frames
                if (playerExplosionFrameTimer > playerMillisecsBetweenExplosionFrames)
                {
                    //Silly place really, but if on frame 0 of explosion, let's shoot out the particles
                    if (playerExplosionFrame == 1)
                    {
                        for (int i = 0; i < numParticlesWhenDie; i++)
                        {
                            if (numParticles < MaxNumParticles)
                            {
                                particles[numParticles] = new Particle(PlayerX, PlayerY, ref SinTable, ref CosTable, 0.0, 0.0);
                                numParticles++;
                            }
                        }

                    }

                    playerExplosionFrameTimer = 0;
                    playerExplosionFrame++;

                    if (playerExplosionFrame > numPlayerExplosionFrames) playerExplosionFrame = 15; //END
                }
            }


            PlayerHealth = LinearHealth * LinearHealth * LinearHealth;

            if (((1.0 * PlayerHealth) / (1.0 * PlayerMaxHealth)) < 0.25)
            {
                cHealth = true;
            }
            else
                cHealth = false;

            PlayerShield = LinearShield * LinearShield * LinearShield;

            if (((1.0 * PlayerShield) / (1.0 * PlayerMaxShield)) < 0.10)
            {
                cShield = true;
            }
            else
                cShield = false;

            //Check if we need low shield/energy message on screen
            if (PlayerALIVE)
            {
                if (!FlashingTextDisplay.boolIsLowHealthOrShield)
                {
                    if (cHealth)
                    {

                        if ((numScreenMessages < MaxNumFlashingScreenMessages))
                        {
                            ScreenMessages[numScreenMessages] = new FlashingTextDisplay(LowShieldsAndHullx, LowShieldsAndHully, "HULL CRITICAL"
                                        , speedLowShieldsAndHull, timeLowShieldsAndHull, ref fontLowShieldsAndHull, ref brushLowShieldsAndHull, true, 2);
                            numScreenMessages++;
                            FlashingTextDisplay.boolIsLowHealthOrShield = true;
                        }
                    }
                    else
                    {

                        if (cShield)
                        {
                            if ((numScreenMessages < MaxNumFlashingScreenMessages))
                            {
                                ScreenMessages[numScreenMessages] = new FlashingTextDisplay(LowShieldsAndHullx, LowShieldsAndHully, "SHIELD CRITICAL"
                                            , speedLowShieldsAndHull, timeLowShieldsAndHull, ref fontLowShieldsAndHull, ref brushLowShieldsAndHull, true, 2);
                                numScreenMessages++;
                                FlashingTextDisplay.boolIsLowHealthOrShield = true;
                            }

                        }

                    }
                }
            }

        }

        //==============================================================
        private void RunMainMenu()
        {
            //CHECK AND SET UP THE HIGH SCORE TABLE!
            if (boolJustGotToMenu)
            {
                boolJustGotToMenu = false; //dont want to do this every frame lol!!

                //Check for the HighScore Table
                if (!Highscoretable.DoesTableExists(ref HighScoreFileName))
                {
                    //Create Table
                    Highscoretable.WriteNewBlankTable(ref HighScoreFileName, ref NumberOfHighScoresInTable);
                    Console.WriteLine("No table found - new high score table created");
                    Highscoretable.ReadHighScoreTableToArrays(ref HighScoreNames, ref HighScoreScores, ref ValidationCodes
                                                                    , ref NumberOfHighScoresInTable, ref HighScoreFileName);
                }
                else
                {
                    //Load table
                    Highscoretable.ReadHighScoreTableToArrays(ref HighScoreNames, ref HighScoreScores, ref ValidationCodes
                                                                    , ref NumberOfHighScoresInTable, ref HighScoreFileName);

                    //Validate the table
                    if (!Highscoretable.ValidateTable(ref HighScoreNames, ref HighScoreScores, ref ValidationCodes, ref NumberOfHighScoresInTable))
                    {
                        //Re-write high score table if someones been a fiddling
                        Highscoretable.WriteNewBlankTable(ref HighScoreFileName, ref NumberOfHighScoresInTable);
                        Console.WriteLine("High Score Table to be re-written - INVALID HIGHSCORE TABLE FOUND");
                        //Read this back in
                        Highscoretable.ReadHighScoreTableToArrays(ref HighScoreNames, ref HighScoreScores, ref ValidationCodes
                                                                    , ref NumberOfHighScoresInTable, ref HighScoreFileName);
                    }
                    else
                    {
                        Console.WriteLine("High Score Table Loaded");
                    }
                }
                //Now high table information is stored in the arrays (Names, Scores, Val codes etc)
            }



            //Stuff to do each frame

            //Get the dust all sorted
            ProcessDustBitsForMenus();

            //Now we must do stuff depending on our Menu
            switch (numCurrentMenu)
            {
                case menuMAIN:
                    //Now make sure that we dont need to do the options comming in animation
                    if (boolMainMenuNeedsOptionsAnimation)
                    {
                        //Bring in the options in white
                        switch (menuItemMoveComplete)
                        {
                            case 0: //START
                                //None are finished
                                if (StartX < (GAMEWIDTH / 2))
                                {
                                    //Move him in!
                                    StartX += menuItemMoveSpeed * timeamount;
                                    if (StartX >= (GAMEWIDTH / 2))
                                    {
                                        menuItemShakeCount = 0;
                                        StartX = GAMEWIDTH / 2;

                                        //Get ready for judder
                                        MenuJudderMovement = 0;
                                    }
                                }
                                else
                                {
                                    menuItemShakeCount += timeamount;

                                    do
                                    {
                                        intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep);
                                        if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true;
                                    } while (!boolTemp);
                                    MenuJudderMovement += intTemp;
                                    StartX += intTemp;

                                    if (menuItemShakeCount > menuItemShakeTime)
                                    {
                                        //Finish shake
                                        StartX = GAMEWIDTH / 2;
                                        MenuJudderMovement = 0;
                                        menuItemShakeCount = 0;
                                        menuItemMoveComplete = 1;

                                    }
                                }
                                break;

                            case 1: //HIGHSCORE
                                //None are finished
                                if (HighScoreX < (GAMEWIDTH / 2))
                                {
                                    //Move him in!
                                    HighScoreX += menuItemMoveSpeed * timeamount;
                                    if (HighScoreX >= (GAMEWIDTH / 2))
                                    {
                                        menuItemShakeCount = 0;
                                        HighScoreX = GAMEWIDTH / 2;

                                        //Get ready for judder
                                        MenuJudderMovement = 0;
                                    }
                                }
                                else
                                {
                                    menuItemShakeCount += timeamount;

                                    do
                                    {
                                        intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep);
                                        if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true;
                                    } while (!boolTemp);
                                    MenuJudderMovement += intTemp;
                                    HighScoreX += intTemp;

                                    if (menuItemShakeCount > menuItemShakeTime)
                                    {
                                        //Finish shake
                                        HighScoreX = GAMEWIDTH / 2;
                                        MenuJudderMovement = 0;
                                        menuItemShakeCount = 0;
                                        menuItemMoveComplete = 2;

                                    }
                                }
                                break;
                            case 2: //EXIT
                                //None are finished
                                if (ExitX < (GAMEWIDTH / 2))
                                {
                                    //Move him in!
                                    ExitX += menuItemMoveSpeed * timeamount;
                                    if (ExitX >= (GAMEWIDTH / 2))
                                    {
                                        menuItemShakeCount = 0;
                                        ExitX = GAMEWIDTH / 2;

                                        //Get ready for judder
                                        MenuJudderMovement = 0;
                                    }
                                }
                                else
                                {
                                    menuItemShakeCount += timeamount;

                                    do
                                    {
                                        intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep);
                                        if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true;
                                    } while (!boolTemp);
                                    MenuJudderMovement += intTemp;
                                    ExitX += intTemp;

                                    if (menuItemShakeCount > menuItemShakeTime)
                                    {
                                        //Finish shake
                                        ExitX = GAMEWIDTH / 2;
                                        MenuJudderMovement = 0;
                                        menuItemShakeCount = 0;
                                        menuItemMoveComplete = 3;

                                    }
                                }
                                break;

                            case 3:
                                boolMainMenuNeedsOptionsAnimation = false;
                                break;
                        }
                    }


                    //Check for if we are moving on to the start
                    if ((boolMovingToStart) && (boolFadeComplete))
                    {
                        numCurrentMenu = menuGAME;
                        //reuse transistion stuff
                        boolTransistionComplete = false; //just so we know if we are fading in the next scren (reused variable)
                        boolJustGotToStartScreen = true;
                    }
                    break;
                case menuGAME:

                    if (boolJustGotToStartScreen)
                    {
                        boolJustGotToStartScreen = false;
                        boolFadingToBlack = true;
                        fadeDirection = IN;
                        fadeAlphaCount = 0;
                        doublefadeAlphaCount = 0.0;
                        boolFadeComplete = false;
                        boolLeavingScreen = false;
                    }


                    if ((fadeDirection == OUT) && (boolFadeComplete) && (boolLeavingScreen))
                    {
                        //Move onto the game
                        //Sart Game
                        GAME_JustStarted = true;
                        PROGRAM_State = PROGRAM_STATE.GAME;
                        //Stop Sound
                        HP.Stop();
                    }
                    //The below must be checked after the above to stop a loop!
                    if ((!boolJustGotToStartScreen) && (boolFadeComplete) && (boolLeavingScreen))
                    {
                        //So once key has been pressed, but only after fade in complete, set up fade out
                        fadeDirection = OUT;
                        fadeAlphaCount = 0;
                        doublefadeAlphaCount = 0.0;
                        boolFadeComplete = false;
                    }


                    break;
                case menuHIGHSCORES:
                    if ((!boolTransistionComplete) && (!boolLeavingScreen))
                    {
                        //Still removing the main menu letters
                        StartX -= menuItemMoveSpeed * timeamount;
                        HighScoreX -= menuItemMoveSpeed * timeamount;
                        ExitX -= menuItemMoveSpeed * timeamount;

                        if ((StartX < -500) && (HighScoreX < -500) && (ExitX < -300))
                        {
                            boolTransistionComplete = true;
                        }

                    }

                    if ((boolTransistionComplete) && (!boolTableInComplete))
                    {
                        HighScoreTableX += HighScoreTableSpeed * timeamount;
                        if (HighScoreTableX > GAMEWIDTH / 2)
                        {
                            HighScoreTableX = GAMEWIDTH / 2;
                            boolTableInComplete = true;
                        }
                    }

                    if (boolLeavingScreen)
                    {
                        HighScoreTableX -= HighScoreTableSpeed * timeamount;

                        if (HighScoreTableX < -500)
                        {
                            numCurrentMenu = menuMAIN; //Back to main menu
                            boolMainMenuNeedsOptionsAnimation = true; //This ensure when we go back our options come back in
                            //Need to start with the top option on menu so set
                            menuItemMoveComplete = 0;
                        }
                    }

                    break;
                case menuEXIT:
                    break;
            }



        }

        //==============================================================
        private void RunTitleScreen()
        {

            Cursor.Hide();

            //Update our time count
            timer += frameCurrentTime - frameLastTime; //timer is the timing i have been using for these screens

            switch (screen)
            {
                case -1:
                    if (timer > initialpause)
                    {
                        timer = 0;
                        screen++;
                    }
                    break;

                    //Stop Song if game was playing
                    GP.Stop();

                case 0:
                    //Here is the Ape doing its thing
                    if ((!ApeWobbleState) && (!ApeWobbleFinish))
                    {
                        ApeY = ApeY + (ApeYSpeed * timeamount);
                        if (ApeY >= ApeYStop)
                        {
                            ApeY = ApeYStop;
                            ApeWobbleState = true;
                            boolTemp = false;
                            ApeJudderMovement = 0;
                            ApeWobbleCount = 0;
                            boolFadingToBlack = false;
                        }
                    }

                    if ((ApeWobbleState) && (!ApeWobbleFinish))
                    {
                        ApeWobbleCount += timeamount;

                        do
                        {
                            intTemp = rnd.Next(2 * maxApeJudderStep + 1) - (maxApeJudderStep);
                            if (((ApeJudderMovement + intTemp) <= maxApeJudderMovement) && ((ApeJudderMovement + intTemp) >= -maxApeJudderMovement)) boolTemp = true;
                        } while (!boolTemp);
                        ApeJudderMovement += intTemp;
                        ApeY += intTemp;

                        if (ApeWobbleCount > ApeWobbleTime)
                        {
                            ApeY = ApeYStop;
                            ApeWobbleFinish = true;
                            boolTemp = false; //reseting as is used somewhere else in code
                            ApeWaitCount = 0;
                        }

                    }

                    //Fading out
                    if ((!boolFadingToBlack) && (ApeWobbleFinish))
                    {
                        ApeWaitCount += timeamount;

                        if (ApeWaitCount > middlepause)
                        {
                            fadeDirection = OUT;
                            doublefadeAlphaCount = 0.0;
                            fadeAlphaCount = 0;
                            boolFadingToBlack = true;
                            boolFadeComplete = false;
                        }
                    }

                    if (timer > lengthApePic)
                    {
                        timer = 0;
                        screen++;
                    }
                    break;
                case 1:

                    if (stagejuststarted)
                    {
                        //reset fade
                        boolFadingToBlack = false;
                        boolFadeComplete = false;
                        stagejuststarted = false;

                        //Start Happy
                        HP.PlayLooping();
                    }

                    if (!boolFadingToBlack)
                    {
                        fadeDirection = IN;
                        doublefadeAlphaCount = 0.0;
                        fadeAlphaCount = 0;
                        boolFadingToBlack = true;
                        boolFadeComplete = false;
                    }
                    else
                    {
                        if (boolFadeComplete)
                        {
                            middlepausecount += timeamount;
                            if (middlepausecount > middlepause)
                            {
                                if (fadeDirection == OUT) fadeInandOut = true;
                                else
                                {
                                    doublefadeAlphaCount = 0.0;
                                    fadeAlphaCount = 0;
                                    fadeDirection = OUT;
                                    boolFadingToBlack = true;
                                    boolFadeComplete = false;
                                }
                            }
                        }
                    }


                    if ((timer > lengthApe) && (fadeInandOut))
                    {
                        fadeInandOut = false;
                        timer = 0;
                        middlepausecount = 0;
                        screen++;
                        stagejuststarted = true;
                    }
                    break;
                case 2:

                    if (stagejuststarted)
                    {
                        //reset fade
                        boolFadingToBlack = false;
                        boolFadeComplete = false;
                        stagejuststarted = false;
                    }

                    if (!boolFadingToBlack)
                    {
                        fadeDirection = IN;
                        doublefadeAlphaCount = 0.0;
                        fadeAlphaCount = 0;
                        boolFadingToBlack = true;
                        boolFadeComplete = false;
                    }
                    else
                    {
                        if (boolFadeComplete)
                        {
                            middlepausecount += timeamount;
                            if (middlepausecount > middlepausecreatedby)
                            {
                                if (fadeDirection == OUT)
                                {
                                    fadeInandOut = true;
                                }
                                else
                                {

                                    doublefadeAlphaCount = 0.0;
                                    fadeAlphaCount = 0;
                                    fadeDirection = OUT;
                                    boolFadeComplete = false;
                                }

                            }
                        }
                    }


                    if ((timer > lengthCreated) && (fadeInandOut))
                    {
                        stagejuststarted = true;
                        timer = 0;
                        middlepausecount = 0;
                        screen++;
                    }
                    break;
                case 3: //TITLE SCREEN OF SUIT SHOOT
                    if (stagejuststarted)
                    {
                        //reset fade
                        boolFadingToBlack = false; //Not Needed

                        stagejuststarted = false;

                        boolFadingToBlack = true;
                        doublefadeAlphaCount = 0.0;
                        fadeAlphaCount = 0;
                        fadeDirection = IN;
                        boolFadeComplete = false;

                        //Reset Spade Move ****
                        bigspadeSpeed = 0;
                        bigspadeY = GAMEHEIGHT - (bmpLargeShip.Height/2)-150;
                        BigSpadeWaitCount = 0;
                        BigSpadeGone = false;
                        BigSpadeMove = false;

                        //Reset the Menu Option bits
                        menuItemMoveComplete = 0; //None complete

                        menuItemShakeCount = 0;

                        menuStartY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - menItemSpacing;
                        menuHighScoreY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2);
                        menuExitY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) + menItemSpacing;
                        StartX = -200;
                        HighScoreX = -200;
                        ExitX = -200;

                        MenuJudderMovement = 0;
                        boolMenuItemsComplete = false;

                        //Border stuff
                        menuBorderY = GAMEHEIGHT + BOTTOMBARHEIGHT + 200;
                        boolBorderDone = false;
                    }

                    //Check to see if initial fade in is complete
                    if ((!boolInitialTitleFadeInComplete) && (boolFadeComplete))
                    {
                        boolInitialTitleFadeInComplete = true;
                        //reset fade
                        boolFadingToBlack = false;
                        boolFadeComplete = false;

                        boolDoingStars = true; //Are we doing stars in the background?

                        //Reset the stars array
                        numDustBits = 0;
                        for (int k = 0; k < MAXnumberOfDustBits; k++) dustBits[k] = null;

                        BigSpadeWaitCount = 0;
                    }


                    if (boolDoingStars)
                    {

                        ProcessDustBitsForMenus();

                    }//End of bool doing stars


                    //Update Big Spade Movement
                    if (boolDoingStars) //Just using this as a test as these start after fade which is when i wanna start
                    {
                        BigSpadeWaitCount += timeamount;
                        if (BigSpadeWaitCount > BigSpadeWait) BigSpadeMove = true; //Get moving!
                    }

                    //Update movement
                    if (BigSpadeMove)
                    {
                        bigspadeSpeed += bigspadeAcc;
                        //Addd the negative as we going upwards
                        bigspadeY -= bigspadeSpeed;

                        if (bigspadeY < -GAMEHEIGHT)
                        {
                            BigSpadeGone = true;
                            BigSpadeMove = false;
                        }
                    }

                    if ((BigSpadeGone) && (!boolBorderDone))
                    {
                        menuBorderY -= menuBorderSpeed;

                        if (menuBorderY <= 0)
                        {
                            menuBorderY = 0;
                            boolBorderDone = true;
                        }

                    }

                    if ((boolBorderDone) && (!boolMenuItemsComplete))
                    {
                        //Bring in the options in white
                        switch (menuItemMoveComplete)
                        {
                            case 0: //START
                                //None are finished
                                if (StartX < (GAMEWIDTH / 2))
                                {
                                    //Move him in!
                                    StartX += menuItemMoveSpeed * timeamount;
                                    if (StartX >= (GAMEWIDTH / 2))
                                    {
                                        menuItemShakeCount = 0;
                                        StartX = GAMEWIDTH / 2;

                                        //Get ready for judder
                                        MenuJudderMovement = 0;
                                    }
                                }
                                else
                                {
                                    menuItemShakeCount += timeamount;

                                    do
                                    {
                                        intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep);
                                        if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true;
                                    } while (!boolTemp);
                                    MenuJudderMovement += intTemp;
                                    StartX += intTemp;

                                    if (menuItemShakeCount > menuItemShakeTime)
                                    {
                                        //Finish shake
                                        StartX = GAMEWIDTH / 2;
                                        MenuJudderMovement = 0;
                                        menuItemShakeCount = 0;
                                        menuItemMoveComplete = 1;

                                    }
                                }
                                break;

                            case 1: //HIGHSCORE
                                //None are finished
                                if (HighScoreX < (GAMEWIDTH / 2))
                                {
                                    //Move him in!
                                    HighScoreX += menuItemMoveSpeed * timeamount;
                                    if (HighScoreX >= (GAMEWIDTH / 2))
                                    {
                                        menuItemShakeCount = 0;
                                        HighScoreX = GAMEWIDTH / 2;

                                        //Get ready for judder
                                        MenuJudderMovement = 0;
                                    }
                                }
                                else
                                {
                                    menuItemShakeCount += timeamount;

                                    do
                                    {
                                        intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep);
                                        if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true;
                                    } while (!boolTemp);
                                    MenuJudderMovement += intTemp;
                                    HighScoreX += intTemp;

                                    if (menuItemShakeCount > menuItemShakeTime)
                                    {
                                        //Finish shake
                                        HighScoreX = GAMEWIDTH / 2;
                                        MenuJudderMovement = 0;
                                        menuItemShakeCount = 0;
                                        menuItemMoveComplete = 2;

                                    }
                                }
                                break;

                            case 2: //EXIT
                                //None are finished
                                if (ExitX < (GAMEWIDTH / 2))
                                {
                                    //Move him in!
                                    ExitX += menuItemMoveSpeed * timeamount;
                                    if (ExitX >= (GAMEWIDTH / 2))
                                    {
                                        menuItemShakeCount = 0;
                                        ExitX = GAMEWIDTH / 2;

                                        //Get ready for judder
                                        MenuJudderMovement = 0;
                                    }
                                }
                                else
                                {
                                    menuItemShakeCount += timeamount;

                                    do
                                    {
                                        intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep);
                                        if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true;
                                    } while (!boolTemp);
                                    MenuJudderMovement += intTemp;
                                    ExitX += intTemp;

                                    if (menuItemShakeCount > menuItemShakeTime)
                                    {
                                        //Finish shake
                                        ExitX = GAMEWIDTH / 2;
                                        MenuJudderMovement = 0;
                                        menuItemShakeCount = 0;
                                        menuItemMoveComplete = 3;

                                    }
                                }
                                break;

                            case 3:
                                boolMenuItemsComplete = true;
                                break;
                        }
                    }


                    if ((timer > lengthTitle))
                    {
                        timer = 0;
                        finishtitle = true;
                    }
                    break;
            }
        }





        //==============================================================
        private void UpdateGame()
        {

            //Add Exhaust Trail stuff
            if (PlayerALIVE)
            {
                //Move ship forward depending on speed
                PlayerY = PlayerYInitial - (maxDistanceMoveForward * (PlayerYSpeed / MaxYSpeed));

                intTemp4 = (int)(8*(PlayerYSpeed / MaxYSpeed)) + 2;

                //Let's add some exhaust
                if (numExParticles < MaxNumExParticles - intTemp4)
                {

                    for (int k = 0; k < intTemp4; k++)
                    {
                        intTemp = rnd.Next(2);
                        if (intTemp == 0) intTemp2 = +1;
                        else intTemp2 = -1;
                        intTemp3 = rnd.Next(exhaustwidth+1);
                        exParticles[numExParticles] = new ExhaustParticle((int)(PlayerX), PlayerY, intTemp2, intTemp3, PlayerYSpeed, ShipRestSpeed, THRUST, exhaustwidth);
                        numExParticles++;
                    }
                }
            }
        

            //If we are hit and is past time then stop hit
            if (boolShipHit)
            {
                //DO some juddering!
                JudderShip();

                if (ShipHitCount > ShipHitDuration)
                {
                    boolShipHit = false;
                }
            }


            //Let bullet timer count tick up
            bulletTImeCount += frameTIME;

            //Make Enemies call their Update Methods (AI)
            for (int i = 0; i < numEnemies; i++)
            {
                tempBullet.XSpeed = 0; //0 will be the check
                EnemySuits[i].CalculateAI(ref PlayerX, ref PlayerY, ref PlayerXSpeed, ref frameTIME, ref timeBetweenExplosionFrames,
                    ref ENEMIESMOVEAFTERHIT, ref PlayerYSpeed, ref tempBullet, ref enemyBulletSpeed, ref PlayerALIVE);

                if (tempBullet.XSpeed != 0)
                {

                    if (numEBullets < MAXnumberOfEbullets) //as long as not too many already!
                    {
                        //We can add a bullet!
                        EnemyBullets[numEBullets] = new Bullet(tempBullet.XPosition, tempBullet.YPosition, tempBullet.XSpeed, tempBullet.YSpeed, RED);
                        numEBullets++;
                    }
                }
            }
            //Make Bullets Move
            for (int i = 0; i < numPBullets; i++)
            {
                PlayerBullets[i].YPosition += ((PlayerBullets[i].YSpeed * frameTIME) + (PlayerYSpeed * frameTIME)); //Adjusted for Fake Player Y Speed (Add because bullet speed is -)
                if (PlayerBullets[i].YPosition < -20) PlayerBullets[i].Alive = false;//If off screen
            }
            for (int i = 0; i < numEBullets; i++)
            {
                EnemyBullets[i].YPosition += ((EnemyBullets[i].YSpeed * frameTIME) + (PlayerYSpeed * frameTIME)); //Adjusted for Fake Player Y Speed (Add because bullet speed is -)
                if (EnemyBullets[i].YPosition > (GAMEHEIGHT + 50)) EnemyBullets[i].Alive = false;//If off screen
                EnemyBullets[i].XPosition += ((EnemyBullets[i].XSpeed * frameTIME)); //Adjusted for Fake Player Y Speed (Add because bullet speed is -)
                if ((EnemyBullets[i].XPosition < (-50)) || (EnemyBullets[i].XPosition > (GAMEWIDTH + 50))) EnemyBullets[i].Alive = false;//If off screen
            }

            //Make Dust Move
            for (int k = 0; k < numDustBits; k++)
            {
                dustBits[k].YPosition += ((dustBits[k].YSpeed * frameTIME) + (PlayerYSpeed * DustSpeedScaler * frameTIME));
                if (dustBits[k].YPosition > GAMEHEIGHT + 100) dustBits[k].Alive = false;//If off screen
            }

            //Make PowerUps Move
            for (int k = 0; k < GAME_numPowerups; k++)
            {
                GAME_PowerUps[k].YPos += ((GAME_PowerUps[k].YSpeed * frameTIME) + (PlayerYSpeed * DustSpeedScaler * frameTIME));
                if (GAME_PowerUps[k].YPos > GAMEHEIGHT + 100) GAME_PowerUps[k].Alive = false;//If off screen
            }


            //Update the Game Status (Stages etc)
            UpdateGameStage();
            //Run Enemy Number, Creation and Placement Method, and Deadness
            UpdateArrays();
        }
        //==============================================================


        private void UpdateGameStage()
        {
            //This simply checks the current stage and distance (was timings) and adds one to the stage
            //eventually will controll when the game ends etc

            if (GAME_CurrentDistance > stage_Distance_Values[GAME_CurrentStage])
            {

                //If on last level
                if (GAME_CurrentStage == GAME_NumberOfStages - 1)
                {
                    //Need to ensure have reached max game time as will have longer on last level if boost
                    if ((GAME_CurrentTime >= GAME_TotalTime) && (!GAME_Over))
                    {
                        //Have reached the end of the game
                        GAME_Over = true;
                        if (!boolCheckedTime)
                        {
                            //Ensure guages reset!
                            PlayerHealth = 0;
                            PlayerShield = 0;
                            PlayerALIVE = false;

                            boolJustGameOver = true;
                            boolCheckedTime = true;
                        }
                        //GAME_End = true;
                    }
                }
                else//For all other stages
                {
                    if (((1.0 * TotalEnemiesKilledThisRound) / (1.0 * TotalEnemiesDeployedThisRound)) > GAME_CurrentStageProperties.percentageNeedForPowerUp)
                    {
                        if (GAME_numPowerups < MaxNumPowerUps)
                        {
                            GAME_PowerUps[GAME_numPowerups] = new PowerUp(rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -PowerUpYSpeed, PowerUp.PowerUpType.SUPERWEAPON, 100);
                            GAME_numPowerups++;
                        }
                    }
                    GAME_CurrentStage++;
                    boolJustStageChange = true;

                    //Reset the Killing Counters
                    TotalEnemiesDeployedThisRound = 0;
                    TotalEnemiesKilledThisRound = 0;

                    //Set up pause when changing levels
                    boolCurrentlyBetweenStages = true;
                    GAME_CurrentPauseBetweenStages = 0;

                    //Now if we hit the first level, then we let it know we have hit for the first time
                    if (GAME_CurrentStage == GAME_NumberOfStages - 1)
                    {
                        //Just hit end stage!!
                        //Ensure diamonds is last stage for this too work!
                        boolIsFirstRowOfFinalRow = true;

                        //as is final stage then destroy all current enemies (Stops **** up in rows when correcting for ship speed, trust me!)

                        for (int i = 0; i < numEnemies; i++)
                        {
                            EnemySuits[i].JUSTDIE = true;
                            EnemySuits[i].ISALIVE = false;
                        }

                    }

                    //Ensure all properties are updated etc
                    GAME_CurrentFormationEnum = (GAME_Stage)GAME_CurrentStage;

                    //UPdate Properties
                    UpdateGameStageProperties(ref GAME_CurrentStageProperties);

                    //Check for changes in gun and weapon and display message
                    bool Gun = false;
                    bool Power = false;

                    if (stageGunSelection[0, GAME_CurrentStage] > stageGunSelection[0, GAME_CurrentStage - 1]) Gun = true;
                    if (stageGunSelection[1, GAME_CurrentStage] > stageGunSelection[1, GAME_CurrentStage - 1]) Power = true;


                    if ((Gun || Power) && (PlayerALIVE))
                    {
                        if ((numScreenMessages < MaxNumFlashingScreenMessages))
                        {
                            ScreenMessages[numScreenMessages] = new FlashingTextDisplay(WeaponUpgradex, WeaponUpgradey, "WEAPON UPGRADED!"
                                        , speedWeaponUpgrade, timeWeaponUpgrade, ref fontWeaponUpgrade, ref brushWeaponUpgrade, true, 0);
                            numScreenMessages++;
                        }
                    }

                    //Could add the below to account for seperate messages on gun and power, but we increase linearly so just one message will do
                    /*

                    
                    if (Gun && Power)
                    {

                    }
                    else
                    {
                        if (Gun)
                        {

                        }

                        if (Power)
                        {

                        }
                    }
                     */

                    //Ensure bullet and power levels are set correctly
                    playerGunType = (GunType)stageGunSelection[0, GAME_CurrentStage];
                    playerPowerLevel = stageGunSelection[1, GAME_CurrentStage];

                    Console.WriteLine("Stage (ZeroBased) " + GAME_CurrentStage.ToString() + " Entered. GunType: " + playerGunType.ToString() + " , PowerLevel: " + playerPowerLevel.ToString());




                }
            }
        }

        private void JudderShip()
        {
            boolTemp = false;

            do
            {
                intTemp = rnd.Next(2 * maxJudderStep + 1) - (maxJudderStep);
                if (((shipJudderMovement + intTemp) <= maxJudderMovement) && ((shipJudderMovement + intTemp) >= -maxJudderMovement)) boolTemp = true;
            } while (!boolTemp);
            shipJudderMovement += intTemp;
            PlayerX += intTemp;
        }

        private void ProcessDustBitsForMenus()
        {

            //Update star arrays as well as draw the stars as well as do all the star ****

            //Dust
            //=====================
            //Check if Dead
            for (int k = 0; k < numDustBits; k++)
            {
                if (!dustBits[k].Alive)
                {
                    //If dead remove
                    dustBits[k] = null;
                    numDustBits--;
                }
            }
            //Reshuffle array
            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (int j = 0; j < numDustBits; j++)
            {
                boolTemp = false;
                do
                {
                    if (dustBits[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (dustBits[j + intTemp] != null)
                            {
                                //Copy and make null
                                dustBits[j] = dustBits[j + intTemp];
                                dustBits[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);
            }


            //Make Dust Move
            for (int k = 0; k < numDustBits; k++)
            {
                dustBits[k].YPosition += ((dustBits[k].YSpeed * ((1.0 * timeamount) / 1000.0)));
                if (dustBits[k].YPosition > (GAMEHEIGHT + BOTTOMBARHEIGHT + FORMHEIGHTADJUSTMENT)) dustBits[k].Alive = false;//If off screen
            }



            //ADDING A DUST BIT
            if (numDustBits < MAXnumberOfDustBits)
            {
                //Do random double to see if in range to do a dust bit
                if (rnd.NextDouble() <= (dustBitDensity))
                {
                    //Add Dust Bit
                    dustBits[numDustBits] = new DustBit(rnd.Next(0, GAMEWIDTH), -50, 0, (double)rnd.Next(MinDustSpeed, MaxDustSpeed));
                    numDustBits++;
                }
            }
        }

        private void CollisionDetection()
        {
            //Work out the collisions between the bullets and the shapes
            int b;
            int s;

            //For the four expressions (makes it easier to write)
            bool A;
            bool B;
            bool C;
            bool D;


            for (b = 0; b < numPBullets; b++)
            {
                //NOTE FOR THESE CALCULATIONS YOU MUST CHECK THE SMALLER OBJECT ON THE LEFT (ie PLAYERBULLETS ARE BELOW ON LEFT)
                //draw boxes to reprove if you forget why! (IN A COLLISION OF BOXES THE SMALLER ONE MOST ALWAYS HAVE AN EDGE POINT INSIDE THE OTHER BOX!)
                //For each bullet
                for (s = 0; s < numEnemies; s++)
                {
                    if (EnemySuits[s].ISALIVE) //Only if suit is not already dead
                    {
                        //For each enemy
                        if (((PlayerBullets[b].XPosition - (bmpBulletBlue.Width / 2)) > (EnemySuits[s].XPosition - (EnemyWidth / 2))) &&
                            ((PlayerBullets[b].XPosition - (bmpBulletBlue.Width / 2)) < (EnemySuits[s].XPosition + (EnemyWidth / 2)))) A = true;
                        else A = false;

                        if (((PlayerBullets[b].XPosition + (bmpBulletBlue.Width / 2)) > (EnemySuits[s].XPosition - (EnemyWidth / 2))) &&
                        ((PlayerBullets[b].XPosition + (bmpBulletBlue.Width / 2)) < (EnemySuits[s].XPosition + (EnemyWidth / 2)))) B = true;
                        else B = false;

                        if (((PlayerBullets[b].YPosition - (bmpBulletBlue.Height / 2)) > (EnemySuits[s].YPosition - (EnemyHeight / 2))) &&
                           ((PlayerBullets[b].YPosition - (bmpBulletBlue.Height / 2)) < (EnemySuits[s].YPosition + (EnemyHeight / 2)))) C = true;
                        else C = false;

                        if (((PlayerBullets[b].YPosition + (bmpBulletBlue.Height / 2)) > (EnemySuits[s].YPosition - (EnemyHeight / 2))) &&
                           ((PlayerBullets[b].YPosition + (bmpBulletBlue.Height / 2)) < (EnemySuits[s].YPosition + (EnemyHeight / 2)))) D = true;
                        else D = false;

                        if ((A || B) && (C || D))
                        {
                            //We have a hit!!
                            switch (PlayerBullets[b].ColourType)
                            {
                                case BLUE:

                                    PlayerBullets[b].HitsLeft--;
                                    break;
                                case RED:
                                    PlayerBullets[b].HitsLeft--;
                                    break;
                                case YELLOW:
                                    //Do nothing as hits left = 10
                                    break;

                            }

                            //Update Score
                            switch (EnemySuits[s].SuitType)
                            {
                                case DIAMONDS:
                                    PlayerScore += DIAMONDSCORE;
                                    break;
                                case CLUBS:
                                    PlayerScore += CLUBSCORE;
                                    break;
                                case HEARTS:
                                    PlayerScore += HEARTSSCORE;
                                    break;
                                case SPADES:
                                    PlayerScore += SPADESSCORE;
                                    break;

                            }

                            if (PlayerBullets[b].HitsLeft < 0)
                            {
                                PlayerBullets[b].Alive = false;
                            }

                            TotalEnemiesKilledThisRound++;//Add one to number killed

                            //Get rid of enemies
                            EnemySuits[s].ISALIVE = false;
                            EnemySuits[s].JUSTDIE = true;

                            {
                                //Add particle effects!
                                intTemp = rnd.Next(MaxNumParticlesFromEnemy - MinNumParticlesFromEnemy) + MinNumParticlesFromEnemy;

                                for (int i = 0; i < intTemp; i++)
                                {
                                    if (numParticles < MaxNumParticles)
                                    {
                                        particles[numParticles] = new Particle(EnemySuits[s].XPosition, EnemySuits[s].YPosition, ref SinTable, ref CosTable, EnemySuits[s].XSpeed , EnemySuits[s].YSpeed);
                                        numParticles++;
                                    }

                                }
                            }
                        }
                    }
                }

            }


            //Work out the collisions between the Suits and Player and the shapes and bullets
            if (PlayerALIVE) //Only do if alive
            {
                //For each ENEMY BULLET
                for (b = 0; b < numEBullets; b++)
                {
                    if (EnemyBullets[b].Alive) //Only if suit is not already dead
                    {
                        //For each enemy (CHECK FOR SMALLER BOX CORNERS INSIDE BIGGER BOX!!)
                        if (((EnemyBullets[b].XPosition - (bmpBulletBlue.Width / 2)) > (PlayerX - (ShipHitBoxWidth / 2))) &&
                            ((EnemyBullets[b].XPosition - (bmpBulletBlue.Width / 2)) < (PlayerX + (ShipHitBoxWidth / 2)))) A = true;
                        else A = false;

                        if (((EnemyBullets[b].XPosition + (bmpBulletBlue.Width / 2)) > (PlayerX - (ShipHitBoxWidth / 2))) &&
                            ((EnemyBullets[b].XPosition + (bmpBulletBlue.Width / 2)) < (PlayerX + (ShipHitBoxWidth / 2)))) B = true;
                        else B = false;

                        if (((EnemyBullets[b].YPosition - (bmpBulletBlue.Height / 2)) > (PlayerY - (ShipHitBoxHeight / 2))) &&
                            ((EnemyBullets[b].YPosition - (bmpBulletBlue.Height / 2)) < (PlayerY + (ShipHitBoxHeight / 2)))) C = true;
                        else C = false;

                        if (((EnemyBullets[b].YPosition + (bmpBulletBlue.Height / 2)) > (PlayerY - (ShipHitBoxHeight / 2))) &&
                           ((EnemyBullets[b].YPosition + (bmpBulletBlue.Height / 2)) < (PlayerY + (ShipHitBoxHeight / 2)))) D = true;
                        else D = false;

                        if ((A || B) && (C || D))
                        {
                            //Destroy bullet
                            EnemyBullets[b].Alive = false;

                            //We have hit!
                            boolShipHit = true;
                            ShipHitCount = 0;
                            shipJudderMovement = 0; //reset judder movement

                            //Cause Damage
                            if (PlayerShield >= BulletDamageToShield)
                            {
                                PlayerShield -= BulletDamageToShield;
                                if (PlayerShield < 0) PlayerShield = 0;
                            }
                            else
                            {
                                PlayerHealth -= BulletDamageToHealth;
                                if (PlayerHealth < 0) PlayerHealth = 0;
                            }

                        }
                    }
                }

                //STILL ALL WRAPPED IN IF PLAYER ALIVE!

                //For each ENEMY SUIT (ENEMY SQUARES INSIDE PLAYER SQUARES!
                for (s = 0; s < numEnemies; s++)
                {
                    if (EnemySuits[s].ISALIVE) //Only if suit is not already dead
                    {
                        //For each enemy
                        if (((EnemySuits[s].XPosition - (bmpBulletBlue.Width / 2)) > (PlayerX - (ShipHitBoxWidth / 2))) &&
                             ((EnemySuits[s].XPosition - (bmpBulletBlue.Width / 2)) < (PlayerX + (ShipHitBoxWidth / 2)))) A = true;
                        else A = false;

                        if (((EnemySuits[s].XPosition + (bmpBulletBlue.Width / 2)) > (PlayerX - (ShipHitBoxWidth / 2))) &&
                            ((EnemySuits[s].XPosition + (bmpBulletBlue.Width / 2)) < (PlayerX + (ShipHitBoxWidth / 2)))) B = true;
                        else B = false;

                        if (((EnemySuits[s].YPosition - (bmpBulletBlue.Height / 2)) > (PlayerY - (ShipHitBoxHeight / 2))) &&
                            ((EnemySuits[s].YPosition - (bmpBulletBlue.Height / 2)) < (PlayerY + (ShipHitBoxHeight / 2)))) C = true;
                        else C = false;

                        if (((EnemySuits[s].YPosition + (bmpBulletBlue.Height / 2)) > (PlayerY - (ShipHitBoxHeight / 2))) &&
                           ((EnemySuits[s].YPosition + (bmpBulletBlue.Height / 2)) < (PlayerY + (ShipHitBoxHeight / 2)))) D = true;
                        else D = false;

                        if ((A || B) && (C || D))
                        {
                            //Get rid of enemies
                            EnemySuits[s].ISALIVE = false;
                            EnemySuits[s].JUSTDIE = true;
                            
                            //Add particle effects!
                            intTemp = rnd.Next(MaxNumParticlesFromEnemy - MinNumParticlesFromEnemy) + MinNumParticlesFromEnemy;

                            Console.Write(intTemp);
                            for (int i = 0; i < intTemp; i++)
                            {
                                if (numParticles < MaxNumParticles)
                                {
                                    particles[numParticles] = new Particle(EnemySuits[s].XPosition, EnemySuits[s].YPosition, ref SinTable, ref CosTable, EnemySuits[b].XSpeed, EnemySuits[b].YSpeed);
                                    numParticles++;
                                }

                            }

                            //We have hit!
                            boolShipHit = true;
                            ShipHitCount = 0;
                            shipJudderMovement = 0; //reset judder movement

                            //Cause Damage
                            if (PlayerShield >= CollisionDamageToShield)
                            {
                                PlayerShield -= CollisionDamageToShield;
                                if (PlayerShield < 0) PlayerShield = 0;
                            }
                            else
                            {
                                PlayerHealth -= CollisionDamageToHealth;
                                if (PlayerHealth < 0) PlayerHealth = 0;
                            }
                        }
                    }
                }

            }
            else
            {
                //If player is dead, then if explosion frame is not 15 (final one) blow up any ***** nearby

                if (playerExplosionFrame != 15)
                {
                    //Ensure we are sufficiently into our explosion animation to ensure realistc
                    if (playerExplosionFrame > ((int)numPlayerExplosionFrames / 2))
                    {
                        //Console.WriteLine("Explosion Frame: " + playerExplosionFrame.ToString());
                        //For each ENEMY SUIT
                        for (s = 0; s < numEnemies; s++)
                        {
                            //Enemies INSIDE Player Square (remember problem with player square huge and strange results!)
                            if (EnemySuits[s].ISALIVE) //Only if suit is not already dead bmpShipExplosion1.Width
                            {
                                //For each enemy
                                if (((EnemySuits[s].XPosition - (bmpBulletBlue.Width / 2)) > (PlayerX - (bmpShipExplosion1.Width / 2))) &&
                                     ((EnemySuits[s].XPosition - (bmpBulletBlue.Width / 2)) < (PlayerX + (bmpShipExplosion1.Width / 2)))) A = true;
                                else A = false;

                                if (((EnemySuits[s].XPosition + (bmpBulletBlue.Width / 2)) > (PlayerX - (bmpShipExplosion1.Width / 2))) &&
                                    ((EnemySuits[s].XPosition + (bmpBulletBlue.Width / 2)) < (PlayerX + (bmpShipExplosion1.Width / 2)))) B = true;
                                else B = false;

                                if (((EnemySuits[s].YPosition - (bmpBulletBlue.Height / 2)) > (PlayerY - (bmpShipExplosion1.Height / 2))) &&
                                    ((EnemySuits[s].YPosition - (bmpBulletBlue.Height / 2)) < (PlayerY + (bmpShipExplosion1.Height / 2)))) C = true;
                                else C = false;

                                if (((EnemySuits[s].YPosition + (bmpBulletBlue.Height / 2)) > (PlayerY - (bmpShipExplosion1.Height / 2))) &&
                                   ((EnemySuits[s].YPosition + (bmpBulletBlue.Height / 2)) < (PlayerY + (bmpShipExplosion1.Height / 2)))) D = true;
                                else D = false;


                                if ((A || B) && (C || D))
                                {
                                    //Get rid of enemies
                                    EnemySuits[s].ISALIVE = false;
                                    EnemySuits[s].JUSTDIE = true;

                                }
                            }
                        }
                    }
                }
            }

            //CHECK FOR POWER UPS
            if (PlayerALIVE) //Only do if alive
            {
                //For each ENEMY BULLET
                for (b = 0; b < GAME_numPowerups; b++)
                {
                    if (GAME_PowerUps[b].Alive) //Only if suit is not already dead (swap shipboxwidth as the smaller one)
                    {
                        //For each enemy (CHECK FOR SMALLER BOX CORNERS INSIDE BIGGER BOX!!)
                        if (((PlayerX - (ShipHitBoxWidth / 2)) > (GAME_PowerUps[b].XPos - (bmpStar.Width / 2))) &&
                            ((PlayerX - (ShipHitBoxWidth / 2)) < (GAME_PowerUps[b].XPos + (bmpStar.Width / 2)))) A = true;
                        else A = false;

                        if (((PlayerX + (ShipHitBoxWidth / 2)) > (GAME_PowerUps[b].XPos - (bmpStar.Width / 2))) &&
                             ((PlayerX + (ShipHitBoxWidth / 2)) < (GAME_PowerUps[b].XPos + (bmpStar.Width / 2)))) B = true;
                        else B = false;

                        if (((PlayerY - (ShipHitBoxHeight / 2)) > (GAME_PowerUps[b].YPos - (bmpStar.Height / 2))) &&
                            ((PlayerY - (ShipHitBoxHeight / 2)) < (GAME_PowerUps[b].YPos + (bmpStar.Height / 2)))) C = true;
                        else C = false;

                        if (((PlayerY + (ShipHitBoxHeight / 2)) > (GAME_PowerUps[b].YPos - (bmpStar.Height / 2))) &&
                             ((PlayerY + (ShipHitBoxHeight / 2)) < (GAME_PowerUps[b].YPos + (bmpStar.Height / 2)))) D = true;
                        else D = false;

                        if ((A || B) && (C || D))
                        {
                            //Destroy bullet
                            GAME_PowerUps[b].Alive = false;

                            switch (GAME_PowerUps[b].Type)
                            {
                                case PowerUp.PowerUpType.SUPERWEAPON: //At the moment the only power up, but laying infrastructure just in case :)
                                    PlayerNumberSuperBoost++;
                                    if (PlayerNumberSuperBoost > 4)
                                    {
                                        PlayerNumberSuperBoost = 4;
                                    }
                                    else
                                    {

                                        Console.WriteLine(FlashingTextDisplay.boolIsPowerUp.ToString());
                                        //We have reached the new level so we should write the description to the screen!
                                        if ((numScreenMessages < MaxNumFlashingScreenMessages) && (!FlashingTextDisplay.boolIsPowerUp)) //Adding two messages!
                                        {
                                            FlashingTextDisplay.boolIsPowerUp = true;
                                            ScreenMessages[numScreenMessages] = new FlashingTextDisplay(PowerUpCollectedx, PowerUpCollectedy, "Super Weapon Upgrade Collected"
                                                        , speedPowerUpCollected, timePowerUpCollected, ref fontPowerUpCollected, ref brushPowerUpCollected, true, 1);
                                            numScreenMessages++;

                                        }
                                    }
                                    break;
                            }

                            //ADD CODE FOR WHAT HAPPENS WHEN HIT POWER UP!
                        }
                    }
                }
            }

        }

        //==============================================================

        private void AddDustBits()
        {
            double temp;

            if (numDustBits < MAXnumberOfDustBits)
            {
                //Do random double to see if in range to do a dust bit
                temp = rnd.NextDouble();
                if (temp <= (dustBitDensity + (((1.0 * PlayerYSpeed) / (1.0 * MaxYSpeed)) * (1 - dustBitDensity) * DustDensityWithSpeedScaler)))
                {
                    //System.Diagnostics.Debug.WriteLine((dustBitDensity  +(((1.0 *PlayerYSpeed) / (1.0 *MaxYSpeed))*(1-dustBitDensity) * DustDensityWithSpeedScaler)).ToString());
                    //Add Dust Bit
                    dustBits[numDustBits] = new DustBit(rnd.Next(0, GAMEWIDTH), -50, 0, (double)rnd.Next(MinDustSpeed, MaxDustSpeed));
                    numDustBits++;
                }
            }
        }

        private void UpdateGameStageProperties(ref StageProperties CurrentProperties)
        {
            //Update the properties

            //As in order dont need to use enums
            GAME_CurrentStageProperties = GAME_StageProperties[GAME_CurrentStage];
        }




        //CALLED FROM WITHIN UPADTE ARRAYS
        private void CalculateEnemiesToAdd()
        {
            if (boolJustStageChange)
            {
                boolJustStageChange = false;
                EnemyDeploymentTimerCounter = 0; //Reset enemy timer counter as 0 if changed stage
            }


            //We must bypass this if doing the final stage as must make it look like are all ranked up one after the other
            if (GAME_CurrentFormationEnum == GAME_Stage.DIAMONDS_IN_ROWS)
            {
                EnemyDeploymentTimerCounter = 0;

                if (boolIsFirstRowOfFinalRow) //Draw first row no matter what
                {
                    if (!(numEnemies > 0)) //Waiting till all others destroyed
                    {
                        //Console.WriteLine("HIT FIRST");
                        boolIsFirstRowOfFinalRow = false;
                        AddEnemy(DIAMONDS, 0, -50, 0,
                                     GAME_CurrentStageProperties.DIAMONDS_MinYSpeed
                                  , Formation.FULLLINE, false);
                        EnemyTrackerReference = EnemySuits[numEnemies - 1]; //Link reference to the final one made
                    }
                }
                else
                {
                    //Console.WriteLine("HIT SECOND");
                    //Once last enemy suit is down far enough add another!!
                    if (EnemyTrackerReference.YPosition > (-50 + (2.0 * GAME_CurrentStageProperties.EnemySpacing)))
                        AddEnemy(DIAMONDS, 0, -50, 0,
                                GAME_CurrentStageProperties.DIAMONDS_MinYSpeed
                             , Formation.FULLLINE, false);
                    EnemyTrackerReference = EnemySuits[numEnemies - 1]; //Link reference to the final one made
                }
            }

            //NOW THE REST OF THEM - IF TIME TO DEPLOY AGAIN - DEPLOY AGAIN!!!

            intTemp3 = (int)((1.0 * GAME_CurrentStageProperties.TimeBetweenEnemies) / ((PlayerYSpeed / ShipRestSpeed) + 1.0));
            //Scale intTemp3 between 
            //We must scale this timer so if moving faster see more enemies!
            if (EnemyDeploymentTimerCounter > intTemp3)
            {
                EnemyDeploymentTimerCounter = 0;
                //Console.WriteLine("Reseting deployment timer");

                //Dependent on Game Stage
                switch (GAME_CurrentFormationEnum) //TUNE THE EVENTS IN EACH STAGE HERE - SUCH AS ENEMY DEPLOYMENT===
                {


                    case GAME_Stage.DIAMONDS_NO_FORMATION:
                        //Add enemy (will check if enough space in method called AddEnemy()
                        //Just add normal diamond
                        //Console.WriteLine("Calling Add Enemy Method"); //ASSUMING WILL DEFINATELY BE DIAMONDS AS ALL IS IN THIS STAGE
                        AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                            (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                            + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), Formation.SINGLE, true);
                        break;



                    case GAME_Stage.DIAMONDS_FORMATION_CLUBS_SINGLE:
                        tempDouble = rnd.NextDouble();
                        //Console.WriteLine(tempDouble.ToString()+ "," +GAME_CurrentStageProperties.DIAMONDS_Prob.ToString());
                        if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob)
                        {
                            //Deploy Diamond Form

                            //Choose formation (TRIPLET, SQUARE, DIAMOND)-(2,3,6)
                            intTemp2 = rnd.Next(3);
                            switch (intTemp2)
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
                                + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), tempFormation, false);
                        }
                        else
                        {
                            //Console.WriteLine("Got Here");
                            //Deploy single club
                            AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, Formation.SINGLE, false);
                        }
                        break;



                    case GAME_Stage.DIAMONDS_AND_CLUBS_FORMATION_HEARTS_SINGLE:

                        tempDouble = rnd.NextDouble();
                        //Console.WriteLine(tempDouble.ToString()+ "," +GAME_CurrentStageProperties.DIAMONDS_Prob.ToString());
                        if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob)
                        {
                            //Deploy Diamond Formation

                            //Choose formation (TRIPLET, SQUARE, DIAMOND)-(2,3,6)
                            intTemp2 = rnd.Next(3);
                            switch (intTemp2)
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
                                + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), tempFormation, false);
                        }
                        else if (tempDouble < GAME_CurrentStageProperties.CLUBS_Prob)
                        {
                            //Deploy CLUBS Formation

                            //Choose formation (TRIPLET, SQUARE, DIAMOND, FOURLINE, CLUSTER)-(2,3,6,4,7)
                            intTemp2 = rnd.Next(5);
                            switch (intTemp2)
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

                            AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, tempFormation, false);
                        }
                        else
                        {
                            //Console.WriteLine("Got Here");
                            //Deploy single heart
                            AddEnemy(HEARTS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0
                                , ((rnd.NextDouble() * (GAME_CurrentStageProperties.HEARTS_MaxYSpeed - GAME_CurrentStageProperties.HEARTS_MinYSpeed))
                            + GAME_CurrentStageProperties.HEARTS_MinYSpeed)
                            , Formation.SINGLE, false);

                        }

                        break;


                    case GAME_Stage.DIAMONDS_SHOWER:
                        AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                           (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                           + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), Formation.SINGLE, true);
                        break;
                    case GAME_Stage.HEARTS_SINGLE:
                        //Deploy HEART Formation

                        //Choose formation (TRIPLET, SQUARE, DIAMOND, FOURLINE, CLUSTER, FULLINE, VERTICALSIX)-(2,3,6,4,7,8,9)
                        intTemp2 = rnd.Next(7);
                        switch (intTemp2)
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
                            + GAME_CurrentStageProperties.HEARTS_MinYSpeed), tempFormation, false);
                        break;



                    case GAME_Stage.DIAMONDS_FORMATION_SPADES_SINGLE:
                        tempDouble = rnd.NextDouble();
                        //Console.WriteLine(tempDouble.ToString()+ "," +GAME_CurrentStageProperties.DIAMONDS_Prob.ToString());
                        if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob)
                        {
                            //Deploy Diamond Form

                            //Choose formation (TRIPLET, SQUARE, DIAMOND, FOURLINE, CLUSTER, FULLINE, VERTICALSIX)-(2,3,6,4,7,8,9)
                            intTemp2 = rnd.Next(7);
                            switch (intTemp2)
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
                                + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), tempFormation, false);
                        }
                        else
                        {
                            //Console.WriteLine("Got Here");
                            //Deploy single spade
                            AddEnemy(SPADES, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (GAME_CurrentStageProperties.SPADES_MinYSpeed +
                                (rnd.NextDouble() * (GAME_CurrentStageProperties.SPADES_MaxYSpeed - GAME_CurrentStageProperties.SPADES_MinYSpeed))), Formation.SINGLE, false);
                        }
                        break;


                    case GAME_Stage.DIAMONDS_AND_CLUBS_SHOWER:
                        tempDouble = rnd.NextDouble();
                        //Console.WriteLine(tempDouble.ToString()+ "," +GAME_CurrentStageProperties.DIAMONDS_Prob.ToString());
                        if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob)
                        {

                            AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                               (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                               + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), Formation.SINGLE, true);
                        }
                        else
                        {

                            AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, Formation.SINGLE, false);
                        }
                        break;



                    case GAME_Stage.DIAMONDS_HEARTS_CLUBS_SHOWER:

                        tempDouble = rnd.NextDouble();
                        //Console.WriteLine(tempDouble.ToString()+ "," +GAME_CurrentStageProperties.DIAMONDS_Prob.ToString());
                        if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob)
                        {
                            AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                               (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                               + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), Formation.SINGLE, true);
                        }
                        else if (tempDouble < GAME_CurrentStageProperties.CLUBS_Prob)
                        {
                            AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, Formation.SINGLE, false);
                        }
                        else
                        {
                            //Hearts
                            AddEnemy(HEARTS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                                                      (rnd.NextDouble() * (GAME_CurrentStageProperties.HEARTS_MaxYSpeed - GAME_CurrentStageProperties.HEARTS_MinYSpeed))
                                                      + GAME_CurrentStageProperties.HEARTS_MinYSpeed), Formation.SINGLE, false);
                        }

                        break;


                    case GAME_Stage.CLUBS_SHOWER:
                        intTemp2 = rnd.Next(7);
                        switch (intTemp2)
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
                        AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, tempFormation, false);
                        break;


                    case GAME_Stage.DIAMONDS_HEARTS_CLUBS_SHOWER_AND_SPADES_SINGLE:
                        tempDouble = rnd.NextDouble();
                        //Console.WriteLine(tempDouble.ToString()+ "," +GAME_CurrentStageProperties.DIAMONDS_Prob.ToString());
                        if (tempDouble < GAME_CurrentStageProperties.DIAMONDS_Prob)
                        {
                            //Deploy Diamond Formation

                            //Choose formation (TRIPLET, SQUARE, DIAMOND)-(2,3,6)
                            intTemp2 = rnd.Next(10);
                            tempFormation = (Formation)intTemp2;

                            AddEnemy(DIAMONDS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (
                                (rnd.NextDouble() * (GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed - GAME_CurrentStageProperties.DIAMONDS_MinYSpeed))
                                + GAME_CurrentStageProperties.DIAMONDS_MinYSpeed), tempFormation, false);
                        }
                        else if (tempDouble < GAME_CurrentStageProperties.CLUBS_Prob)
                        {
                            //Deploy CLUBS Formation

                            //Choose formation ALL
                            intTemp2 = rnd.Next(10);
                            tempFormation = (Formation)intTemp2;

                            AddEnemy(CLUBS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, GAME_CurrentStageProperties.CLUBS_InitialSpeed, tempFormation, false);
                        }
                        else if (tempDouble < GAME_CurrentStageProperties.HEARTS_Prob)
                        {
                            //Choose formation (TRIPLET, SQUARE, DIAMOND)-(2,3,6)
                            intTemp2 = rnd.Next(3);
                            switch (intTemp2)
                            {
                                case 0: tempFormation = Formation.TRIPLET;
                                    break;
                                case 1: tempFormation = Formation.SQUARE;
                                    break;
                                case 2: tempFormation = Formation.DIAMOND;
                                    break;
                            }
                            //Console.WriteLine("Got Here");
                            //Deploy single heart
                            AddEnemy(HEARTS, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0
                                , ((rnd.NextDouble() * (GAME_CurrentStageProperties.HEARTS_MaxYSpeed - GAME_CurrentStageProperties.HEARTS_MinYSpeed))
                            + GAME_CurrentStageProperties.HEARTS_MinYSpeed)
                            , tempFormation, false);

                        }
                        else
                        {
                            //Spades
                            AddEnemy(SPADES, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (GAME_CurrentStageProperties.SPADES_MinYSpeed +
                                (rnd.NextDouble() * (GAME_CurrentStageProperties.SPADES_MaxYSpeed - GAME_CurrentStageProperties.SPADES_MinYSpeed))), Formation.SINGLE, false);
                        }

                        break;


                    case GAME_Stage.SPADES_SHOWER:
                        AddEnemy(SPADES, rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -50, 0, (GAME_CurrentStageProperties.SPADES_MinYSpeed +
                              (rnd.NextDouble() * (GAME_CurrentStageProperties.SPADES_MaxYSpeed - GAME_CurrentStageProperties.SPADES_MinYSpeed))), Formation.SINGLE, false);
                        break;
                    case GAME_Stage.DIAMONDS_IN_ROWS: //WILL NEVER GET HERE, THIS IS CAUGHT ABOVE
                        AddEnemy(DIAMONDS, 0, -50, 0,
                              GAME_CurrentStageProperties.DIAMONDS_MinYSpeed
                           , Formation.FULLLINE, false);
                        break;
                }
            }
            /*
             if(numEnemies < GAME_CurrentStageProperties.MaxNumberOfEnemies) //is a double check as is in AddEnemy, but **** it, why not
             {
                 //Use int temp to get suit number 
                 intTemp = rnd.Next(0, 4);
                 intTemp2 = rnd.Next(0, (int)Formation.VERTICALSIXELINE);
                 intTemp = 3;
                 intTemp2 = 0;
                 //AddEnemy(intTemp, rnd.Next(EnemeySpawnEdges, GAMEWIDTH-EnemeySpawnEdges), -50, 0, (rnd.NextDouble() * 200) + 20, Formation.DIAMOND );
                 AddEnemy(intTemp, rnd.Next(EnemeySpawnEdges, GAMEWIDTH-EnemeySpawnEdges), -50, 0, (rnd.NextDouble() * 200) + 20, (Formation)intTemp2);
             }
        
             * */

        }

        //Wraps up add an enemy class so can remove changing the attributes in the overload
        private void AddEnemy(int suit, double x, double y, double xspeed, double yspeed, Formation numFormation, bool boolRandomYSpeed)
        {
            //Console.WriteLine(numFormation.ToString());
            switch (numFormation)
            {
                case Formation.SINGLE:
                    //Console.WriteLine("Got here  SINGLE {0}, {1}", numEnemies.ToString(), GAME_CurrentStageProperties.MaxNumberOfEnemies.ToString());
                    if (numEnemies < GAME_CurrentStageProperties.MaxNumberOfEnemies) //Automatic Check to ensure we have room for more enemies
                    {
                        TotalEnemiesDeployedThisRound++; //Add to number deployed

                        switch (suit)
                        {
                            case SPADES:
                                EnemySuits[numEnemies] = new NastySuit(suit, x, y, xspeed, yspeed
                                    , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                break;
                            case HEARTS:
                                EnemySuits[numEnemies] = new NastySuit(suit, x, y, xspeed, yspeed
                                    , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                break;
                            case CLUBS:
                                EnemySuits[numEnemies] = new NastySuit(suit, x, y, xspeed, yspeed
                                     , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                break;
                            case DIAMONDS:
                                //Console.WriteLine("Got here ADD ENEMY SUIT");
                                EnemySuits[numEnemies] = new NastySuit(suit, x, y, xspeed, yspeed
                                   , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                break;
                        }

                        numEnemies++;
                    }
                    break;

                case Formation.PAIR:
                    if (numEnemies < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 1)) //Automatic Check to ensure we have room for more enemies
                    {
                        //Make sure x is on screen
                        if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing);


                        for (int i = 0; i < 2; i++)
                        {
                            if (numEnemies < GAME_CurrentStageProperties.MaxNumberOfEnemies) //Automatic Check to ensure we have room for more enemies
                            {
                                TotalEnemiesDeployedThisRound++; //Add to number deployed

                                switch (suit)
                                {
                                    case SPADES:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                            , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                        , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                        , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                        break;
                                    case HEARTS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                            , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                        , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                        , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                    case CLUBS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                             , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                         , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                         , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                    case DIAMONDS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                            , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                       , ref blankAttribute, ref blankAttribute
                                       , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                }
                                numEnemies++;
                            }
                        }
                    }
                    break;


                case Formation.TRIPLET:
                    if (numEnemies < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 3)) //Automatic Check to ensure we have room for more enemies
                    {
                        //Make sure x is on screen
                        if ((x + (2.0 * enemySpacing)) > GAMEWIDTH) x = x - (2.0 * enemySpacing);

                        for (int i = 0; i < 3; i++)
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed

                            switch (suit)
                            {
                                case SPADES:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                    break;
                                case HEARTS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                       , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case CLUBS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                         , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case DIAMONDS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                       , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                            }

                            numEnemies++;

                        }
                    }

                    break;



                case Formation.FOURLINE:
                    if (numEnemies < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 4)) //Automatic Check to ensure we have room for more enemies
                    {
                        //Make sure x is on screen
                        if ((x + (3.0 * enemySpacing)) > GAMEWIDTH) x = x - (3.0 * enemySpacing);

                        for (int i = 0; i < 4; i++)
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed
                            switch (suit)
                            {
                                case SPADES:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                          , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                    break;
                                case HEARTS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                      , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case CLUBS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                         , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case DIAMONDS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                    , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                            }
                            numEnemies++;
                        }
                    }
                    break;

                case Formation.EIGHTLINE:
                    if (numEnemies < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 8)) //Automatic Check to ensure we have room for more enemies
                    {
                        //Make sure x is on screen
                        if ((x + (7.0 * enemySpacing)) > GAMEWIDTH) x = x - (7.0 * enemySpacing);


                        for (int i = 0; i < 8; i++)
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed
                            switch (suit)
                            {

                                case SPADES:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                    break;
                                case HEARTS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                       , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case CLUBS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                          , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case DIAMONDS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y, xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                            }
                            numEnemies++;
                        }
                    }
                    break;

                case Formation.SQUARE:
                    if (numEnemies < GAME_CurrentStageProperties.MaxNumberOfEnemies - 4) //Automatic Check to ensure we have room for more enemies
                    {
                        //Make sure x is on screen
                        if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing);

                        for (int j = 0; j < 2; j++)
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                TotalEnemiesDeployedThisRound++; //Add to number deployed
                                switch (suit)
                                {
                                    case SPADES:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y + (j * enemySpacing), xspeed, yspeed
                                           , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                        break;
                                    case HEARTS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y + (j * enemySpacing), xspeed, yspeed
                                            , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                    case CLUBS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y + (j * enemySpacing), xspeed, yspeed
                                            , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                    case DIAMONDS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (i * enemySpacing), y + (j * enemySpacing), xspeed, yspeed
                                            , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                }
                                numEnemies++;
                            }
                        }

                    }
                    break;


                case Formation.DIAMOND:
                    if (numEnemies < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 4)) //Automatic Check to ensure we have room for more enemies
                    {
                        //Make sure x is on screen
                        if ((x + (1.0 * enemySpacing)) > GAMEWIDTH) x = x - (1.0 * enemySpacing);

                        for (int j = 0; j < 2; j++) //LEFT AND RIGHT
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed
                            switch (suit)
                            {

                                case SPADES:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed
                                     , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                    break;
                                case HEARTS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed
                                         , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case CLUBS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed
                                      , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case DIAMONDS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed
                                      , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                            }
                            numEnemies++;
                        }

                        for (int i = 0; i < 2; i++)
                        {
                            if (numEnemies < GAME_CurrentStageProperties.MaxNumberOfEnemies) //Automatic Check to ensure we have room for more enemies
                            {
                                TotalEnemiesDeployedThisRound++; //Add to number deployed
                                switch (suit)
                                {
                                    case SPADES:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed
                                          , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                        break;
                                    case HEARTS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed
                                          , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                    case CLUBS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed
                                           , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                    case DIAMONDS:
                                        EnemySuits[numEnemies] = new NastySuit(suit, x + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed
                                           , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                        break;
                                }
                                numEnemies++;
                            }
                        }
                    }
                    break;

                case Formation.CLUSTER:

                    if (numEnemies < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 16)) //Automatic Check to ensure we have room for more enemies
                    {

                        //Make sure x is on screen
                        if ((x + (5.0 * enemySpacing)) > GAMEWIDTH) x = x - (5.0 * enemySpacing);

                        for (int j = 0; j < 6; j++) //LEFT AND RIGHT
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed
                            switch (suit)
                            {
                                case SPADES:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed
                                       , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                    break;
                                case HEARTS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case CLUBS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case DIAMONDS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x + (j * enemySpacing), y, xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                            }
                            numEnemies++;
                        }


                        for (int k = 0; k < 5; k++)
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                if (numEnemies < GAME_CurrentStageProperties.MaxNumberOfEnemies) //Automatic Check to ensure we have room for more enemies
                                {
                                    TotalEnemiesDeployedThisRound++; //Add to number deployed
                                    switch (suit)
                                    {
                                        case SPADES:
                                            EnemySuits[numEnemies] = new NastySuit(suit, x + (k * enemySpacing) + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed
                                                , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                            break;
                                        case HEARTS:
                                            EnemySuits[numEnemies] = new NastySuit(suit, x + (k * enemySpacing) + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed
                                               , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                            break;
                                        case CLUBS:
                                            EnemySuits[numEnemies] = new NastySuit(suit, x + (k * enemySpacing) + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed
                                                 , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                            break;
                                        case DIAMONDS:
                                            EnemySuits[numEnemies] = new NastySuit(suit, x + (k * enemySpacing) + (enemySpacing / 2), y - (enemySpacing / 2) + (i * enemySpacing), xspeed, yspeed
                                               , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                            break;
                                    }
                                    numEnemies++;
                                }

                            }
                        }
                    }
                    break;



                case Formation.FULLLINE:
                    if (GAME_CurrentFormationEnum == GAME_Stage.DIAMONDS_IN_ROWS)
                    {
                        p = ((1.0 * GAMEWIDTH) / (2.0 * GAME_CurrentStageProperties.EnemySpacing));
                        intTemp = (int)p;
                        FullLineMultiplier = 2.0;
                    }
                    else
                    {
                        p = ((1.0 * GAMEWIDTH) / (1.0 * GAME_CurrentStageProperties.EnemySpacing));
                        intTemp = (int)p + 1;
                        FullLineMultiplier = 1.0;
                    }

                    if (numEnemies < (GAME_CurrentStageProperties.MaxNumberOfEnemies - intTemp)) //Automatic Check to ensure we have room for more enemies
                    {


                        for (int i = 0; i < intTemp; i++)
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed
                            switch (suit)
                            {
                                case SPADES:
                                    EnemySuits[numEnemies] = new NastySuit(suit, (GAME_CurrentStageProperties.EnemySpacing / 2) + (i * (FullLineMultiplier * GAME_CurrentStageProperties.EnemySpacing)), y, xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                    break;
                                case HEARTS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, (GAME_CurrentStageProperties.EnemySpacing / 2) + (i * (FullLineMultiplier * GAME_CurrentStageProperties.EnemySpacing)), y, xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case CLUBS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, (GAME_CurrentStageProperties.EnemySpacing / 2) + (i * (FullLineMultiplier * GAME_CurrentStageProperties.EnemySpacing)), y, xspeed, yspeed
                                         , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case DIAMONDS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, (GAME_CurrentStageProperties.EnemySpacing / 2) + (i * (FullLineMultiplier * GAME_CurrentStageProperties.EnemySpacing)), y, xspeed, yspeed
                                       , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                            }
                            numEnemies++;
                        }
                    }
                    break;

                case Formation.VERTICALSIXELINE:
                    if (numEnemies < (GAME_CurrentStageProperties.MaxNumberOfEnemies - 6)) //Automatic Check to ensure we have room for more enemies
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            TotalEnemiesDeployedThisRound++; //Add to number deployed
                            switch (suit)
                            {
                                case SPADES:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x, y - (i * enemySpacing), xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.SPADES_FireRate, ref GAME_CurrentStageProperties.SPADES_AvoidanceSpeedMultiple
                                    , ref GAME_CurrentStageProperties.SPADES_Accuracey, ref GAME_CurrentStageProperties.SPADES_Acceleration
                                    , ref GAME_CurrentStageProperties.SPADES_StateChangeDuration, ref GAME_CurrentStageProperties.SPADES_MaxXSpeed, ref  boolRandomYSpeed);
                                    break;
                                case HEARTS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x, y - (i * enemySpacing), xspeed, yspeed
                                      , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.HEARTS_MoveProb, ref GAME_CurrentStageProperties.HEARTS_MoveRate
                                    , ref GAME_CurrentStageProperties.HEARTS_MoveBarrier, ref  GAME_CurrentStageProperties.HEARTS_Accuracey
                                    , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case CLUBS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x, y - (i * enemySpacing), xspeed, yspeed
                                         , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.CLUBS_MaxSpeed, ref GAME_CurrentStageProperties.CLUBS_Acceleration
                                     , ref GAME_CurrentStageProperties.CLUBS_InitialSpeed, ref blankAttribute
                                     , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                                case DIAMONDS:
                                    EnemySuits[numEnemies] = new NastySuit(suit, x, y - (i * enemySpacing), xspeed, yspeed
                                        , ref GAMEWIDTH, ref GAMEHEIGHT, ref GAME_CurrentStageProperties.DIAMONDS_MinYSpeed, ref GAME_CurrentStageProperties.DIAMONDS_MaxYSpeed
                                   , ref blankAttribute, ref blankAttribute
                                   , ref blankAttribute, ref blankAttribute, ref  boolRandomYSpeed);
                                    break;
                            }
                            numEnemies++;
                        }
                    }
                    break;
            }
        }

        private void UpdateArrays()
        {
            //Generic COunt Variables
            int j;
            int k;

            if (GAME_CurrentPauseBetweenStages > GAME_PauseBetweenStagesMS)
            {
                //Console.WriteLine("HERE");
                //start game again
                boolCurrentlyBetweenStages = false;
                GAME_CurrentPauseBetweenStages = 0;

                //We have reached the new level so we should write the description to the screen!
                if (numScreenMessages < MaxNumFlashingScreenMessages - 1) //Adding two messages!
                {
                    ScreenMessages[numScreenMessages] = new FlashingTextDisplay(LevelChangex, LevelChangey, GAME_CurrentStageProperties.stageDescription
                                , speedLevelChange, timeLevelChange, ref fontLevelChange, ref brushLevelChange, false, 0);

                    ScreenMessages[numScreenMessages + 1] = new FlashingTextDisplay(LevelChangex, LevelChangey + 20, GAME_CurrentStageProperties.stageMessage
                                , speedLevelChange, timeLevelChange, ref fontLevelChange, ref brushLevelChange, false, 0);

                    numScreenMessages += 2;

                }
            }

            //If pausing between stages, do not add enemies!!
            if (!boolCurrentlyBetweenStages)
            {
                CalculateEnemiesToAdd(); //Holds all the design of the enemies to show based on game time and state etc
            }
            //Check if Dead
            for (k = 0; k < numEnemies; k++)
            {
                if (EnemySuits[k].ISDEAD)
                {
                    //If dead remove
                    EnemySuits[k] = null;
                    numEnemies--;
                }
            }

            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (j = 0; j < numEnemies; j++)
            {
                boolTemp = false;
                do
                {
                    if (EnemySuits[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (EnemySuits[j + intTemp] != null)
                            {
                                //Copy and make null
                                EnemySuits[j] = EnemySuits[j + intTemp];
                                EnemySuits[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }


            //Bullets
            //=====================
            //Check if Dead
            for (k = 0; k < numPBullets; k++)
            {
                if (!PlayerBullets[k].Alive)
                {
                    //If dead remove
                    PlayerBullets[k] = null;
                    numPBullets--;
                }
            }

            for (k = 0; k < numEBullets; k++)
            {
                if (!EnemyBullets[k].Alive)
                {
                    //If dead remove
                    EnemyBullets[k] = null;
                    numEBullets--;
                }
            }


            //Reshuffle array
            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (j = 0; j < numPBullets; j++)
            {
                boolTemp = false;
                do
                {
                    if (PlayerBullets[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (PlayerBullets[j + intTemp] != null)
                            {
                                //Copy and make null
                                PlayerBullets[j] = PlayerBullets[j + intTemp];
                                PlayerBullets[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }

            for (j = 0; j < numEBullets; j++)
            {
                boolTemp = false;
                do
                {
                    if (EnemyBullets[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (EnemyBullets[j + intTemp] != null)
                            {
                                //Copy and make null
                                EnemyBullets[j] = EnemyBullets[j + intTemp];
                                EnemyBullets[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }

            //Dust
            //=====================
            //Check if Dead
            for (k = 0; k < numDustBits; k++)
            {
                if (!dustBits[k].Alive)
                {
                    //If dead remove
                    dustBits[k] = null;
                    numDustBits--;
                }
            }
            //Reshuffle array
            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (j = 0; j < numDustBits; j++)
            {
                boolTemp = false;
                do
                {
                    if (dustBits[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (dustBits[j + intTemp] != null)
                            {
                                //Copy and make null
                                dustBits[j] = dustBits[j + intTemp];
                                dustBits[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }

            //Particles
            //=====================
            //Check if Dead
            for (k = 0; k < numParticles; k++)
            {
                if (!particles[k].Alive)
                {
                    //If dead remove
                    particles[k] = null;
                    numParticles--;
                }
            }
            //Reshuffle array
            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (j = 0; j < numParticles; j++)
            {
                boolTemp = false;
                do
                {
                    if (particles[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (particles[j + intTemp] != null)
                            {
                                //Copy and make null
                                particles[j] = particles[j + intTemp];
                                particles[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }

            //Exhaust Particles
            //=====================
            //Check if Dead
            for (k = 0; k < numExParticles; k++)
            {
                if (!exParticles[k].Alive)
                {
                    //If dead remove
                    exParticles[k] = null;
                    numExParticles--;
                }
            }
            //Reshuffle array
            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (j = 0; j < numExParticles; j++)
            {
                boolTemp = false;
                do
                {
                    if (exParticles[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (exParticles[j + intTemp] != null)
                            {
                                //Copy and make null
                                exParticles[j] = exParticles[j + intTemp];
                                exParticles[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }


            //PowerUps
            //=====================
            //Check if Dead
            for (k = 0; k < GAME_numPowerups; k++)
            {
                if (!GAME_PowerUps[k].Alive)
                {
                    //If dead remove
                    GAME_PowerUps[k] = null;
                    GAME_numPowerups--;
                }
            }
            //Reshuffle array
            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (j = 0; j < GAME_numPowerups; j++)
            {
                boolTemp = false;
                do
                {
                    if (GAME_PowerUps[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (GAME_PowerUps[j + intTemp] != null)
                            {
                                //Copy and make null
                                GAME_PowerUps[j] = GAME_PowerUps[j + intTemp];
                                GAME_PowerUps[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }

            //Screen Messages
            //=====================
            //Check if Dead
            for (k = 0; k < numScreenMessages; k++)
            {
                if (!ScreenMessages[k].ALIVE)
                {
                    //If dead remove
                    ScreenMessages[k] = null;
                    numScreenMessages--;
                }
            }
            //Reshuffle array
            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (j = 0; j < numScreenMessages; j++)
            {
                boolTemp = false;
                do
                {
                    if (ScreenMessages[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        intTemp = 1;
                        //Now find one to fill
                        do
                        {
                            if (ScreenMessages[j + intTemp] != null)
                            {
                                //Copy and make null
                                ScreenMessages[j] = ScreenMessages[j + intTemp];
                                ScreenMessages[j + intTemp] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                intTemp++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }
        }
        //==============================================================

        //Animation and Drawing
        //==============================================================
        private void AnimateAndDraw()
        {
            //Set up the graphics object to point at our backbuffer
            graphics = Graphics.FromImage(bmpBackBuffer);
            graphics.Clear(Color.Black);  //Just black
            if (boolAA)
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
            }
            else
            {
                graphics.SmoothingMode = SmoothingMode.Default;
            }



            //Draw Depending on Game State

            switch (PROGRAM_State)
            {

                case PROGRAM_STATE.TITLESCREEN:
                    //-----------------------------------------------------------------------------------------------------------------------------
                    //Go to Menu
                    switch (screen)
                    {
                        case 0: //The Ape
                            graphics.DrawImage(bmpApe, ApeX, ApeY, bmpApe.Width, bmpApe.Height);
                            break;
                        case 1: //ApeLike Presents
                            graphics.DrawImage(bmpApeLikePresents, 0, 0, bmpApeLikePresents.Width, bmpApeLikePresents.Height);
                            break;
                        case 2: //A Game by...
                            graphics.DrawImage(bmpAGameBy, 0, 0, bmpAGameBy.Width, bmpAGameBy.Height);

                            //Draw the logo
                            MMbouncecount += MMbouncespeed * frameTIME;
                            if (MMbouncecount > 0.2) MMbouncecount = 0.0;
                            graphics.DrawImage(bmpMMlogo, 60 - ((int)(bmpMMlogo.Width * (1.0 + MMbouncecount)) / 2), GAMEHEIGHT - 120 - ((int)(bmpMMlogo.Height * (1.0 + MMbouncecount))/2), (int)(bmpMMlogo.Width * (1.0 + MMbouncecount)), (int)(bmpMMlogo.Height * (1.0 + MMbouncecount)));
                            graphics.DrawString("With Funky Fresh Tunes\n By MistaMerlin", fontRetry, Brushes.Red, new Point(100, GAMEHEIGHT - 135));
                            break;
                        case 3: //Titlescreen for SuitShoot
                            //Draw the Dust
                            if (boolDoingStars)
                            {
                                for (int i = 0; i < numDustBits; i++)
                                {
                                    graphics.DrawRectangle(Pens.WhiteSmoke, (int)dustBits[i].XPosition, (int)dustBits[i].YPosition, 1, 1);
                                }
                            }

                            //Title Words "SuitShoot"
                            graphics.DrawImage(bmpSuitShootTitle, 0, 0, bmpSuitShootTitle.Width, bmpSuitShootTitle.Height);
                            //Big Spade
                            if (!BigSpadeGone)
                            {
                                //graphics.DrawImage(bmpBigSpade, 0, (int)bigspadeY, bmpBigSpade.Width, bmpBigSpade.Height);
                                graphics.DrawImage(bmpLargeShip, (GAMEWIDTH/2)-(bmpLargeShip.Width/2), (int)bigspadeY, bmpLargeShip.Width, bmpLargeShip.Height);
                            }
                            //Border
                            if (BigSpadeGone) graphics.DrawImage(bmpSuitShootMenu, 0, menuBorderY, bmpSuitShootMenu.Width, bmpSuitShootMenu.Height);
                            //Menu Options/Text
                            if (boolBorderDone)
                            {
                                //Draw the Menu Items
                                graphics.DrawImage(bmpStartWhite, StartX - (bmpStartWhite.Width / 2), menuStartY, bmpStartWhite.Width, bmpStartWhite.Height);
                                graphics.DrawImage(bmpHighScoresWhite, HighScoreX - (bmpHighScoresWhite.Width / 2), menuHighScoreY, bmpHighScoresWhite.Width, bmpHighScoresWhite.Height);
                                graphics.DrawImage(bmpExitWhite, ExitX - (bmpExitWhite.Width / 2), menuExitY, bmpExitWhite.Width, bmpExitWhite.Height);
                            }

                            break;

                    }
                    //Draw in the fade to black
                    if (boolFadingToBlack)
                    {
                        SolidBrush myBrush2 = new SolidBrush(Color.FromArgb(fadeAlphaCount, 0, 0, 0));
                        graphics.FillRectangle(myBrush2, 0, 0, GAMEWIDTH, GAMEHEIGHT + BOTTOMBARHEIGHT);
                    }
                    break;
                //-----------------------------------------------------------------------------------------------------------------------------
                case PROGRAM_STATE.MENU:
                    //-----------------------------------------------------------------------------------------------------------------------------

                    //Draw in the stars/dust in background
                    if (boolDoingStars)
                    {
                        for (int i = 0; i < numDustBits; i++)
                        {
                            graphics.DrawRectangle(Pens.WhiteSmoke, (int)dustBits[i].XPosition, (int)dustBits[i].YPosition, 1, 1);
                        }
                    }

                    //Border (not for game instructions)
                    if (numCurrentMenu != menuGAME) graphics.DrawImage(bmpSuitShootMenu, 0, menuBorderY, bmpSuitShootMenu.Width, bmpSuitShootMenu.Height);

                    switch (numCurrentMenu)
                    {
                        case menuMAIN:

                            //Title Words "SuitShoot"
                            graphics.DrawImage(bmpSuitShootTitle, 0, 0, bmpSuitShootTitle.Width, bmpSuitShootTitle.Height);

                            //If bring menu items in keep 0 selected 
                            if (boolMainMenuNeedsOptionsAnimation) numOptionSelected = 0;

                            //Draw the Menu Items
                            if (numOptionSelected != 0) graphics.DrawImage(bmpStartWhite, StartX - (bmpStartWhite.Width / 2), menuStartY, bmpStartWhite.Width, bmpStartWhite.Height);
                            if (numOptionSelected != 1) graphics.DrawImage(bmpHighScoresWhite, HighScoreX - (bmpHighScoresWhite.Width / 2), menuHighScoreY, bmpHighScoresWhite.Width, bmpHighScoresWhite.Height);
                            if (numOptionSelected != 2) graphics.DrawImage(bmpExitWhite, ExitX - (bmpExitWhite.Width / 2), menuExitY, bmpExitWhite.Width, bmpExitWhite.Height);

                            //Now over draw the one in red
                            switch (numOptionSelected)
                            {
                                case 0:
                                    graphics.DrawImage(bmpStartRed, StartX - (bmpStartRed.Width / 2), menuStartY, bmpStartRed.Width, bmpStartRed.Height);
                                    break;
                                case 1:
                                    graphics.DrawImage(bmpHighScoresRed, HighScoreX - (bmpHighScoresRed.Width / 2), menuHighScoreY, bmpHighScoresRed.Width, bmpHighScoresRed.Height);
                                    break;
                                case 2:
                                    graphics.DrawImage(bmpExitRed, ExitX - (bmpExitRed.Width / 2), menuExitY, bmpExitRed.Width, bmpExitRed.Height);
                                    break;
                            }

                            break;
                        case menuGAME:
                            graphics.DrawImage(bmpInstructionScreen, 0, 0, bmpInstructionScreen.Width, bmpInstructionScreen.Height);

                            break;
                        case menuHIGHSCORES:

                            //Title Words "SuitShoot"
                            graphics.DrawImage(bmpSuitShootTitle, 0, 0, bmpSuitShootTitle.Width, bmpSuitShootTitle.Height);

                            if (!boolTransistionComplete)
                            {
                                //Draw the Menu Items
                                graphics.DrawImage(bmpStartWhite, StartX - (bmpStartWhite.Width / 2), menuStartY, bmpStartWhite.Width, bmpStartWhite.Height);
                                graphics.DrawImage(bmpHighScoresRed, HighScoreX - (bmpHighScoresRed.Width / 2), menuHighScoreY, bmpHighScoresRed.Width, bmpHighScoresRed.Height);
                                graphics.DrawImage(bmpExitWhite, ExitX - (bmpExitWhite.Width / 2), menuExitY, bmpExitWhite.Width, bmpExitWhite.Height);
                            }
                            else
                            {
                                //Draw table 
                                DrawHighScoreTable(false, false);
                            }

                            break;
                        case menuEXIT:
                            break;
                    }


                    //Draw in the fade to black
                    if (boolFadingToBlack)
                    {
                        SolidBrush myBrush2 = new SolidBrush(Color.FromArgb(fadeAlphaCount, 0, 0, 0));
                        graphics.FillRectangle(myBrush2, 0, 0, GAMEWIDTH, GAMEHEIGHT + BOTTOMBARHEIGHT);
                    }
                    break;


                //-----------------------------------------------------------------------------------------------------------------------------
                case PROGRAM_STATE.GAME:
                    //-----------------------------------------------------------------------------------------------------------------------------


                    //Display stars in game if chosen
                    if (STARBACKGROUND)
                    {
                        if (SCROLLINGBACKGROUND)
                        {
                            if (!GAME_Paused)
                            {
                                //Update Scroll
                                dstarBackGroundPos -= ((ShipRestSpeed + PlayerYSpeed) * dstarBackGroundSpeed) * timeamount;
                                if (dstarBackGroundPos < 0) dstarBackGroundPos = bmpStars.Height;
                            }

                            //Chop it down to ints for the pixel positions
                            istarBackGroundPos = (int)dstarBackGroundPos;

                            if (istarBackGroundPos > (bmpStars.Height / 2.0))
                            {
                                //Chop this thing in two
                                //TOP
                                graphics.DrawImage(bmpStars, new Rectangle(0, 0, GAMEWIDTH
                                        , (bmpStars.Height - istarBackGroundPos))
                                        , 0, istarBackGroundPos, GAMEWIDTH, (bmpStars.Height - istarBackGroundPos), GraphicsUnit.Pixel);

                                //BOTTOM

                                graphics.DrawImage(bmpStars, new Rectangle(0, (bmpStars.Height - istarBackGroundPos), GAMEWIDTH
                                         , GAMEHEIGHT - (bmpStars.Height - istarBackGroundPos))
                                         , 0, 0, GAMEWIDTH, GAMEHEIGHT - (bmpStars.Height - istarBackGroundPos), GraphicsUnit.Pixel);

                            }
                            else
                            {
                                //Simple,can do it one go
                                graphics.DrawImage(bmpStars, new Rectangle(0, 0, GAMEWIDTH, GAMEHEIGHT), 0, istarBackGroundPos, GAMEWIDTH, GAMEHEIGHT, GraphicsUnit.Pixel);
                            }


                        }
                        else
                        {
                            graphics.DrawImage(bmpStars, new Rectangle(0, 0, GAMEWIDTH, GAMEHEIGHT), 0, 0, GAMEWIDTH, GAMEHEIGHT, GraphicsUnit.Pixel);
                        }

                    }


                    //Draw the Background

                    //DRAWING THE DUST
                    //==================================
                    for (int i = 0; i < numDustBits; i++)
                    {
                        if (dustBits[i].YPosition < GAMEHEIGHT)
                            graphics.DrawRectangle(Pens.WhiteSmoke, (int)dustBits[i].XPosition, (int)dustBits[i].YPosition, 1, 1);
                    }

           

                    //DRAWING THE BULLETS
                    //==================================
                    for (int i = 0; i < numEBullets; i++)
                    {
                        if (EnemyBullets[i].YPosition < GAMEHEIGHT)
                            graphics.DrawImage(bmpBulletRed, (int)(EnemyBullets[i].XPosition - (bmpBulletRed.Height / 2)),
                                (int)(EnemyBullets[i].YPosition - (bmpBulletRed.Width / 2)), bmpBulletRed.Width, bmpBulletRed.Height);
                    }

                    //==================================
                    for (int i = 0; i < numPBullets; i++)
                    {
                        //Depends on power level
                        switch (PlayerBullets[i].ColourType)
                        {
                            case BLUE:
                                graphics.DrawImage(bmpBulletBlue, (int)(PlayerBullets[i].XPosition - (bmpBulletBlue.Height / 2)),
                                  (int)(PlayerBullets[i].YPosition - (bmpBulletBlue.Width / 2)), bmpBulletBlue.Width, bmpBulletBlue.Height);
                                break;
                            case RED:
                                graphics.DrawImage(bmpBulletRed, (int)(PlayerBullets[i].XPosition - (bmpBulletBlue.Height / 2)),
                                    (int)(PlayerBullets[i].YPosition - (bmpBulletBlue.Width / 2)), bmpBulletBlue.Width, bmpBulletBlue.Height);
                                break;
                            case YELLOW:
                                graphics.DrawImage(bmpBulletYellow, (int)(PlayerBullets[i].XPosition - (bmpBulletBlue.Height / 2)),
                                    (int)(PlayerBullets[i].YPosition - (bmpBulletBlue.Width / 2)), bmpBulletBlue.Width, bmpBulletBlue.Height);
                                break;

                        }
                    }

                    intTemp2 = EnemyHeight / 2;

                    //DRAWING THE ENEMIES
                    //==================================
                    for (int i = 0; i < numEnemies; i++)
                    {
                        //if on screen
                        if (EnemySuits[i].YPosition < (GAMEHEIGHT + intTemp2))
                        {
                            //if not dead
                            if (EnemySuits[i].FrameNumber == 0)
                            {
                                //For Each Enemy
                                switch (EnemySuits[i].SuitType)
                                {
                                    case SPADES:
                                        //If alive and fine just draw the suit
                                        if (EnemySuits[i].ISALIVE) graphics.DrawImage(bmpSpades, (int)(EnemySuits[i].XPosition - (EnemyWidth / 2)),
                                                 (int)(EnemySuits[i].YPosition - (EnemyHeight / 2)), EnemyWidth, EnemyHeight);

                                        break;
                                    case HEARTS:
                                        //If alive and fine just draw the suit
                                        if (EnemySuits[i].ISALIVE) graphics.DrawImage(bmpHearts, (int)(EnemySuits[i].XPosition - (EnemyWidth / 2)),
                                            (int)(EnemySuits[i].YPosition - (EnemyHeight / 2)), EnemyWidth, EnemyHeight);
                                        break;
                                    case CLUBS:
                                        //If alive and fine just draw the suit
                                        if (EnemySuits[i].ISALIVE) graphics.DrawImage(bmpClubs, (int)(EnemySuits[i].XPosition - (EnemyWidth / 2)),
                                            (int)(EnemySuits[i].YPosition - (EnemyHeight / 2)), EnemyWidth, EnemyHeight);
                                        break;
                                    case DIAMONDS:
                                        //If alive and fine just draw the suit
                                        if (EnemySuits[i].ISALIVE) graphics.DrawImage(bmpDiamonds, (int)(EnemySuits[i].XPosition - (EnemyWidth / 2)),
                                            (int)(EnemySuits[i].YPosition - (EnemyHeight / 2)), EnemyWidth, EnemyHeight);
                                        break;
                                }
                            }
                            else
                            {
                                switch (EnemySuits[i].FrameNumber)
                                {
                                    case 1:
                                        graphics.DrawImage(bmpExplosion1, (int)(EnemySuits[i].XPosition - (bmpExplosion1.Width / 2)),
                                                 (int)(EnemySuits[i].YPosition - (bmpExplosion1.Height / 2)), bmpExplosion1.Width, bmpExplosion1.Height);

                                        break;
                                    case 2:
                                        graphics.DrawImage(bmpExplosion2, (int)(EnemySuits[i].XPosition - (bmpExplosion2.Width / 2)),
                                                 (int)(EnemySuits[i].YPosition - (bmpExplosion2.Height / 2)), bmpExplosion2.Width, bmpExplosion2.Height);
                                        break;
                                    case 3:
                                        graphics.DrawImage(bmpExplosion3, (int)(EnemySuits[i].XPosition - (bmpExplosion3.Width / 2)),
                                              (int)(EnemySuits[i].YPosition - (bmpExplosion3.Height / 2)), bmpExplosion3.Width, bmpExplosion3.Height);
                                        break;
                                    case 4:
                                        graphics.DrawImage(bmpExplosion4, (int)(EnemySuits[i].XPosition - (bmpExplosion4.Width / 2)),
                                           (int)(EnemySuits[i].YPosition - (bmpExplosion4.Height / 2)), bmpExplosion4.Width, bmpExplosion4.Height);
                                        break;
                                    case 5:
                                        graphics.DrawImage(bmpExplosion5, (int)(EnemySuits[i].XPosition - (bmpExplosion5.Width / 2)),
                                         (int)(EnemySuits[i].YPosition - (bmpExplosion5.Height / 2)), bmpExplosion5.Width, bmpExplosion5.Height);
                                        break;
                                    case 6:
                                        graphics.DrawImage(bmpExplosion6, (int)(EnemySuits[i].XPosition - (bmpExplosion6.Width / 2)),
                                            (int)(EnemySuits[i].YPosition - (bmpExplosion6.Height / 2)), bmpExplosion6.Width, bmpExplosion6.Height);
                                        break;
                                    case 7:
                                        graphics.DrawImage(bmpExplosion7, (int)(EnemySuits[i].XPosition - (bmpExplosion7.Width / 2)),
                                            (int)(EnemySuits[i].YPosition - (bmpExplosion7.Height / 2)), bmpExplosion7.Width, bmpExplosion7.Height);
                                        break;
                                    case 8:
                                        graphics.DrawImage(bmpExplosion8, (int)(EnemySuits[i].XPosition - (bmpExplosion8.Width / 2)),
                                        (int)(EnemySuits[i].YPosition - (bmpExplosion8.Height / 2)), bmpExplosion8.Width, bmpExplosion8.Height);
                                        break;
                                    case 9:
                                        graphics.DrawImage(bmpExplosion9, (int)(EnemySuits[i].XPosition - (bmpExplosion9.Width / 2)),
                                         (int)(EnemySuits[i].YPosition - (bmpExplosion9.Height / 2)), bmpExplosion9.Width, bmpExplosion9.Height);
                                        break;
                                    case 10:
                                        graphics.DrawImage(bmpExplosion10, (int)(EnemySuits[i].XPosition - (bmpExplosion10.Width / 2)),
                                     (int)(EnemySuits[i].YPosition - (bmpExplosion10.Height / 2)), bmpExplosion10.Width, bmpExplosion10.Height);
                                        break;
                                    //-----------------------------------------------------------------------------------------------------------------------------
                                }

                            }

                        }
                    }

                    //DRAWING THE PARTICLES
                    //==================================
                    for (int i = 0; i < numParticles; i++)
                    {
                        particles[i].UpdateAndDraw(ref timeamount, ref graphics, ref GAMEWIDTH, ref GAMEHEIGHT, ref ShipRestSpeed, ref PlayerYSpeed);
                    }



                    //DRAWING THE POWERUPS
                    //==================================
                    for (int i = 0; i < GAME_numPowerups; i++)
                    {
                        if (GAME_PowerUps[i].Alive)
                        {
                            switch (GAME_PowerUps[i].Type)
                            {
                                case (PowerUp.PowerUpType)PowerUpType.SUPERWEAPON:
                                    //Draw Power Up
                                    graphics.DrawImage(bmpStar, (int)(GAME_PowerUps[i].XPos - (bmpStar.Width / 2)),
                                           (int)(GAME_PowerUps[i].YPos - (bmpStar.Height / 2)), bmpStar.Width, bmpStar.Height);
                                    break;
                            }
                        }
                    }

                   

                    //DRAWING THE SHIP
                    //==================================

                    if (PlayerALIVE)
                    {
                        //SHIP::::

   
                        //Do dem colours
                        switch (playerPowerLevel)
                        {
                            case BLUE:
                                WeaponPulseBrush = new SolidBrush(Color.FromArgb(255, 0, 0, WeaponPulseColourComponent));
                                break;
                            case RED:
                                WeaponPulseBrush = new SolidBrush(Color.FromArgb(255, WeaponPulseColourComponent,0,0));
                                break;
                            case YELLOW:
                                WeaponPulseBrush = new SolidBrush(Color.FromArgb(255, 255, PowerGunColorComponent, 0));
                                break;
                        }

                        if (!boolShipHit)
                        {
                            switch (playerGunType)
                            {

                                case GunType.SINGLE:
                                    graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12);

                                    if (WeaponMarkOn)
                                    {
                                        graphics.FillRectangle(Brushes.Green, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4);
                                        graphics.FillRectangle(Brushes.Green, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4);
                                    }
                                    else
                                    {
                                        graphics.FillRectangle(Brushes.Black, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4);
                                        graphics.FillRectangle(Brushes.Black, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4);
                                    }

                                    graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5);
                                    graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5);

                                    graphics.FillRectangle(Brushes.Red, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5);
                                    graphics.FillRectangle(Brushes.Red, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5);

                                    break;
                                case GunType.DOUBLE:
                                    graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12);
                                    graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4);
                                    graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4);

                                    graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5);
                                    graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5);
                                    if (WeaponMarkOn)
                                    {
                                        graphics.FillRectangle(Brushes.Green, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5);
                                        graphics.FillRectangle(Brushes.Green, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5);
                                    }
                                    else
                                    {
                                        graphics.FillRectangle(Brushes.Black, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5);
                                        graphics.FillRectangle(Brushes.Black, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5);
                                    }

                                    break;
                                case GunType.TRIPLE:
                                    graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12);
                                    
                                    graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5);
                                    graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5);

                                    if (WeaponMarkOn)
                                    {
                                        graphics.FillRectangle(Brushes.Green, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4);
                                        graphics.FillRectangle(Brushes.Green, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4);

                                        graphics.FillRectangle(Brushes.Green, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5);
                                        graphics.FillRectangle(Brushes.Green, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5);
                                    }

                                    else
                                    {
                                        graphics.FillRectangle(Brushes.Black, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4);
                                        graphics.FillRectangle(Brushes.Black, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4);

                                        graphics.FillRectangle(Brushes.Black, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5);
                                        graphics.FillRectangle(Brushes.Black, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5);
                                    }
                                    break;


                            }
                        }
                        else
                        {
                            //If ship hit then no colours
                            graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12);
                            graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4);
                            graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4);

                            graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5);
                            graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5);

                            graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5);
                            graphics.FillRectangle(Brushes.DarkRed, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5);
                        }

                        //Test set up of placement for colour
                       /*
                        graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12);
                        graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4);
                        graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4);

                        graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5);
                        graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5);

                        graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5);
                        graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5);
                        */

                        //Engine
                        if (THRUST)
                        {
                            EngineBrush = new LinearGradientBrush(new Point(0, EnginePulseCount), new Point(0, EnginePulseCount + 5), Color.FromArgb(255, 0, 0, 255), Color.FromArgb(0, 255, 0));
                            graphics.FillRectangle(EngineBrush, (int)(PlayerX - 7), (int)(PlayerY + 11), 15, 8);
 
                        }
                        else
                        {
                            EngineBrush = new LinearGradientBrush(new Point(0, EnginePulseCount), new Point(0, EnginePulseCount + 32), Color.FromArgb(255, 255, 0, 0), Color.FromArgb(255, 255,0));
                            graphics.FillRectangle(EngineBrush, (int)(PlayerX - 7), (int)(PlayerY + 11), 15, 8);
                        }

                        //Test
                        //graphics.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 30), (int)(PlayerY - 30), 60, 60);

                        


                        if (THRUST)
                        {

                            timeBetweenPlayerFrame += (int)frameTimer.ElapsedMilliseconds - timerLastFrameTime;
                            if (timeBetweenPlayerFrame > setTimeBetweenFrames)
                            {
                                timeBetweenPlayerFrame = 0; //Reset Count
                                //Update Frame
                                playerFrame++;
                                if (playerFrame > 2) playerFrame = 1; //loop around
                            }

                        }
                        else
                        {
                            playerFrame = 0;


                        }

                        //Chose the right frame
                        switch (playerFrame)
                        {
                            case 0: //Normal
                                if (!boolShipHit)
                                {
                                    graphics.DrawImage(bmpShip, (int)(PlayerX - (ShipWidth / 2)), (int)(PlayerY - (ShipHeight / 2)), ShipWidth, ShipHeight);
                                }
                                else
                                {
                                    graphics.DrawImage(bmpShipHit, (int)(PlayerX - (ShipWidth / 2)), (int)(PlayerY - (ShipHeight / 2)), ShipWidth, ShipHeight);
                                }
                                break;
                            case 1: //Thrust 1
                                if (!boolShipHit)
                                {
                                    graphics.DrawImage(bmpShip1, (int)(PlayerX - (ShipWidth / 2)), (int)(PlayerY - (ShipHeight / 2)), ShipWidth, ShipHeight);
                                }
                                else
                                {
                                    graphics.DrawImage(bmpShipHit1, (int)(PlayerX - (ShipWidth / 2)), (int)(PlayerY - (ShipHeight / 2)), ShipWidth, ShipHeight);
                                }
                                break;
                            case 2: //Thrust 2
                                if (!boolShipHit)
                                {
                                    graphics.DrawImage(bmpShip2, (int)(PlayerX - (ShipWidth / 2)), (int)(PlayerY - (ShipHeight / 2)), ShipWidth, ShipHeight);
                                }
                                else
                                {
                                    graphics.DrawImage(bmpShipHit2, (int)(PlayerX - (ShipWidth / 2)), (int)(PlayerY - (ShipHeight / 2)), ShipWidth, ShipHeight);
                                }
                                break;
                        }

                        //DRAWING THE EXHAUST PARTICLES
                        //==================================
                        for (int i = 0; i < numExParticles; i++)
                        {
                            exParticles[i].UpdateAndDraw(ref timeamount, ref graphics, ref GAMEHEIGHT, ref PlayerX);
                        }

                        //SHIELD::::
                        //SHIELD TEST

                        //Update Vairables

                        //Transparency

                        shieldAlphaSpeed = shieldAlphaDefaultSpeed * (1.0 / (PlayerShield / PlayerMaxShield));

                        shieldAlphaFactor += shieldAlphaSpeed * frameTIME * shieldAlphaDir;
                        if (shieldAlphaFactor > 1.0)
                        {
                            shieldAlphaFactor = 1.0;
                            shieldAlphaDir = -1.0;
                        }
                        if (shieldAlphaFactor < shieldminAlpha)
                        {
                            shieldAlphaFactor = shieldminAlpha;
                            shieldAlphaDir = +1.0;
                        }

                      
                        //Inner Ring Movement
                        shieldangle += ((shieldanglespeed + (shieldangleextraspeed * (1.0 - (PlayerShield / PlayerMaxShield)))) * frameTIME);
                        if (shieldangle >= 360.0) shieldangle -= 360.0;

                        shielddistance = maxshielddistance * CosTable[(int)shieldangle];

                        //Console.WriteLine(shieldAlphaFactor.ToString());
                        GraphicsPath path = new GraphicsPath();
                        path.AddEllipse((int)(PlayerX + 0.5 - (ShieldSize / 2)), (int)(PlayerY + 2 - (ShieldSize / 2)), ShieldSize, ShieldSize);
                        shieldbrush = new PathGradientBrush(path);

                        //brush.CenterColor = Color.Black;
                        //brush.SurroundColors = new Color[2] { Color.Yellow, Color.Red, Color.Green };

                        //Set up the Colours
                        tempDouble = PlayerShield / PlayerMaxShield;
                        if (tempDouble >= 0.5)
                        {
                            tempDouble = 2.0 * (tempDouble - 0.5);
                            shieldGreen = 255.0;
                            shieldRed = (1.0 -tempDouble) * 255.0;
                        }
                        else
                        {
                            tempDouble = 2.0 * tempDouble;
                            shieldRed = 255.0;
                            shieldGreen = (tempDouble) * 255.0;
                        }

                        colors[1] = Color.FromArgb((int)(70.0 * shieldAlphaFactor), (int)shieldRed, (int)shieldGreen, 0);
                        colors[2] = Color.FromArgb((int)(20.0 * shieldAlphaFactor), (int)shieldRed, (int)shieldGreen, 0);

                        //Console.WriteLine(((float)(shielddistance / ShieldSize)).ToString());

                        relativePositions[1] = 0.2f + (float)(shielddistance/ShieldSize );
                        relativePositions[2] = 0.28f + (float)(shielddistance / ShieldSize);
                        relativePositions[3] = 0.6f;

                        colorBlend.Colors = colors;
                        colorBlend.Positions = relativePositions;

                        shieldbrush.InterpolationColors = colorBlend;

                        graphics.FillRectangle(shieldbrush, (int)(PlayerX + 0.5 - (ShieldSize / 2)), (int)(PlayerY + 2 - (ShieldSize / 2)), ShieldSize, ShieldSize);
                        path.Dispose();
                        shieldbrush.Dispose();

                    }
                    else
                    {

                        //Show the right explosion frame
                        switch (playerExplosionFrame)
                        {
                            case 1:
                                graphics.DrawImage(bmpShipExplosion1, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                    (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);

                                break;
                            case 2:
                                graphics.DrawImage(bmpShipExplosion2, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                   (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            case 3:
                                graphics.DrawImage(bmpShipExplosion3, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                     (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            case 4:
                                graphics.DrawImage(bmpShipExplosion4, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                   (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            case 5:
                                graphics.DrawImage(bmpShipExplosion5, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                   (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            case 6:
                                graphics.DrawImage(bmpShipExplosion6, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                    (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            case 7:
                                graphics.DrawImage(bmpShipExplosion7, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                    (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            case 8:
                                graphics.DrawImage(bmpShipExplosion8, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                   (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            case 9:
                                graphics.DrawImage(bmpShipExplosion9, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                    (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            case 10:
                                graphics.DrawImage(bmpShipExplosion10, (int)(PlayerX - (bmpShipExplosion1.Width / 2)),
                                    (int)(PlayerY - (bmpShipExplosion1.Height / 2)), bmpShipExplosion1.Width, bmpShipExplosion1.Height);
                                break;
                            default:
                                //Nothing
                                break;


                        }

                    }

                    //DRAWING SCREEN MESSAGES!
                    //==================================
                    for (int i = 0; i < numScreenMessages; i++)
                    {
                        if (ScreenMessages[i].ALIVE)
                        {
                            ScreenMessages[i].UpdateAndDraw(ref graphics, ref timeamount);
                        }
                    }

                    //DRAWING WEAPON POWER GAUGES
                    //==================================
                    //SolidBrush myBrush = new SolidBrush(Color.FromArgb(255, 255, (int)(255.0 * RealGunEnergy / MaxRealEnergy), 0));

                    //Ensure cover any artifacts from game
                    graphics.FillRectangle(Brushes.Black, 0, GAMEHEIGHT, GAMEWIDTH, BOTTOMBARHEIGHT);

                    SolidBrush myBrush;

                    //GUN
                    if (RealGunEnergy < (MaxRealEnergy / 2))
                    {
                        myBrush = new SolidBrush(Color.FromArgb(255, 255, (int)(255.0 * ((2.0 * RealGunEnergy) / MaxRealEnergy)), 0));
                    }
                    else
                    {

                        //myBrush = new SolidBrush(Color.FromArgb(255, (int)(255.0 - (255.0 * ((RealGunEnergy - (MaxRealEnergy / 2.0)) / (MaxRealEnergy / 2.0)))), 255, (int)(255.0 * ((RealGunEnergy - (MaxRealEnergy / 2.0)) / (MaxRealEnergy / 2.0)))));
                        myBrush = new SolidBrush(Color.FromArgb(255, (int)(255.0 - (255.0 * ((RealGunEnergy - (MaxRealEnergy / 2.0)) / (MaxRealEnergy / 2.0)))), (int)(255.0 - (255.0 * ((RealGunEnergy - (MaxRealEnergy / 2.0)) / (MaxRealEnergy / 2.0)))), (int)(255.0 * ((RealGunEnergy - (MaxRealEnergy / 2.0)) / (MaxRealEnergy / 2.0)))));
                    }
                    //Supergun brush (so can use here if going super)
                    SuperGunBrush = new SolidBrush(Color.FromArgb(255, 255, PowerGunColorComponent, 0));
                    //Console.WriteLine("GunX = " + Gun.XPos.ToString());

                    if (!boolIsSuperGun)
                    {
                        graphics.FillRectangle(myBrush, Gun.XPos, (Gun.YPos + Gun.Height - (int)(1.0 * Gun.Height * (1.0 * RealGunEnergy / (1.0 * MaxRealEnergy)))), Gun.Width, (int)(Gun.Height * (1.0 * RealGunEnergy / (1.0 * MaxRealEnergy))));
                    }
                    else
                    {
                        graphics.FillRectangle(SuperGunBrush, Gun.XPos, (Gun.YPos + Gun.Height - (int)(1.0 * Gun.Height * (1.0 * RealGunEnergy / (1.0 * MaxRealEnergy)))), Gun.Width, (int)(Gun.Height * (1.0 * RealGunEnergy / (1.0 * MaxRealEnergy))));
                    }
                    //EDGES
                    //graphics.DrawRectangle(new Pen(Brushes.Blue, 2), Gun.XPos, Gun.YPos, Gun.Width, Gun.Height);
                    //graphics.DrawRectangle(new Pen(Brushes.DarkBlue, 1), Gun.XPos, Gun.YPos, Gun.Width, Gun.Height);

                    //HEALTH
                    if (PlayerHealth < (PlayerMaxHealth / 2))
                    {
                        myBrush = new SolidBrush(Color.FromArgb(255, 255, (int)(255.0 * ((2.0 * PlayerHealth) / PlayerMaxHealth)), 0));
                    }
                    else
                    {

                        myBrush = new SolidBrush(Color.FromArgb(255, (int)(255.0 - (255.0 * ((PlayerHealth - (PlayerMaxHealth / 2.0)) / (PlayerMaxHealth / 2.0)))), 255, 0));
                    }

                    // Console.WriteLine("HealthX = " + Health.XPos.ToString());

                    graphics.FillRectangle(myBrush, Health.XPos, Health.YPos + Health.Height - (int)(1.0 * Health.Height * (1.0 * PlayerHealth / (1.0 * PlayerMaxHealth))), Health.Width, (int)(Health.Height * (1.0 * PlayerHealth / (1.0 * PlayerMaxHealth))));
                    //EDGES
                    //graphics.DrawRectangle(new Pen(Brushes.Blue, 2), Health.XPos, Health.YPos, Health.Width, Health.Height);
                    //graphics.DrawRectangle(new Pen(Brushes.DarkBlue, 1), Health.XPos, Health.YPos, Health.Width, Health.Height);

                    //SHIELD
                    myBrush = new SolidBrush(Color.FromArgb(255, 255, (int)(255.0 * ((PlayerShield) / PlayerMaxShield)), 0));

                    graphics.FillRectangle(Brushes.Black, Shield.XPos, Shield.YPos + 1, Shield.Width, Shield.Height);
                    graphics.FillRectangle(myBrush, Shield.XPos, Shield.YPos + Shield.Height - (int)(1.0 * Shield.Height * (1.0 * PlayerShield / (1.0 * PlayerMaxShield))), Shield.Width, (int)(Shield.Height * (1.0 * PlayerShield / (1.0 * PlayerMaxShield))));

                    //EDGES
                    //graphics.DrawRectangle(new Pen(Brushes.Blue, 2), Shield.XPos, Shield.YPos, Shield.Width, Shield.Height);
                    //graphics.DrawRectangle(new Pen(Brushes.DarkBlue, 1), Shield.XPos, Shield.YPos, Shield.Width, Shield.Height);

                    //TEST The frame times etc
                    //==================================
                    //graphics.DrawString(string.Format("GAME_TotalTime = {0}\nGAME_TotalDistance = {1}\nGAME_CurrentTime = {2}\nGAME_CurrentDistance = {3}\nStage: {4}\nNext Stage at Distance {5}\nDistance To Farm: {6}\nEndGame {7}", GAME_TotalTime, GAME_TotalDistance, GAME_CurrentTime, GAME_CurrentDistance, GAME_CurrentStage, stage_Distance_Values[GAME_CurrentStage], GAME_CurrentPSuedoDistanceLeft, GAME_End)
                    //    , new Font(FontFamily.GenericSansSerif, 10.0f), Brushes.White, new Point(10, 10));

                    //==================================
                    //TEST
                    //graphics.FillRectangle(Brushes.White, 0, 0, GAMEWIDTH/2, GAMEHEIGHT);

                    //======================================================



                    //Drawing the super gun icons
                    //======================================================

                    graphics.FillRectangle(Brushes.Black, 37, 464, 20, 20);
                    //COpied above so can use for fun power when going super
                    //SuperGunBrush = new SolidBrush(Color.FromArgb(255,255,PowerGunColorComponent,0));

                    for (int w = 0; w < 4; w++)
                    {
                        if (PlayerNumberSuperBoost > w)
                        {
                            switch (w)
                            {
                                case 0:
                                    graphics.FillRectangle(SuperGunBrush, 37, 464, 10, 10);
                                    break;
                                case 1:
                                    graphics.FillRectangle(SuperGunBrush, 46, 464, 10, 10);
                                    break;
                                case 2:
                                    graphics.FillRectangle(SuperGunBrush, 37, 473, 10, 10);
                                    break;
                                case 3:
                                    graphics.FillRectangle(SuperGunBrush, 46, 473, 10, 10);
                                    break;
                            }
                        }
                    }







                    //DRAWING THE INTERFACE

                    //Draw Bottom Bar
                    graphics.DrawImage(bmpBottomBar, 0, GAMEHEIGHT, GAMEWIDTH, BOTTOMBARHEIGHT);
                    //graphics.DrawLine(Pens.White, 0, GAMEHEIGHT, GAMEWIDTH, GAMEHEIGHT);
                    graphics.DrawString("WEAPONS  +++", fontBottomBorderSetText, Brushes.Black, new Point(60, GAMEHEIGHT + BOTTOMBARHEIGHT - 30));
                    graphics.DrawString("HULL STRENGTH -----", fontBottomBorderSetText, Brushes.Black, new Point(GAMEWIDTH - 110, GAMEHEIGHT + BOTTOMBARHEIGHT - 42));
                    graphics.DrawString("SHIELD ENERGY --", fontBottomBorderSetText, Brushes.Black, new Point(GAMEWIDTH - 110, GAMEHEIGHT + BOTTOMBARHEIGHT - 20));

                    graphics.DrawString("S: " + (100.0 * PlayerShield / PlayerMaxShield).ToString("0") + "%"
                        , fontBottomBorder, Brushes.Green, GAMEWIDTH - 129
                        , GAMEHEIGHT + BOTTOMBARHEIGHT - 33);

                    graphics.DrawString("| H: " + (100.0 * PlayerHealth / PlayerMaxHealth).ToString("0") + "%"
                      , fontBottomBorder, Brushes.Green, GAMEWIDTH - 91
                      , GAMEHEIGHT + BOTTOMBARHEIGHT - 33);

                    //GUN TYPE MONITOR
                    if (PlayerALIVE)
                    {

                        switch (playerGunType)
                        {
                            case GunType.SINGLE:
                                graphics.DrawString(GunType.SINGLE.ToString()
                                , fontBottomBorder, Brushes.Green, 90 - (graphics.MeasureString(GunType.SINGLE.ToString(), fontBottomBorder).Width / 2)
                                , GAMEHEIGHT + BOTTOMBARHEIGHT - 21);
                                break;
                            case GunType.DOUBLE:
                                graphics.DrawString(GunType.DOUBLE.ToString()
                                , fontBottomBorder, Brushes.Green, 90 - (graphics.MeasureString(GunType.DOUBLE.ToString(), fontBottomBorder).Width / 2)
                                , GAMEHEIGHT + BOTTOMBARHEIGHT - 21);
                                break;
                            case GunType.TRIPLE:
                                graphics.DrawString(GunType.TRIPLE.ToString()
                                , fontBottomBorder, Brushes.Green, 90 - (graphics.MeasureString(GunType.TRIPLE.ToString(), fontBottomBorder).Width / 2)
                                , GAMEHEIGHT + BOTTOMBARHEIGHT - 21);
                                break;
                        }
                    }
                    else
                    {
                        graphics.DrawString("------------"
                               , fontBottomBorder, Brushes.Green, 90 - (graphics.MeasureString("------------", fontBottomBorder).Width / 2)
                               , GAMEHEIGHT + BOTTOMBARHEIGHT - 22);
                    }

                    //GUN POWER MONITOR
                    if (PlayerALIVE)
                    {

                        switch (playerPowerLevel)
                        {
                            case BLUE:
                                graphics.DrawString("LOWPOWER"
                                , fontBottomBorder, Brushes.Green, 90 - (graphics.MeasureString("LOWPOWER", fontBottomBorder).Width / 2)
                                , GAMEHEIGHT + BOTTOMBARHEIGHT - 44);
                                break;
                            case RED:
                                graphics.DrawString("HIPOWER"
                                , fontBottomBorder, Brushes.Green, 90 - (graphics.MeasureString("HIPOWER", fontBottomBorder).Width / 2)
                                , GAMEHEIGHT + BOTTOMBARHEIGHT - 44);
                                break;
                            case YELLOW:
                                graphics.DrawString("SUPER:" + ((1.0 * (TimeOfSuperGunMS - TimeCountSuperGun)) / 1000.0).ToString("0") + "s"
                                , fontBottomBorder, Brushes.Green, 90 - (graphics.MeasureString("SUPER:" + ((1.0 * (TimeOfSuperGunMS - TimeCountSuperGun)) / 1000.0).ToString("0") + "s"
                                , fontBottomBorder).Width / 2)
                                , GAMEHEIGHT + BOTTOMBARHEIGHT - 44);
                                break;
                        }
                    }
                    else
                    {
                        graphics.DrawString("------------"
                               , fontBottomBorder, Brushes.Green, 90 - (graphics.MeasureString("------------", fontBottomBorder).Width / 2)
                               , GAMEHEIGHT + BOTTOMBARHEIGHT - 45);
                    }





                    //Draw Top Bar
                    graphics.DrawImage(bmpTopBar, 0, 0, GAMEWIDTH, TOPBARHEIGHT);
                    //graphics.FillRectangle(Brushes.Black, 0, 0, GAMEWIDTH, TOPBARHEIGHT);
                    //graphics.DrawLine(Pens.Gray, 0, TOPBARHEIGHT, GAMEWIDTH, TOPBARHEIGHT);
                    //graphics.DrawLine(Pens.Gray, 0, TOPBARHEIGHT - 1, GAMEWIDTH, TOPBARHEIGHT - 1);
                    //graphics.DrawLine(Pens.Gray, 0,0, GAMEWIDTH, 0);

                    //WRITE IN THE TOP BAR TEXT
                    if (!GAME_Over)
                    {
                        //Text
                        graphics.DrawString("SCORE: " + PlayerScore.ToString("#,###0"), fontTopBorder, Brushes.Red, new Point((int)(GAMEWIDTH - 15 - graphics.MeasureString("SCORE: " + PlayerScore.ToString("#,###0"), fontTopBorder).Width), 14));
                        graphics.DrawString(FPS.ToString("#,###0") + " fps", fontTopBorder, Brushes.Red, new Point((int)(GAMEWIDTH - 16 - graphics.MeasureString("" + FPS.ToString("#,###0") + " fps", fontTopBorder).Width), 27));

                        graphics.DrawString("DISTANCE TO CORE: " + GAME_CurrentPSuedoDistanceLeft.ToString("#,###0") + "mkm", fontTopBorder, Brushes.Red, new Point(14, 14));

                        intTemp2 = (GAME_TotalTime - GAME_CurrentTime) / 1000;
                        //If close to destruction lets addin a warning!
                        if ((intTemp2 < 20) && (PlayerALIVE))
                        {
                            if (((numScreenMessages < MaxNumFlashingScreenMessages)) && (!FlashingTextDisplay.boolIsTimeLeft))
                            {
                                FlashingTextDisplay.boolIsTimeLeft = true;
                                ScreenMessages[numScreenMessages] = new FlashingTextDisplay(TimeLeftx, TimeLefty, "WARNING - SHIP DESTRUCTION IMMINENT"
                                    , speedTimeLeft, timeTimeLeft, ref fontTimeLeft, ref brushTimeLeft, true, 3);
                                numScreenMessages++;
                            }
                        }

                        if (intTemp2 < 0) intTemp2 = 0; //Ensure no negative time!
                        graphics.DrawString("TIME TO DESTRUCT: " + intTemp2.ToString() + "s", fontTopBorder, Brushes.Red, new Point(14, 27));
                    }
                    else
                    {//IF GAME OVER IS TRUE, DO THE FLASHING TEXT

                        if (GAMEOVERFLASH)
                        {
                            //Draw the Flashing Countdown Text
                            textGAMEOVERFlashCount += textGAMEOVERFlashSpeed * timeamount;
                            if (textGAMEOVERFlashCount > 1.0)
                            {
                                //reset
                                textGAMEOVERFlashCount = 0.0;
                                //Switch if view text or not
                                if (textGODisplay) textGODisplay = false;
                                else textGODisplay = true;

                            }

                            if (textGODisplay)
                            {
                                graphics.DrawString("GAMEOVER - SCORE: " + PlayerScore.ToString("#,###0"), fontGAMEOVER, Brushes.Red, new Point((int)(GAMEWIDTH / 2 - (graphics.MeasureString("GAMEOVER - SCORE: " + PlayerScore.ToString("#,###0"), fontGAMEOVER).Width / 2)), 19));
                            }
                        }
                        else
                        {
                            countgameoverFade += goFadeDirection * gameoverFadeSpeed * timeamount;
                            if (countgameoverFade > 255.0)
                            {
                                countgameoverFade = 255.0;
                                goFadeDirection = -1;
                            }
                            if (countgameoverFade < 0.0)
                            {
                                countgameoverFade = 0.0;
                                goFadeDirection = +1;
                            }

                            gameoverBrush = new SolidBrush(Color.FromArgb(255, (int)countgameoverFade, 0, 0));
                            graphics.DrawString("GAMEOVER - SCORE: " + PlayerScore.ToString("#,###0"), fontGAMEOVER, gameoverBrush, new Point((int)(GAMEWIDTH / 2 - (graphics.MeasureString("GAMEOVER - SCORE: " + PlayerScore.ToString("#,###0"), fontGAMEOVER).Width / 2)), 19));
                        }
                    }



                    if (GAME_Paused)
                    {
                        SolidBrush myBrush2 = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
                        graphics.FillRectangle(myBrush2, 0, TOPBARHEIGHT, GAMEWIDTH, GAMEHEIGHT - BOTTOMBARHEIGHT);

                        //Draw the Flashing Countdown Text
                        textPauseFlashCount += textPauseFlashSpeed * timeamount;
                        if (textPauseFlashCount > 1.0)
                        {
                            //reset
                            textPauseFlashCount = 0.0;
                            //Switch if view text or not
                            if (textPauseDisplay) textPauseDisplay = false;
                            else textPauseDisplay = true;

                        }

                        if (textPauseDisplay)
                        {
                            graphics.DrawString("GAME PAUSED", fontPause, Brushes.Red
                                    , new Point((GAMEWIDTH / 2) - (int)(graphics.MeasureString("GAME PAUSED", fontPause).Width / 2), GAMEHEIGHT / 2));
                            graphics.DrawString("P TO CONTINUE", fontPause, Brushes.Red
                                   , new Point((GAMEWIDTH / 2) - (int)(graphics.MeasureString("P TO CONTINUE", fontPause).Width / 2), (GAMEHEIGHT / 2) + 25));
                        }

                    }


                    //THE NAME ENTRY TABLE (SOME OF THIS SHOULD BE IN GAME UPDATE MAYBE< BUT IM TIRED RIGHT NOW)
                    //If its the end of the game, need to draw on either the high score table or name entry page
                    if (GAME_Over)
                    {
                        if ((boolHaveHighScore) && (!boolAtEnd))
                        {
                            if (!boolFinishedGratingOpenAnitmation)
                            {
                                graphics.DrawImage(bmpGrating, gratingX - (int)((bmpGrating.Width * countGratingOpen) / 2)
                                    , gratingY - (int)((bmpGrating.Height * countGratingOpen) / 2), (int)(bmpGrating.Width * countGratingOpen)
                                    , (int)(bmpGrating.Height * countGratingOpen));
                            }

                            else
                            {
                                //Save the multiply at 100% and draw normally
                                graphics.DrawImage(bmpGrating, gratingX - (bmpGrating.Width / 2)
                                  , gratingY - (bmpGrating.Height / 2), bmpGrating.Width
                                  , bmpGrating.Height);


                                //WRITE TEXT
                                graphics.DrawString("New High Score!", fontEnterName, Brushes.Cyan, new Point((GAMEWIDTH / 2) -
                                                (int)(graphics.MeasureString("New High Score!", fontEnterName).Width / 2), (GAMEHEIGHT / 2) - 37));

                                graphics.DrawString(Highscoretable.ChangeIntPositionToString(ref highscorePosition), fontEnterName, Brushes.Yellow, new Point((GAMEWIDTH / 2) -
                                                (int)(graphics.MeasureString(Highscoretable.ChangeIntPositionToString(ref highscorePosition), fontEnterName).Width / 2), (GAMEHEIGHT / 2) - 17));

                                graphics.DrawString("Enter Name", fontEnterName, Brushes.Cyan, new Point((GAMEWIDTH / 2) -
                                                (int)(graphics.MeasureString("Enter Name", fontEnterName).Width / 2), (GAMEHEIGHT / 2) + 3));

                                //Draw a square for text
                                graphics.FillRectangle(Brushes.Black, (GAMEWIDTH / 2) - 2 - (int)(graphics.MeasureString("XXXXXXXXX", fontEnterName).Width / 2)
                                    , (GAMEHEIGHT / 2) + 23
                                    , (int)(graphics.MeasureString("XXXXXXXXX", fontEnterName).Width + 4)
                                    , (int)(graphics.MeasureString("XXXXXXXXX", fontEnterName).Height + 2));

                                graphics.DrawRectangle(Pens.DarkGray, (GAMEWIDTH / 2) - 2 - (int)(graphics.MeasureString("XXXXXXXXX", fontEnterName).Width / 2)
                              , (GAMEHEIGHT / 2) + 23
                              , (int)(graphics.MeasureString("XXXXXXXXX", fontEnterName).Width + 4)
                              , (int)(graphics.MeasureString("XXXXXXXXX", fontEnterName).Height + 2));

                                graphics.DrawString(highscoreNAME, fontEnterName, Brushes.Red, new Point((GAMEWIDTH / 2) -
                                                (int)(graphics.MeasureString(highscoreNAME, fontEnterName).Width / 2), (GAMEHEIGHT / 2) + 23));
                            }
                        }

                        if (boolAtEnd)
                        {
                            //High Score Table
                            DrawHighScoreTable(true, boolHaveHighScore);

                            //Draw the Flashing Countdown Text
                            textRetryFlashCount += textRetryFlashSpeed * timeamount;
                            if (textRetryFlashCount > 1.0)
                            {
                                //reset
                                textRetryFlashCount = 0.0;
                                //Switch if view text or not
                                if (textRetryDisplay) textRetryDisplay = false;
                                else textRetryDisplay = true;

                            }

                            if (textRetryDisplay)
                            {
                                graphics.DrawString("Enter : Retry", fontRetry
                                    , Brushes.Orange, new Point((GAMEWIDTH / 2) - (int)(graphics.MeasureString("Enter : Retry"
                                        , fontRetry).Width / 2), GAMEHEIGHT - 33));
                                graphics.DrawString("Escape : Return To Title", fontRetry
                                  , Brushes.Orange, new Point((GAMEWIDTH / 2) - (int)(graphics.MeasureString("Escape : Return To Title"
                                      , fontRetry).Width / 2), GAMEHEIGHT - 23));
                            }
                            graphics.DrawString("Time Remaining: " + secondsLeftUntilExit.ToString("0"), fontRetry
                                , Brushes.Red, new Point((GAMEWIDTH / 2) - (int)(graphics.MeasureString("Time Remaining: " + secondsLeftUntilExit.ToString("0")
                                    , fontRetry).Width / 2), GAMEHEIGHT - 12));

                        }

                    }

                    if (boolFadingToBlack)
                    {
                        SolidBrush myBrush2 = new SolidBrush(Color.FromArgb(fadeAlphaCount, 0, 0, 0));
                        graphics.FillRectangle(myBrush2, 0, 0, GAMEWIDTH, GAMEHEIGHT + BOTTOMBARHEIGHT);
                        //Console.WriteLine("FADE ALPHA COUNT - " + fadeAlphaCount.ToString() + ", " + doublefadeAlphaCount.ToString("0.0000"));
                    }

                    break;

            }



            //Update last frame time for next time (Used when drawing Player with thrust - correct frame)
            timerLastFrameTime = (int)frameTimer.ElapsedMilliseconds;


            //Force Form Paint
            this.Invalidate();
        }

        //==============================================================


        private void DrawHighScoreTable(bool endgame, bool havescore)
        {
            if (endgame)
            {
                SolidBrush myBrush2 = new SolidBrush(Color.FromArgb(190, 0, 0, 0));
                graphics.FillRectangle(myBrush2, 0, TOPBARHEIGHT, GAMEWIDTH, GAMEHEIGHT - BOTTOMBARHEIGHT);
            }
            //Draw the high score table on the screen
            graphics.DrawImage(bmpHighScoreFrame, HighScoreTableX - (bmpHighScoreFrame.Width / 2)
                , HighScoreTableY - (bmpHighScoreFrame.Height / 2), bmpHighScoreFrame.Width - 3, bmpHighScoreFrame.Height);

            //Write the High scores to the table

            //Rank 
            graphics.DrawString("#", fontHighScoreTable, Brushes.Cyan
                            , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsRankx, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + (2 * hsLineSpacing)));
            //Name
            graphics.DrawString("Name", fontHighScoreTable, Brushes.Cyan
                           , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsNamex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + (2 * hsLineSpacing)));
            //Score
            graphics.DrawString("Score", fontHighScoreTable, Brushes.Cyan
                           , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsScorex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + (2 * hsLineSpacing)));
            //A Line
            graphics.DrawString("------------------------------------", fontHighScoreTable, Brushes.Cyan
                           , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsRankx, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((int)(2.5 * hsLineSpacing))));



            //Top Score gets funky colours
            if (TopScoreColourDirection == 1)
            {
                TopScoreColourCount += timeamount * TopScoreColourRate;
                if (TopScoreColourCount > 255.0)
                {
                    TopScoreColourCount = 255.0;
                    TopScoreColourDirection = -1;
                }
            }
            else
            {
                TopScoreColourCount -= timeamount * TopScoreColourRate;
                if (TopScoreColourCount < 0.0)
                {
                    TopScoreColourCount = 0.0;
                    TopScoreColourDirection = +1;
                }
            }

            myTopScoreBrush = new SolidBrush(Color.FromArgb(255, (int)TopScoreColourCount, (int)(255.0 - TopScoreColourCount), 0));

            //Now write the scores to screen
            for (int i = 0; i < NumberOfHighScoresInTable; i++)
            {
                if (i == 0)
                {
                    if (endgame)
                    {
                        if ((havescore) && (highscorePosition == 1))
                        {
                            graphics.DrawString((i + 1).ToString(), fontHighScoreTable, myTopScoreBrush
                             , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsRankx, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                            //Name
                            graphics.DrawString(HighScoreNames[i], fontHighScoreTable, myTopScoreBrush
                                           , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsNamex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                            //Score
                            graphics.DrawString(HighScoreScores[i].ToString("#,###"), fontHighScoreTable, myTopScoreBrush
                                           , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsScorex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                        }
                        else
                        {
                            graphics.DrawString((i + 1).ToString(), fontHighScoreTable, Brushes.DarkCyan
                                 , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsRankx, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                            //Name
                            graphics.DrawString(HighScoreNames[i], fontHighScoreTable, Brushes.DarkCyan
                                           , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsNamex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                            //Score
                            graphics.DrawString(HighScoreScores[i].ToString("#,###"), fontHighScoreTable, Brushes.DarkCyan
                                           , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsScorex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                        }
                    }
                    else
                    {
                        graphics.DrawString((i + 1).ToString(), fontHighScoreTable, myTopScoreBrush
                              , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsRankx, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                        //Name
                        graphics.DrawString(HighScoreNames[i], fontHighScoreTable, myTopScoreBrush
                                       , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsNamex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                        //Score
                        graphics.DrawString(HighScoreScores[i].ToString("#,###"), fontHighScoreTable, myTopScoreBrush
                                       , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsScorex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                    }
                }

                else
                {
                    if ((havescore) && (highscorePosition == i + 1))
                    {

                        graphics.DrawString((i + 1).ToString(), fontHighScoreTable, myTopScoreBrush
                                  , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsRankx, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                        //Name
                        graphics.DrawString(HighScoreNames[i], fontHighScoreTable, myTopScoreBrush
                                       , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsNamex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                        //Score
                        graphics.DrawString(HighScoreScores[i].ToString("#,###"), fontHighScoreTable, myTopScoreBrush
                                       , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsScorex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                    }
                    else
                    {
                        graphics.DrawString((i + 1).ToString(), fontHighScoreTable, Brushes.DarkCyan
                               , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsRankx, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                        //Name
                        graphics.DrawString(HighScoreNames[i], fontHighScoreTable, Brushes.DarkCyan
                                       , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsNamex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                        //Score
                        graphics.DrawString(HighScoreScores[i].ToString("#,###"), fontHighScoreTable, Brushes.DarkCyan
                                       , new Point((HighScoreTableX - (bmpHighScoreFrame.Width / 2)) + hsScorex, hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2) + ((3 + i) * hsLineSpacing)));
                    }
                }
            }
        }

        //==============================================================



        //Paint the Form by copying across the backbuffer
        private void frmSuitShoot_Paint(object sender, PaintEventArgs e)
        {
            graphics = e.Graphics;
            graphics.DrawImage(bmpBackBuffer, 0, 0, GAMEWIDTH, GAMEHEIGHT + BOTTOMBARHEIGHT);
        }


        //Input Keys
        //========================================
        private void frmSuitShoot_KeyDown(object sender, KeyEventArgs e)
        {
            //On End Game
            //Sets whether we retry or not!
            if (boolAtEnd)
            {
                if (!boolEntryMade)
                {
                    if ((e.KeyCode == Keys.Escape) || (e.KeyCode == Keys.Q))
                    {
                        boolJustHitGameFinalEnd = true;
                        GAME_End = true;
                        boolretry = false;
                        boolEntryMade = true; //ensures cannot reselect!
                    }

                    if (e.KeyCode == Keys.Enter)
                    {
                        boolJustHitGameFinalEnd = true;
                        GAME_End = true;
                        boolretry = true;
                        boolEntryMade = true; //ensures cannot reselect!
                    }
                }
            }

            //ON ANY KEY PRESS FROM HIGH SCORE WILL EXIT
            if ((numCurrentMenu == menuHIGHSCORES) || (numCurrentMenu == menuGAME))
            {
                boolLeavingScreen = true; //Activates the leaving thing
            }

            //When keys are pressed
            if (e.KeyCode == Keys.Right) RIGHT = true;
            if (e.KeyCode == Keys.Left) LEFT = true;
            if (e.KeyCode == Keys.Up)
            {
                THRUST = true; /*System.Diagnostics.Debug.WriteLine("DOWN");*/
                if (PROGRAM_State == PROGRAM_STATE.MENU)
                {
                    numOptionSelected--;
                    if (numOptionSelected < 0)
                    {
                        //Max to max menu option
                        switch (numCurrentMenu)
                        {
                            case menuMAIN:
                                numOptionSelected = 2;
                                break;
                            case menuHIGHSCORES:
                                numOptionSelected = 0;
                                break;
                            case menuEXIT:
                                numOptionSelected = 0;
                                break;
                            case menuGAME:
                                numOptionSelected = 0;
                                break;
                        }
                    }
                }
            }
            if (e.KeyCode == Keys.Down)
            {
                if (PROGRAM_State == PROGRAM_STATE.MENU)
                {
                    numOptionSelected++;

                    //Max to max menu option
                    switch (numCurrentMenu)
                    {
                        case menuMAIN:
                            if (numOptionSelected > 2) numOptionSelected = 0;
                            break;
                        case menuHIGHSCORES:
                            if (numOptionSelected > 0) numOptionSelected = 0;
                            break;
                        case menuEXIT:
                            if (numOptionSelected > 0) numOptionSelected = 0;
                            break;
                        case menuGAME:
                            if (numOptionSelected > 0) numOptionSelected = 0;
                            break;
                    }

                }
            }


            if (e.KeyCode == Keys.Enter)
            {
                //Menu Selection
                if (PROGRAM_State == PROGRAM_STATE.MENU)
                {

                    //Depends on the menu
                    switch (numCurrentMenu)
                    {
                        case menuMAIN:
                            switch (numOptionSelected)
                            {
                                case 0: //START
                                    boolMovingToStart = true;
                                    fadeDirection = OUT;
                                    fadeAlphaCount = 0;
                                    doublefadeAlphaCount = 0.0;
                                    boolFadingToBlack = true;
                                    boolFadeComplete = false;
                                    break;
                                case 1: //HIGH SCORE
                                    numCurrentMenu = menuHIGHSCORES;
                                    boolTransistionComplete = false;
                                    boolLeavingScreen = false;
                                    boolTableInComplete = false;
                                    boolMainMenuNeedsOptionsAnimation = false; //Reseting this :)

                                    //This is true when a transistion is finished
                                    break;
                                case 2: //EXIT
                                    //Make this variable false so that can be read from frmPokerPalLite so as knows whether to open another form or not
                                    //At the moment there is no extra **** when hit exit, just straight quit
                                    running = false; //end the loop
                                    ALIVE = false;
                                    this.Dispose();
                                    break;
                            }
                            break;

                        case menuHIGHSCORES:

                            break;
                        case menuEXIT:

                            break;
                        case menuGAME:

                            break;
                    }
                }

            }


            if (e.KeyCode == Keys.Space) FIRE = true;
            if (e.KeyCode == Keys.A) SUPERGUN = true;

            //Test
            if (e.KeyCode == Keys.Escape)
            {
                for (int i = 0; i < numEnemies; i++)
                {
                    EnemySuits[i].JUSTDIE = true;
                    EnemySuits[i].ISALIVE = false;
                }
            }
        }

        private void frmSuitShoot_KeyUp(object sender, KeyEventArgs e)
        {
            //When keys are pressed
            if (e.KeyCode == Keys.Right) RIGHT = false;
            if (e.KeyCode == Keys.Left) LEFT = false;
            if (e.KeyCode == Keys.Up) { THRUST = false; /*System.Diagnostics.Debug.WriteLine("UP");*/ }
            if (e.KeyCode == Keys.Space) FIRE = false;

            if (e.KeyCode == Keys.A) SUPERGUN = false;

            //Checking for deletion or completion in name entering
            if ((boolHaveHighScore) && (!boolNameComplete))
            {
                if (e.KeyCode == Keys.Back)
                {
                    if (highscoreNAME.Length > 1)
                    {
                        highscoreNAME = highscoreNAME.Remove(highscoreNAME.Length - 2, 2); //Trim the name string (deleting two so as to remove the delete sign char)
                        Console.WriteLine(highscoreNAME);
                    }
                }

                if ((e.KeyCode == Keys.Enter) && (highscoreNAME.Length > 0))
                {
                    boolNameComplete = true; //we are done entering names
                    if (boolLastPressWorked) highscoreNAME = highscoreNAME.Remove(highscoreNAME.Length - 1, 1); //Remove the effect of the enter sign
                    Console.WriteLine(highscoreNAME + " AT THE END, Length ");
                }

                //Ensure no spaces
                if ((e.KeyCode == Keys.Space) && (highscoreNAME.Length > 0))
                {
                    highscoreNAME = highscoreNAME.Remove(highscoreNAME.Length - 1, 1); //Remove the effect of the Space
                }
            }
        }
        //========================================

        //Calculating the Input
        //========================================
        private void Input()
        {
            //ONLY TAKE INPUT IF PLAYER IS ALIVE
            if (PlayerALIVE)
            {

                //Super Gun
                if (SUPERGUN)
                {
                    if ((!boolIsSuperGun) && (PlayerNumberSuperBoost > 0))
                    {
                        boolIsSuperGun = true;
                        PlayerNumberSuperBoost--;
                        TimeCountSuperGun = 0; //reset timer
                        //Ensure power level is on YELLOW
                        playerPowerLevel = YELLOW;
                    }
                }

                //Take the input and work it all out
                //Make sure not both together
                if ((RIGHT) && (LEFT))
                { //Decelerate
                    PlayerXSpeed = PlayerXSpeed / (1.0 + (HorizontalBrakingFactor * frameTIME));
                }
                else
                {
                    if (RIGHT) PlayerXSpeed += (PlayerXAcceleration * frameTIME);
                    if (LEFT) PlayerXSpeed -= (PlayerXAcceleration * frameTIME);
                }

                if ((!RIGHT) && (!LEFT)) PlayerXSpeed = PlayerXSpeed / (1.0 + (HorizontalBrakingFactor * frameTIME));

                PlayerX += (PlayerXSpeed * frameTIME);

                //Limit the speed
                if (PlayerXSpeed < 0)
                {
                    if (PlayerXSpeed < -HorizontalMaxSpeed) PlayerXSpeed = -HorizontalMaxSpeed;
                }
                else
                {
                    if (PlayerXSpeed > HorizontalMaxSpeed) PlayerXSpeed = HorizontalMaxSpeed;
                }


                //Make Sure not moving to far
                if (PlayerX < ((ShipWidth / 2) + 1))
                {
                    PlayerX = (ShipWidth / 2) + 1; //One is for the integer rounding, not needed the other way as rounding in same direction
                    PlayerXSpeed = -PlayerXSpeed / 2; //Smash to a stop at the wall
                }
                if (PlayerX > ((GAMEWIDTH - FormEdgeBar) - (ShipWidth / 2)))
                {
                    PlayerX = ((GAMEWIDTH - FormEdgeBar) - (ShipWidth / 2));
                    PlayerXSpeed = -PlayerXSpeed / 2; //Smash to a stop at the wall
                }

                //Work out if firing
                if (FIRE)
                {
                    switch (playerGunType)
                    {
                        case GunType.TRIPLE:

                            if (numPBullets < (MaxnumberOfPbullets - 3))
                            {
                                //bulletTImeCount += frameTIME; //Done in main code so dont have 'charge' up each time
                                if (bulletTImeCount > (TimeBetweenBullets[playerPowerLevel]
                                    + ((TimeBetweenBullets[playerPowerLevel] * EnergySlowDownMultiple) * (1.0 - (RealGunEnergy / MaxRealEnergy)))))
                                {
                                    bulletTImeCount = 0;

                                    //Fire A Bullet and use up energy
                                    RealGunEnergy -= BulletEnergyCost[playerPowerLevel];
                                    if (RealGunEnergy < 1) RealGunEnergy = 1;

                                    if (CONSTANTBULLETSPEED)
                                    {
                                        PlayerBullets[numPBullets] = new Bullet(PlayerX, PlayerY - (bmpShip.Height / 2), 0, speedBullet, playerPowerLevel);
                                        PlayerBullets[numPBullets + 1] = new Bullet(PlayerX - 8, PlayerY, 0, speedBullet, playerPowerLevel);
                                        PlayerBullets[numPBullets + 2] = new Bullet(PlayerX + 8, PlayerY, 0, speedBullet, playerPowerLevel);
                                    }
                                    else
                                    {
                                        PlayerBullets[numPBullets] = new Bullet(PlayerX, PlayerY - (bmpShip.Height / 2), 0, speedBullet - PlayerYSpeed, playerPowerLevel);
                                        PlayerBullets[numPBullets + 1] = new Bullet(PlayerX - 8, PlayerY, 0, speedBullet - PlayerYSpeed, playerPowerLevel);
                                        PlayerBullets[numPBullets + 2] = new Bullet(PlayerX + 8, PlayerY, 0, speedBullet - PlayerYSpeed, playerPowerLevel);
                                    }

                                    numPBullets += 3;
                                }
                            }
                            break;

                        case GunType.DOUBLE:

                            if (numPBullets < (MaxnumberOfPbullets - 2))
                            {
                                //bulletTImeCount += frameTIME; //Done in main code so dont have 'charge' up each time
                                if (bulletTImeCount > (TimeBetweenBullets[playerPowerLevel]
                                 + ((TimeBetweenBullets[playerPowerLevel] * EnergySlowDownMultiple) * (1 - (RealGunEnergy / MaxRealEnergy)))))
                                {
                                    //Fire A Bullet and use up energy
                                    RealGunEnergy -= BulletEnergyCost[playerPowerLevel];
                                    if (RealGunEnergy < 1) RealGunEnergy = 1; //not going to let it hit 0 for rectangle drawing

                                    bulletTImeCount = 0;
                                    if (CONSTANTBULLETSPEED)
                                    {

                                        PlayerBullets[numPBullets] = new Bullet(PlayerX - 4, PlayerY - 5, 0, speedBullet, playerPowerLevel);
                                        PlayerBullets[numPBullets + 1] = new Bullet(PlayerX + 4, PlayerY - 5, 0, speedBullet, playerPowerLevel);
                                    }
                                    else
                                    {

                                        PlayerBullets[numPBullets] = new Bullet(PlayerX - 4, PlayerY - 5, 0, speedBullet - PlayerYSpeed, playerPowerLevel);
                                        PlayerBullets[numPBullets + 1] = new Bullet(PlayerX + 4, PlayerY - 5, 0, speedBullet - PlayerYSpeed, playerPowerLevel);
                                    }

                                    numPBullets += 2;
                                }
                            }
                            break;

                        case GunType.SINGLE:
                            if (numPBullets < MaxnumberOfPbullets)
                            {
                                //bulletTImeCount += frameTIME; //Done in main code so dont have 'charge' up each time
                                if (bulletTImeCount > (TimeBetweenBullets[playerPowerLevel]
                                     + ((TimeBetweenBullets[playerPowerLevel] * EnergySlowDownMultiple) * (1 - (RealGunEnergy / MaxRealEnergy)))))
                                {
                                    //Fire A Bullet and use up energy
                                    RealGunEnergy -= BulletEnergyCost[playerPowerLevel];
                                    if (RealGunEnergy < 1) RealGunEnergy = 1;

                                    bulletTImeCount = 0;
                                    if (CONSTANTBULLETSPEED)
                                        PlayerBullets[numPBullets] = new Bullet(PlayerX, PlayerY - (bmpShip.Height / 2), 0, speedBullet, playerPowerLevel);
                                    else
                                        PlayerBullets[numPBullets] = new Bullet(PlayerX, PlayerY - (bmpShip.Height / 2), 0, speedBullet - PlayerYSpeed, playerPowerLevel);

                                    numPBullets++;
                                }
                            }
                            break;
                    }
                    if (boolIsSuperGun) RealGunEnergy = MaxRealEnergy; //if super gun then energy is max!
                }

                if (THRUST)
                {
                    //So do the acceleration
                    PlayerYSpeed += YAcc * frameTIME;
                    //PlayerYSpeed += YAcc * frameTIME * (1.0 - (PlayerYSpeed/(2.0*MaxYSpeed)));
                    if (PlayerYSpeed > MaxYSpeed) PlayerYSpeed = MaxYSpeed;
                }
                else
                {
                    //Do the deceleration
                    //Linear
                    /*
                    PlayerYSpeed -= YDec;
                    if (PlayerYSpeed < 0) PlayerYSpeed = 0;
                     */

                    //Curved
                    //PlayerYSpeed = PlayerYSpeed / (1 + (ShipBrakingFactor * frameTIME));
                    //Do Linear bit to hurry the stopping up if near 0
                    PlayerYSpeed -= YAcc * frameTIME;
                    //PlayerYSpeed -= YAcc * frameTIME * (1.0 - (PlayerYSpeed / (2.0 * MaxYSpeed)));
                    //PlayerYSpeed -= YDec;
                    if (PlayerYSpeed < 0) PlayerYSpeed = 0;
                }


            }
            else
            {
                //When Dead Slow down craft/vision speed (Same as above)
                //Curved
                PlayerYSpeed = PlayerYSpeed / (1 + (ShipBrakingFactor * frameTIME));
                //Do Linear bit to hurry the stopping up if near 0
                PlayerYSpeed -= YDec;
                if (PlayerYSpeed < 0) PlayerYSpeed = 0;
            }
        }

        private void frmSuitShoot_Shown(object sender, EventArgs e)
        {
            running = true;
            GameLoop();

        }

        private void frmSuitShoot_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == 'i') SP.Play();
            
            if ((!GAME_Over) && (PROGRAM_State == PROGRAM_STATE.GAME) && (!boolFadingToBlack))
            {
                if (e.KeyChar == 'p')
                {
                    if (GAME_Paused) GAME_Paused = false;
                    else GAME_Paused = true;
                }
            }

            //If hit q go to main menu
            if ((PROGRAM_State == PROGRAM_STATE.TITLESCREEN) && (e.KeyChar == 'q'))
            {
                ResetMainMenuVariables();
                boolMainMenuNeedsOptionsAnimation = true;
                PROGRAM_State = PROGRAM_STATE.MENU;
            }

            if (e.KeyChar == 'n')
            {
                if (boolAA)
                {
                    boolAA = false;
                }
                else
                {
                    boolAA = true;
                }
            }

            //We are entering in a name, character by character, yay!
            if ((boolHaveHighScore) && (!boolNameComplete) && (boolFinishedGratingOpenAnitmation))
            {
                //Ensure not too many letters
                if (highscoreNAME.Length < maxNumberCharactersInName)
                {
                    boolLastPressWorked = true;
                    highscoreNAME += (char)e.KeyChar;
                    //Take Key Press
                    //Console.WriteLine(highscoreNAME);
                }
                else
                {
                    boolLastPressWorked = false;
                }

            }
            else
            {
                //============================

                //TEST KEYS!!!

                if (e.KeyChar == 't')
                {
                    if (graphics != null)
                    {
                        if (numScreenMessages < MaxNumFlashingScreenMessages)
                        {
                            SolidBrush grey = new SolidBrush(Color.FromArgb(255, 120, 120, 120));
                            ScreenMessages[numScreenMessages] = new FlashingTextDisplay(GAMEWIDTH / 2, GAMEHEIGHT / 2, "**** the ****", 0.01, 1500, ref fontBottomBorder, ref grey, false, 0);
                            numScreenMessages++;

                            Console.WriteLine("{0} mesages", numScreenMessages);
                            for (int i = 0; i < numScreenMessages; i++)
                            {
                                Console.WriteLine(i.ToString() + " is alive? " + ScreenMessages[i].ALIVE.ToString());
                            }
                        }
                    }
                }

                if (e.KeyChar == 'k')
                {
                    if (ExhaustParticle.EXHAUSTFOLLOWSSHIP) ExhaustParticle.EXHAUSTFOLLOWSSHIP = false;
                    else ExhaustParticle.EXHAUSTFOLLOWSSHIP = true;
                }

                if (e.KeyChar == 'o')
                {
                    if (GAME_numPowerups < MaxNumPowerUps)
                    {
                        GAME_PowerUps[GAME_numPowerups] = new PowerUp(GAMEWIDTH / 2, -100, PowerUp.PowerUpType.SUPERWEAPON, 200);
                        GAME_numPowerups++;
                    }

                }

                if (e.KeyChar == 'f')
                {
                    boolFadingToBlack = true;

                    if (fadeDirection == OUT)
                    {
                        fadeDirection = IN;
                        boolFadingToBlack = true;
                        doublefadeAlphaCount = 0.0;
                        boolFadeComplete = false;
                    }
                    else
                    {
                        fadeDirection = OUT;
                        boolFadingToBlack = true;
                        doublefadeAlphaCount = 0.0;
                        boolFadeComplete = false;
                    }
                }

                if (e.KeyChar == 'd') PlayerALIVE = false;
                if (e.KeyChar == 'j') PROGRAM_State = PROGRAM_STATE.TITLESCREEN;
                if (e.KeyChar == 'w') PlayerHealth = 0;
                if (e.KeyChar == 'r')
                {
                    PlayerALIVE = true;
                    playerExplosionFrame = 0;
                }

                if (e.KeyChar == '+')
                {
                    playerPowerLevel++;
                    if (playerPowerLevel > 2) playerPowerLevel = 2;

                }

                if (e.KeyChar == '-')
                {
                    playerPowerLevel--;
                    if (playerPowerLevel < 0) playerPowerLevel = 0;

                }

                if (e.KeyChar == 'q')
                {
                    switch (playerGunType)
                    {
                        case GunType.SINGLE:
                            playerGunType = GunType.DOUBLE;
                            break;
                        case GunType.DOUBLE:
                            playerGunType = GunType.TRIPLE;
                            break;
                        case GunType.TRIPLE:
                            playerGunType = GunType.SINGLE;
                            break;

                    }

                }

                if (e.KeyChar == 'p') boolMoveLevel = true;

            }
        }

        private void frmSuitShoot_MouseMove(object sender, MouseEventArgs e)
        {
            PlayerX = e.X;
            if (e.X > lastmousex)
            {
                /*
                RIGHT = true;
                LEFT = false;
                 */
            }
            if (e.X < lastmousex)
            {
                /*
                LEFT = true;
                RIGHT = false;
                 */
            }

            lastmousex = e.X;
        }

        private void frmSuitShoot_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) FIRE = true;
              if (e.Button == MouseButtons.Right)
            
                THRUST = true; /*System.Diagnostics.Debug.WriteLine("DOWN");*/
        }

        private void frmSuitShoot_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) FIRE = false;
            if (e.Button == MouseButtons.Right)

                THRUST = false; /*System.Diagnostics.Debug.WriteLine("DOWN");*/
        }


    }




    //ENEMY CLASS
    //==========================================
    public class NastySuit
    {
        //Static variables
        public int DistanceOffScreenBeforeDead = 100;
        private int suitTYPE;

        private int frameNumber;

        private double xposition;
        private double yposition;
        private double xspeed;
        private double yspeed;

        private double xacceleration;

        private bool IsAlive;
        private bool JustDie;
        private bool IsDead;

        //Suit Types
        private const int SPADES = 0;
        private const int HEARTS = 1;
        private const int CLUBS = 2;
        private const int DIAMONDS = 3;

        //Screen Dimension
        private int ScreenWidth;
        private int ScreenHeight;

        //Suit Attributes
        private bool boolDoingAction; //So for hearts is start to move in, spades is too fire etc

        public double framecount = 0;

        private System.Diagnostics.Stopwatch suitTimer = new System.Diagnostics.Stopwatch();
        private int timerSinceLastAction = 0;
        private int timeSinceLastBullet = 0;
        private int timeSinceSpadesFlee = 0;


        //AI Variables
        private double hMoveProb;
        private double hMoveSpeed;
        private double hMoveBarrier;
        private double hAccuracey;
        private double sShootRate;
        private double sAvoidanceSpeed;
        private double sAccuracey;
        private double sAcc;
        private double sStateChangeDuration;
        private double sMaxXSpeed;
        private double cMaxSpeed;
        private double cAcc;
        private double cInitialSpeed;
        //private double dSpeed;

        private double noMoveBarrier;

        //Non referenced for suit specific
        private bool clubAttacking = false;
        private int spadesState = 2; //For Stop
        private bool boolspadesJustflee = false; //allows us to set direction when first encounter human
        public static int spadesMinFleeTime = 1200;
        private static int spadeFleeDirection = 0;// (will be + OrderedEnumerableRowCollection - 1)


        //static fast random (one for all the objects)
        public static FastRandom rnd = new FastRandom();
        //static temp double and int to use
        public static double tempdouble = 0.0;
        public static int tempint = 0;
        public static bool tempbool = false;

        private static double UnitX = 0;
        private static double UnitY = 0;
        private static double TriangleHyp = 0;

        //=================================================
        //HARD CODED VARIABLES HERE!
        public static double NOACTIONBARRIERHEARTS = 0.70; // Enemies will not attack on last 25% of screen
        public static double NOACTIONBARRIERSPADES = 0.85; // Enemies will not attack on last 15% of screen
        public static double NOACTIONBARRIERCLUBS = 0.20; // Cannot activte cluibs until 40% of screen
        public static bool USEAGRESSIVETRACKER = false;
        public static double HEARTSDIRECTIONREVERSESPEED = 250.0;
        public static double HEARTSDIRECTIONADDITIONSPEED = 80.0;
        public static bool ELLEGANTAGRESSIVETRACKER = false;
        public static double SPADESCHANCEOFFIRE = 0.99;
        public static double DISTANCEBELOWENEMYTOPLACEBULLET = 15;
        public static double HalfWIDTHOFCLUBVPLAYERXCHECK = 12.0;
        public static double halfWIDTHOFSPADESPLAYERXCHECK = 20.0; // wider this is the more the further away spades will flee from
        public const int LEFT = 0;
        public const int RIGHT = 1;
        public const int STOP = 2;
        public const int FLEE = 3;

        //=================================================



        public NastySuit(int suitType, double Xpos, double Ypos, double Xspeed, double Yspeed, ref int ScreenW, ref int ScreenH,
                                    ref double AttributeOne, ref double AttributeTwo, ref double AttributeThree, ref double AttributeFour,
                                            ref double AttributeFive, ref double AttributeSix, ref bool rndSpeed)
        {
            //Set up the variables
            ScreenHeight = ScreenH;
            ScreenWidth = ScreenW;

            suitTYPE = suitType;
            frameNumber = 0; //0 is normal frame
            xposition = Xpos;
            yposition = Ypos;
            xspeed = Xspeed;
            yspeed = Yspeed;

            IsAlive = true;
            JustDie = false;
            IsDead = false;

            noMoveBarrier = ScreenH * NOACTIONBARRIERHEARTS;

            //set the attributes depending on suit type
            switch (suitType)
            {
                case SPADES:
                    sShootRate = AttributeOne;
                    sAvoidanceSpeed = AttributeTwo;
                    sAccuracey = AttributeThree;
                    sAcc = AttributeFour;
                    sStateChangeDuration = AttributeFive;
                    sMaxXSpeed = AttributeSix;
                    break;

                case HEARTS:
                    hMoveProb = AttributeOne;
                    hMoveSpeed = AttributeTwo; //used as acceleration rate
                    hMoveBarrier = AttributeThree;
                    hAccuracey = AttributeFour; //not used right now 
                    break;
                case CLUBS:
                    cMaxSpeed = AttributeOne;
                    cAcc = AttributeTwo;
                    cInitialSpeed = AttributeThree;
                    yspeed = cInitialSpeed;
                    break;
                case DIAMONDS:
                    if (rndSpeed) yspeed = AttributeOne + ((AttributeTwo - AttributeOne) * rnd.NextDouble()); //NOT REALLY USED ANY MORE I THINK
                    break;
                default:
                    break;
            }

            xacceleration = 0.0;
            boolDoingAction = false;

            //Start the Clock
            suitTimer.Start();

        }

        //Now the AI Update Routines!!
        public void CalculateAI(ref double PLAYERX, ref double PLAYERY, ref double PLAYERXSPEED, ref double FrameTIME,
            ref double timeBetweenFrames, ref bool MoveAfterHit, ref double PLAYERYSPEED, ref Bullet tempBullet, ref double bulletspeedMulti, ref bool boolPlayerAlive)
        {
            //Check if Alive
            if ((!IsAlive) && (JustDie))
            {
                //Runs once per deth
                frameNumber = 1;
                framecount = 0;
                JustDie = false;
            }

            //Update the Timer
            timerSinceLastAction += (int)suitTimer.ElapsedMilliseconds;

            if ((IsAlive) || ((!IsAlive) && (MoveAfterHit))) //Allow to move if either 1. Alive or 2. Dead and Move after Hit is true
            {
                //Now do AI based on actual enemy it is
                switch (suitTYPE)
                {
                    case SPADES:
                        //SPADE AI  
                        timeSinceLastBullet += (int)suitTimer.ElapsedMilliseconds;
                        timeSinceSpadesFlee += (int)suitTimer.ElapsedMilliseconds;


                        //RUN X AXIS MOVEMENT AND AVOIDANCE CODE
                        //run chance of direction change

                        //This utilisation of temp bool is too see if need to do state change
                        //and stopping us doing one if spade is fleeing!
                        tempbool = true;

                        //if fleeing then enough time has passed
                        if (spadesState == 3)
                        {
                            timeSinceSpadesFlee++;
                            tempbool = false;
                            if (timeSinceSpadesFlee > spadesMinFleeTime)
                            {
                                tempbool = true;
                            }
                        }

                        if (tempbool)
                        {
                            if (rnd.NextDouble() > sStateChangeDuration)
                            {
                                //Reset the time since spades flee (from code above), in case
                                timeSinceSpadesFlee = 0;

                                tempbool = false; //quick switch to using tempbool for something else!
                                do
                                {

                                    tempint = rnd.Next(3); //0 to 2 (flee 3 is activated another way)
                                    if (tempint != spadesState)
                                    {
                                        spadesState = tempint;
                                        tempbool = true;
                                    }
                                } while (!tempbool);
                            }
                        }

                        if (boolPlayerAlive)
                        {
                            //Check for fleeing worthyness
                            if (((PLAYERX - this.xposition) < halfWIDTHOFSPADESPLAYERXCHECK) && ((PLAYERX - this.xposition) > -halfWIDTHOFSPADESPLAYERXCHECK))
                            {
                                //Have a hit, club accelerate!
                                spadesState = FLEE;
                                boolspadesJustflee = true;
                                timeSinceSpadesFlee = 0; //reset counter

                            }

                        }
                        //Now if near edges, ensure are going to turn around

                        if (xposition < 10) spadesState = RIGHT;
                        if (xposition > (ScreenWidth - 10)) spadesState = LEFT;

                        //Now we switch the spade state and do what we need to do
                        switch (spadesState)
                        {

                            case LEFT:
                                xspeed = xspeed - sAcc;
                                if (xspeed < -sMaxXSpeed) xspeed = -sMaxXSpeed; //Limit Speed
                                break;

                            case RIGHT:
                                xspeed = xspeed + sAcc;
                                if (xspeed > sMaxXSpeed) xspeed = sMaxXSpeed;
                                break;

                            case STOP:
                                if (Math.Abs((decimal)xspeed) > (decimal)0.01)
                                    xspeed = xspeed / 1.02;
                                else xspeed = 0.0;
                                break;

                            case FLEE:
                                //if just flee then set up where player is
                                if (boolspadesJustflee)
                                {

                                    //Console.WriteLine("Made it Here");
                                    boolspadesJustflee = false;
                                    //go opposite way to player
                                    if (PLAYERX >= xposition) spadeFleeDirection = -1; //go left
                                    else spadeFleeDirection = +1; // go right

                                }

                                //Now update speed
                                xspeed = xspeed + ((1.0 * spadeFleeDirection) * sAcc * sAvoidanceSpeed);
                                if (xspeed < -sMaxXSpeed) xspeed = -sMaxXSpeed; //Limit Speed in both directions
                                if (xspeed > sMaxXSpeed) xspeed = sMaxXSpeed;

                                break;


                        }

                        if (boolPlayerAlive)
                        {
                            //Make them shoot
                            if (timeSinceLastBullet > sShootRate)
                            {
                                //Has Chance to shoot
                                timeSinceLastBullet = 0;

                                //Must not be too far dfown the screen
                                if (this.yposition < (ScreenHeight * NOACTIONBARRIERSPADES))
                                {
                                    if (rnd.NextDouble() > SPADESCHANCEOFFIRE)
                                    {

                                        //Fire
                                        //set up the enemy bullet variables
                                        tempBullet.XPosition = this.xposition;
                                        tempBullet.YPosition = this.yposition + DISTANCEBELOWENEMYTOPLACEBULLET;

                                        //Now work out the firing angle and relative velocities
                                        UnitX = PLAYERX - tempBullet.XPosition;
                                        UnitY = PLAYERY - tempBullet.YPosition;

                                        //need unit vectors in direction to player
                                        TriangleHyp = Math.Sqrt((UnitX * UnitX) + (UnitY * UnitY));
                                        UnitX = UnitX / TriangleHyp;
                                        UnitY = UnitY / TriangleHyp;

                                        //Add in the chance factor
                                        UnitX = UnitX * (1.0 + (((rnd.NextDouble() * sAccuracey) - (sAccuracey / 2.0))));
                                        UnitY = UnitY * (1.0 + (((rnd.NextDouble() * sAccuracey) - (sAccuracey / 2.0))));

                                        //set up speed as as suit so can get relative veolicities easily
                                        tempBullet.YSpeed = UnitY * bulletspeedMulti;
                                        tempBullet.XSpeed = UnitX * bulletspeedMulti;
                                    }
                                }
                            }
                        }

                        //Update Positions
                        yposition += (yspeed * FrameTIME) + (PLAYERYSPEED * FrameTIME);
                        xposition += (xspeed * FrameTIME);

                        timerSinceLastAction = 0;
                        break;

                    case HEARTS:
                        //HEARTS AI

                        //Hearts try to get near the ship, so if below a third of the screen starts to consider moving in
                        //then we play a lottery to see if can get it to start moving in (ensure is far enough dfown screen too)

                        if (boolPlayerAlive) //Only look to track if player is alive
                        {
                            if ((!boolDoingAction) && (!(yposition <= hMoveBarrier)) && (yposition < noMoveBarrier)) //So if not active yet and below the barrier - give a chance for activation
                            {
                                //Console.WriteLine("Got Here");

                                tempdouble = rnd.NextDouble();
                                if (tempdouble > hMoveProb)
                                {
                                    boolDoingAction = true;

                                    if (!USEAGRESSIVETRACKER)
                                    {
                                        //Calculated Path to hit method

                                        tempdouble = ((double)((PLAYERY - this.yposition) / (this.yspeed)));
                                        xacceleration = (2.0 * ((xposition - PLAYERX) / (Math.Pow(tempdouble, 2.0))));

                                        //Add in the chance factor
                                        xacceleration = xacceleration * (1.0 + (((rnd.NextDouble() * hAccuracey) - (hAccuracey / 2.0))));

                                        //Flip the sign (For some reason works this way round, cant be bothered to find out error,
                                        //this is harmonised with other heart move method so can use same speed update line
                                        //so am happy to leave it this way
                                        xacceleration = xacceleration * -1.0;
                                    }
                                }
                            }
                        }

                        //UPDATE MOVEMENT IN X IF ALIVE AND ALREADY ACTIVE
                        if ((boolDoingAction) && (IsAlive == true)) //if alive and active - update movement
                        {

                            if (USEAGRESSIVETRACKER)
                            {

                                if (ELLEGANTAGRESSIVETRACKER)
                                {
                                    //TO DO - SMOOTH ON THE FLY ACC AND DECC OF HEART TO PLAYER X COORD OVER TIME

                                    //!!!!!!!!!!!!!!!!!!!!TO DO !!!!!!!!!!!!!!!!!!!!!!!!!!!!!
                                }
                                else
                                {
                                    //NON ELEGANT AGREEIVE TRACKING
                                    if (PLAYERX <= xposition)
                                    {
                                        if (xspeed < 0)
                                        {
                                            xacceleration = -hMoveSpeed * HEARTSDIRECTIONADDITIONSPEED;
                                        }
                                        else
                                        {
                                            xacceleration = -hMoveSpeed * HEARTSDIRECTIONREVERSESPEED;
                                        }
                                    }
                                    else
                                    {
                                        if (xspeed < 0)
                                        {
                                            xacceleration = hMoveSpeed * HEARTSDIRECTIONREVERSESPEED;
                                        }
                                        else
                                        {
                                            xacceleration = hMoveSpeed * HEARTSDIRECTIONADDITIONSPEED;
                                        }
                                    }
                                }
                            }
                        }



                        //Must make heart swarm towards the player, using calcualted acceleration
                        xspeed += (xacceleration * FrameTIME);

                        //Just update x and y position
                        xposition += (xspeed * FrameTIME); //no adjustment for player speed
                        yposition += (yspeed * FrameTIME) + (PLAYERYSPEED * FrameTIME);
                        timerSinceLastAction = 0;
                        break;

                    case CLUBS:
                        //CLUBS AI

                        //So we see if in attacking mode, if not check for playerx cross over
                        if (clubAttacking)
                        {
                            yspeed += cAcc;
                            if (yspeed > cMaxSpeed) yspeed = cMaxSpeed;
                        }
                        else
                        {
                            if (boolPlayerAlive) //Only attack is player alive
                            {
                                if (this.yposition > (NOACTIONBARRIERCLUBS * ScreenHeight))
                                {
                                    if (((PLAYERX - this.xposition) < HalfWIDTHOFCLUBVPLAYERXCHECK) && ((PLAYERX - this.xposition) > -HalfWIDTHOFCLUBVPLAYERXCHECK))
                                    {
                                        //Have a hit, club accelerate!
                                        clubAttacking = true;
                                    }
                                }
                            }
                        }


                        //Just update y position for now
                        yposition += (yspeed * FrameTIME) + (PLAYERYSPEED * FrameTIME);
                        timerSinceLastAction = 0;
                        break;

                    case DIAMONDS:
                        //DIAMONDS AI
                        //Just update y position for now (and forever hahah! basic basic boring diamonds)
                        yposition += (yspeed * FrameTIME) + (PLAYERYSPEED * FrameTIME);
                        timerSinceLastAction = 0; //Just to make sure int doesnt get too high counting
                        break;
                }
            }

            //Work out frames etc
            if (IsAlive == false)
            {
                framecount += FrameTIME;
                if (framecount > timeBetweenFrames)
                {
                    framecount = 0;
                    frameNumber++;
                    if (frameNumber == 11)//Has reached the end of its life
                    {
                        IsAlive = false;
                        JustDie = false;
                        IsDead = true;
                    }
                }
            }


            //If off the bottom of the screen then totally dead
            if (yposition > (double)(ScreenHeight + DistanceOffScreenBeforeDead))
            {
                //Its all dead
                IsAlive = false;
                JustDie = false;
                IsDead = true;
            }
        }


        //Now the variables accessors
        public double XPosition
        {
            get { return xposition; }
            set { xposition = value; }
        }

        public double YPosition
        {
            get { return yposition; }
            set { yposition = value; }
        }

        public double XSpeed
        {
            get { return xspeed; }
            set { xspeed = value; }
        }
        public double YSpeed
        {
            get { return yspeed; }
            set { yspeed = value; }
        }
        public int SuitType
        {
            get { return suitTYPE; }
            set { suitTYPE = value; }
        }
        public int FrameNumber
        {
            get { return frameNumber; }
            set { frameNumber = value; }
        }
        public bool ISALIVE
        {
            get { return IsAlive; }
            set { IsAlive = value; }
        }
        public bool JUSTDIE
        {
            get { return JustDie; }
            set { JustDie = value; }
        }
        public bool ISDEAD
        {
            get { return IsDead; }
            set { IsDead = value; }
        }

    }


    //==========================================

    //BULLET CLASS
    public class Bullet
    {
        private double x;
        private double y;
        private double xspeed;
        private double yspeed;
        private bool isalive;
        private int colourtype;
        private int hitsleft;

        private const int BLUE = 0;
        private const int RED = 1;
        private const int YELLOW = 2;

        public Bullet(double X, double Y, double Xspeed, double Yspeed, int Colour)
        {
            isalive = true;
            x = X;
            y = Y;
            xspeed = Xspeed;
            yspeed = Yspeed;
            colourtype = Colour;

            switch (Colour)
            {
                case BLUE:
                    hitsleft = 0;
                    break;
                case RED:
                    hitsleft = 1;
                    break;
                case YELLOW:
                    hitsleft = 10; //these never die from hits
                    break;
            }

        }

        public int ColourType
        {
            get { return colourtype; }
            set { colourtype = value; }
        }

        public int HitsLeft
        {
            get { return hitsleft; }
            set { hitsleft = value; }
        }

        public bool Alive
        {
            get { return isalive; }
            set { isalive = value; }
        }
        public double XPosition
        {
            get { return x; }
            set { x = value; }
        }
        public double YPosition
        {
            get { return y; }
            set { y = value; }
        }
        public double XSpeed
        {
            get { return xspeed; }
            set { xspeed = value; }
        }
        public double YSpeed
        {
            get { return yspeed; }
            set { yspeed = value; }
        }

    }
    //==========================================

    //Identical to the bullet Class above!! so not needed, but got the end before realising! duh!
    public class DustBit
    {

        private double x;
        private double y;
        private double xspeed;
        private double yspeed;
        private bool isalive;

        public DustBit(double X, double Y, double Xspeed, double Yspeed)
        {
            isalive = true;
            x = X;
            y = Y;
            xspeed = Xspeed;
            yspeed = Yspeed;

        }

        public bool Alive
        {
            get { return isalive; }
            set { isalive = value; }
        }

        public double XPosition
        {
            get { return x; }
            set { x = value; }
        }
        public double YPosition
        {
            get { return y; }
            set { y = value; }
        }
        public double XSpeed
        {
            get { return xspeed; }
            set { xspeed = value; }
        }
        public double YSpeed
        {
            get { return yspeed; }
            set { yspeed = value; }
        }
        //==========================================
    }

    //Power ups
    public class PowerUp
    {
        //Power ups
        public enum PowerUpType
        {
            SUPERWEAPON
        }


        private double x;
        private double y;
        private PowerUpType type;
        private int yspeed;
        private bool alive;

        public PowerUp(int X, int Y, PowerUpType T, int S)
        {
            this.x = X;
            this.y = Y;
            this.Type = T;
            this.yspeed = S;
            this.alive = true;
        }

        public double XPos
        {
            get { return x; }
            set { x = value; }
        }

        public double YPos
        {
            get { return y; }
            set { y = value; }
        }
        public PowerUpType Type
        {
            get { return type; }
            set { type = value; }
        }
        public int YSpeed
        {
            get { return yspeed; }
            set { yspeed = value; }
        }

        public bool Alive
        {
            get { return alive; }
            set { alive = value; }
        }


    }

    //For nice explosion effects
    public class Particle
    {
        private static FastRandom rnd = new FastRandom();
        private static double MaxRed = 255;
        private static double MaxYellow = 95;
        private static double MinRed = 120;
        private static double MinYellow = 0;

        private static double MinSpeed = 0.07;
        private static double MaxSpeed = 0.14;

        private static double MinDecayRate = 0.24;
        private static double MaxDecayRate = 0.80;

        private static SolidBrush brush;

        private double x;
        private double y;
        private double speed;
        private double xspeed;
        private double yspeed;
        private bool isalive;
        private double decayspeed;

        private int angle;

        public double redcolour;
        public double yellowcolour;


        public Particle(double X, double Y, ref double[] sintable, ref double[] costable, double suitx, double suity)
        {
            isalive = true;
            x = X;
            y = Y;
          
            //Set colour
            redcolour = (int)((rnd.NextDouble() * (MaxRed - MinRed)) + MinRed);
            yellowcolour = (int)((rnd.NextDouble() * (MaxYellow - MinYellow)) + MinYellow);

            angle = rnd.Next(360);
            speed = (rnd.NextDouble() * (MaxSpeed - MinSpeed)) + MinSpeed;
            xspeed = (suitx / 1000.0) + (sintable[angle] * speed);
            yspeed = (suity / 1000.0)+(costable[angle] * speed);

            decayspeed = (rnd.NextDouble() * (MaxDecayRate - MinDecayRate)) + MinDecayRate;
        }

        public void UpdateAndDraw(ref int timeamount, ref Graphics g, ref int GAMEWIDTH, ref int GAMEHEIGHT, ref double ShipRest, ref double ShipSpeed)
        {
            //Update Colour
            redcolour -= decayspeed * timeamount;
            yellowcolour -= decayspeed * timeamount;
            if (redcolour < 0.0) redcolour = 0.0;
            if (yellowcolour < 0.0) yellowcolour = 0.0;

            //Console.WriteLine(redcolour.ToString() + yellowcolour.ToString());

            if ((redcolour == 0.0) && (yellowcolour == 0.0))
            {
                Alive = false;
            }
            else
            {
                //Update position
                x += xspeed * timeamount;
                //y += yspeed * timeamount;
                y += (yspeed * ((ShipRest+ShipSpeed)/(ShipRest))) * (1.0 * timeamount);

                //Console.WriteLine(x.ToString() + y.ToString());

                if ((x < 10) || (x > GAMEWIDTH + 10) || (y < -10) || (y > GAMEHEIGHT + 10))
                {
                    Alive = false;
                }
                else
                {
                    //Draw
                    brush = new SolidBrush(Color.FromArgb(255,(int)redcolour,(int)yellowcolour,0));
                    g.FillRectangle(brush, (float)x, (float)y, 3.0f, 3.0f);
                }

            }
            
        }

        public bool Alive
        {
            get { return isalive; }
            set { isalive = value; }
        }

        public double XPosition
        {
            get { return x; }
            set { x = value; }
        }
        public double YPosition
        {
            get { return y; }
            set { y = value; }
        }
        public double XSpeed
        {
            get { return xspeed; }
            set { xspeed = value; }
        }
        public double YSpeed
        {
            get { return yspeed; }
            set { yspeed = value; }
        }
        //==========================================
    }


    //For nice Thrust effects
    public class ExhaustParticle
    {

        public static bool EXHAUSTFOLLOWSSHIP = true;


        private static FastRandom rnd = new FastRandom();

        private double minSecondColour = 0.0;
        private double highestcolourrange = 230.0;

        private static double MinSpeed = 0.02;
        private static double MaxSpeed = 0.14;

        private static double MinDecayRate = 1.8;
        private static double MaxDecayRate = 3.6;

        private static double lightcolourdecayfactor = 1.7;
        //private static double MinSpeed = 0.005;
        //private static double MaxSpeed = 0.035;

        //private static double MinDecayRate = 0.45;
        //private static double MaxDecayRate = 0.9;

        private static double tailextensionscalefactor = 0.00055;

        private static double MaxDistance;

        private static SolidBrush brush;

        private double x;
        private double y;

        private double yspeed;
        private bool isalive;
        private double decayspeed;



        public double redcolour;
        public double greencolour;
        public double bluecolour;

        private double DIS;
        private int DIR;


        public ExhaustParticle(int shipX, double shipY, int dir, int distance, double shipYspeed, double shipRestspeed, bool thrust, int maxd)
        {
            MaxDistance = maxd; //Set max width

            //Storing so can use later
            DIS = distance;
            DIR = dir;

            isalive = true;
            x = shipX + ((1.0 * distance) * dir);
            y = shipY + 20;

            minSecondColour = highestcolourrange - ((1.0 * distance) * (230.0 / MaxDistance)); 
            if (minSecondColour < 0.0) minSecondColour = 0.0;

            if (!thrust) //No Thrust
            {
                //Colour is between Red and Green
                bluecolour = 0.0;
                redcolour = 255.0;
                greencolour = (rnd.NextDouble() * (255.0 - minSecondColour)) + minSecondColour;
            }
            else //Thrust
            {
                //Colour is between Green and Blue
                redcolour = 0.0;
                bluecolour = 255.0;
                greencolour = (rnd.NextDouble() * (255.0 - minSecondColour)) + minSecondColour;
            }
           
            yspeed = (MaxSpeed - ((1.0*distance) * ((MaxSpeed - MinSpeed)/MaxDistance))) + (shipYspeed * tailextensionscalefactor); //Linear speed decay, coupled with linear decayspeed decay will give nonlinear curve
            decayspeed = MinDecayRate + ((1.0 * distance) * ((MaxDecayRate - MinDecayRate) / MaxDistance)); 
        }
      public void UpdateAndDraw(ref int timeamount, ref Graphics g, ref int GAMEHEIGHT, ref double shipX)
        {
          //Move if set the tail to follow
            if (EXHAUSTFOLLOWSSHIP)
            {
                x = (int)(shipX) + ((1.0 * DIS) * DIR);
            }
            //Update Colour
           
                redcolour -= decayspeed * timeamount;
                greencolour -= decayspeed * timeamount*lightcolourdecayfactor;
                bluecolour -= decayspeed * timeamount;
         
            if (redcolour < 0.0) redcolour = 0.0;
            if (greencolour < 0.0) greencolour = 0.0;
            if (bluecolour < 0.0) bluecolour = 0.0;

            if ((redcolour == 0.0) && (greencolour == 0.0) && (bluecolour == 0.0))
            {
                Alive = false;
            }
            else
            {
                y += yspeed * timeamount; //Will need to look at this during deceleration
                //y += (yspeed * ((ShipRest+ShipSpeed)/(ShipRest))) * (1.0 * timeamount);

                //Console.WriteLine(x.ToString() + y.ToString());

                if (y > GAMEHEIGHT + 10)
                {
                    Alive = false;
                }
                else
                {
                    //Draw
                    brush = new SolidBrush(Color.FromArgb(255,(int)redcolour,(int)greencolour,(int)bluecolour));
                    g.FillRectangle(brush, (float)(x - 0.5), (float)y, 2.0f, 2.0f);
                }

            }
            
        }

        public bool Alive
        {
            get { return isalive; }
            set { isalive = value; }
        }

        public double XPosition
        {
            get { return x; }
            set { x = value; }
        }
        public double YPosition
        {
            get { return y; }
            set { y = value; }
        }
        public double YSpeed
        {
            get { return yspeed; }
            set { yspeed = value; }
        }
        //==========================================
    }
}
