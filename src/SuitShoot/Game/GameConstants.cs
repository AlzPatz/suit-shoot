namespace SuitShoot.Game;

/// <summary>
/// The 2009 tuning numbers: the initialised, non-state fields of frmSuitShoot.cs:25-732, with the 2009 names, spellings
/// and declared types kept (an <c>int</c> stays <c>int</c>, a <c>double</c> stays <c>double</c>). Values computed in
/// the 2009 form's Load (frmSuitShoot.cs:1136-1155) are computed here the same way.
/// </summary>
/// <remarks>
/// Left out: FORMWIDTHADJUSTMENT (frmSuitShoot.cs:53, WinForms only; FORMHEIGHTADJUSTMENT :54 is kept because the menu
/// dust reads it at :3248), every WinForms/GDI object
/// (SoundPlayer, Bitmap, Font, Brush, Graphics, the frame timer), the fonts (frmSuitShoot.cs:184-198, see GameFonts), the
/// message brush colours (frmSuitShoot.cs:234-240) and the mutable runtime state. The title-screen Ape* values
/// (frmSuitShoot.cs:732-739) belong to the title-screen ticket.
/// </remarks>
public static class GameConstants
{
    // ---- Screen size -------------------------------------------------------------------------------------------------

    public const int GAMEWIDTH = 300; // frmSuitShoot.cs:49
    public const int GAMEHEIGHT = 450; // frmSuitShoot.cs:50

    public const int BOTTOMBARHEIGHT = 60; // frmSuitShoot.cs:52
    public const int FORMHEIGHTADJUSTMENT = 26; // frmSuitShoot.cs:54 (read by ProcessDustBitsForMenus, :3248)

    public const int TOPBARHEIGHT = 60; // frmSuitShoot.cs:56

    // ---- Placement ---------------------------------------------------------------------------------------------------

    public const int ShipDistanceFromBottom = 0; // frmSuitShoot.cs:59
    public const double maxDistanceMoveForward = 22; // frmSuitShoot.cs:60

    public const int FormEdgeBar = 8; // frmSuitShoot.cs:63 (2009 read it only in the right wall, :6460-6462; the port's walls no longer do)

    // The ship's centre walls. Deliberate deviation (operator decision 2026-11-11, README "Porting notes"): the centre
    // reaches the play area's edges so suits spawned at rnd(5, 295) can be shot. 2009 walled it at
    // (ShipWidth / 2) + 1 = 21 (frmSuitShoot.cs:6455-6457) and (GAMEWIDTH - FormEdgeBar) - (ShipWidth / 2) = 272 (:6460-6462).
    public const int PlayerXMinimum = 0; // 2009: 21 (frmSuitShoot.cs:6455-6457)
    public const int PlayerXMaximum = GAMEWIDTH; // 300; 2009: 272 (frmSuitShoot.cs:6460-6462)

    public const int EnemeySpawnEdges = 5; // frmSuitShoot.cs:64 Sets how far from each side of level enemies can spawn

    // ---- Max number of enemies and bullets ---------------------------------------------------------------------------

    public const int MAXnumberOfEnemies = 700; // frmSuitShoot.cs:67 DEFINES SIZE OF ARRAY
    public const int MaxnumberOfPbullets = 300; // frmSuitShoot.cs:68
    public const int MAXnumberOfEbullets = 100; // frmSuitShoot.cs:69

    // ---- Suit types --------------------------------------------------------------------------------------------------

    public const int SPADES = 0; // frmSuitShoot.cs:76
    public const int HEARTS = 1; // frmSuitShoot.cs:77
    public const int CLUBS = 2; // frmSuitShoot.cs:78
    public const int DIAMONDS = 3; // frmSuitShoot.cs:79

    // ---- Bullet types ------------------------------------------------------------------------------------------------

    public const int BLUE = 0; // frmSuitShoot.cs:81
    public const int RED = 1; // frmSuitShoot.cs:82
    public const int YELLOW = 2; // frmSuitShoot.cs:83

    // ---- Fades, explosions, MM logo ----------------------------------------------------------------------------------

    public const int IN = 0; // frmSuitShoot.cs:141
    public const int OUT = 1; // frmSuitShoot.cs:142

    public const double fadeSpeed = 0.7; // frmSuitShoot.cs:145

    public const double timeBetweenExplosionFrames = 0.06; // frmSuitShoot.cs:149

    public const double MMbouncespeed = 0.8; // frmSuitShoot.cs:170

    // ---- Flashing screen messages ------------------------------------------------------------------------------------

    public const int MaxNumFlashingScreenMessages = 20; // frmSuitShoot.cs:202

    public const double speedLevelChange = 0.0025; // frmSuitShoot.cs:218
    public const double speedPowerUpCollected = 0.01; // frmSuitShoot.cs:219
    public const double speedWeaponUpgrade = 0.01; // frmSuitShoot.cs:220
    public const double speedLowShieldsAndHull = 0.005; // frmSuitShoot.cs:221
    public const double speedLowWeapon = 0.005; // frmSuitShoot.cs:222
    public const double speedTimeLeft = 0.004; // frmSuitShoot.cs:223 Irrelevant as will be solid
    public const double speedSuperGunActive = 0.003; // frmSuitShoot.cs:224 Irrelevant as will be solid

    public const int timeLevelChange = 2500; // frmSuitShoot.cs:226
    public const int timePowerUpCollected = 1500; // frmSuitShoot.cs:227
    public const int timeWeaponUpgrade = 1500; // frmSuitShoot.cs:228
    public const int timeLowShieldsAndHull = 100; // frmSuitShoot.cs:229
    public const int timeLowWeapon = 500; // frmSuitShoot.cs:230
    public const int timeTimeLeft = 1000; // frmSuitShoot.cs:231 Will end up repeating as solid anyway
    public const int timeSuperGunActive = 100; // frmSuitShoot.cs:232

    public const int LevelChangex = GAMEWIDTH / 2; // frmSuitShoot.cs:242
    public const int PowerUpCollectedx = GAMEWIDTH / 2; // frmSuitShoot.cs:243
    public const int WeaponUpgradex = GAMEWIDTH / 2; // frmSuitShoot.cs:244
    public const int LowShieldsAndHullx = GAMEWIDTH - 50; // frmSuitShoot.cs:245
    public const int LowWeaponx = 30; // frmSuitShoot.cs:246
    public const int TimeLeftx = GAMEWIDTH / 2; // frmSuitShoot.cs:247
    public const int TimeSGx = GAMEWIDTH / 2; // frmSuitShoot.cs:248

    public const int LevelChangey = GAMEHEIGHT / 2; // frmSuitShoot.cs:250
    public const int PowerUpCollectedy = GAMEHEIGHT - 20; // frmSuitShoot.cs:251
    public const int WeaponUpgradey = 3 * (GAMEHEIGHT / 4); // frmSuitShoot.cs:252
    public const int LowShieldsAndHully = GAMEHEIGHT - 7; // frmSuitShoot.cs:253
    public const int LowWeapony = GAMEHEIGHT - 7; // frmSuitShoot.cs:254
    public const int TimeLefty = 70; // frmSuitShoot.cs:255
    public const int TimeSGy = GAMEHEIGHT - 60; // frmSuitShoot.cs:256

    // ---- Behaviour flags ---------------------------------------------------------------------------------------------

    public const bool ENEMIESMOVEAFTERHIT = true; // frmSuitShoot.cs:261
    public const bool CONSTANTBULLETSPEED = false; // frmSuitShoot.cs:262
    public const bool STARBACKGROUND = true; // frmSuitShoot.cs:263
    public const bool SCROLLINGBACKGROUND = true; // frmSuitShoot.cs:264
    public const bool GAMEOVERFLASH = false; // frmSuitShoot.cs:265

    public const bool boolTripleFire = true; // frmSuitShoot.cs:268

    // ---- Score -------------------------------------------------------------------------------------------------------

    public const int DIAMONDSCORE = 10; // frmSuitShoot.cs:278
    public const int CLUBSCORE = 20; // frmSuitShoot.cs:279
    public const int HEARTSSCORE = 50; // frmSuitShoot.cs:280
    public const int SPADESSCORE = 100; // frmSuitShoot.cs:281

    // ---- Health (PlayerHealth / PlayerShield are the 2009 starting values) -------------------------------------------

    public const double PlayerMaxHealth = 100; // frmSuitShoot.cs:287
    public const double PlayerMaxShield = 100; // frmSuitShoot.cs:288
    public const double PlayerHealth = 100.0; // frmSuitShoot.cs:289
    public const double PlayerShield = 100.0; // frmSuitShoot.cs:290
    public const double PlayerHealthRechargeTime = 17; // frmSuitShoot.cs:291
    public const double PlayerShieldRechargeTime = 12; // frmSuitShoot.cs:292

    // ---- Powerup -----------------------------------------------------------------------------------------------------

    public const double PercentageNeededForPowerup = 0.6; // frmSuitShoot.cs:295 DEFAULT FOR EACH LEVEL

    // ---- Animation of hit, judder, size ------------------------------------------------------------------------------

    public const int ShipHitDuration = 200; // frmSuitShoot.cs:304 Milliseconds ship will go red for
    public const int maxJudderMovement = 5; // frmSuitShoot.cs:309
    public const int maxJudderStep = 5; // frmSuitShoot.cs:310

    public const double ShipHitBoxFactor = 0.6666; // frmSuitShoot.cs:314

    // frmSuitShoot.cs:1136-1137 ShipWidth = bmpShip.Width; ShipHeight = bmpShip.Height; with bmpShip = ShipNewSmallest,
    // 41x45 (the in-game ship, frmSuitShoot.cs:5501-5525; decided in the ticket).
    public const int ShipWidth = 41; // frmSuitShoot.cs:312, :1136
    public const int ShipHeight = 45; // frmSuitShoot.cs:313, :1137

    public static readonly int ShipHitBoxWidth = (int)(ShipHitBoxFactor * 1.0 * ShipWidth); // frmSuitShoot.cs:1139 (27)
    public static readonly int ShipHitBoxHeight = (int)(ShipHitBoxFactor * 1.0 * ShipHeight); // frmSuitShoot.cs:1140 (29)

    // ---- Bitmap sizes read by CollisionDetection (frmSuitShoot.cs:3266-3597) -----------------------------------------
    // 2009 read these from the loaded bitmaps; the sizes are those of the pixel-exact conversions in assets/manifest.json.

    // frmSuitShoot.cs:318-319, set at :997-998 from bmpSpades (loaded :991); manifest "PatsPokerPal.Bitmaps.Spades.bmp" →
    // images/Suits_4x19x22.png frame 0, 19x22.
    public const int EnemyWidth = 19; // frmSuitShoot.cs:318, :997
    public const int EnemyHeight = 22; // frmSuitShoot.cs:319, :998

    // frmSuitShoot.cs:988 bmpBulletBlue; manifest "PatsPokerPal.Bitmaps.BulletBlue.bmp" → images/Bullets_3x7x7.png frame 0, 7x7.
    public const int BulletBlueWidth = 7; // frmSuitShoot.cs:988 (bmpBulletBlue.Width)
    public const int BulletBlueHeight = 7; // frmSuitShoot.cs:988 (bmpBulletBlue.Height)

    // frmSuitShoot.cs:1053 bmpStar; manifest "PatsPokerPal.Bitmaps.Star.bmp" → images/Star.png, 22x22.
    public const int StarWidth = 22; // frmSuitShoot.cs:1053 (bmpStar.Width)
    public const int StarHeight = 22; // frmSuitShoot.cs:1053 (bmpStar.Height)

    // frmSuitShoot.cs:1011 bmpShipExplosion1; manifest "PatsPokerPal.Bitmaps.ShipExp1.bmp" → images/ShipExplosion_10x100x100.png
    // frame 0, 100x100.
    public const int ShipExplosionWidth = 100; // frmSuitShoot.cs:1011 (bmpShipExplosion1.Width)
    public const int ShipExplosionHeight = 100; // frmSuitShoot.cs:1011 (bmpShipExplosion1.Height)

    // ---- Movement ----------------------------------------------------------------------------------------------------

    public const double PlayerXAcceleration = 1500; // frmSuitShoot.cs:322
    public const double HorizontalBrakingFactor = 3.5; // frmSuitShoot.cs:323
    public const double HorizontalMaxSpeed = 300; // frmSuitShoot.cs:324

    public const double YAcc = 240; // frmSuitShoot.cs:327 Acceleration or deceleration
    public const double YDec = 1; // frmSuitShoot.cs:328 Linear BRaking
    public const double ShipBrakingFactor = 1.4; // frmSuitShoot.cs:329 Curved BRaking
    public const double MaxYSpeed = 270; // frmSuitShoot.cs:330
    public const double ShipRestSpeed = 400; // frmSuitShoot.cs:332

    public const double speedBullet = -550; // frmSuitShoot.cs:335

    // ---- Bullet energy (RealGunEnergy is the 2009 starting value) ----------------------------------------------------

    public const double RealGunEnergy = 100; // frmSuitShoot.cs:338
    public const double MaxRealEnergy = 100; // frmSuitShoot.cs:340
    public const int RechargeTime = 3; // frmSuitShoot.cs:343
    public const double EnergySlowDownMultiple = 1.25; // frmSuitShoot.cs:345 Deviation (decision 2026-11-14): easier guns, 2009 was 2.5

    // ---- Damage ------------------------------------------------------------------------------------------------------

    public const int CollisionDamageToHealth = 20; // frmSuitShoot.cs:348
    public const int CollisionDamageToShield = 30; // frmSuitShoot.cs:349
    public const int BulletDamageToHealth = 30; // frmSuitShoot.cs:350
    public const int BulletDamageToShield = 50; // frmSuitShoot.cs:351

    // ---- Animation ---------------------------------------------------------------------------------------------------

    public const int numPlayerExplosionFrames = 10; // frmSuitShoot.cs:356
    public const int playerMillisecsBetweenExplosionFrames = 30; // frmSuitShoot.cs:358
    public const int setTimeBetweenFrames = 100; // frmSuitShoot.cs:363 Number of milliseconds between frame swtich

    // ---- Particles ---------------------------------------------------------------------------------------------------

    public const int MaxNumParticles = 350; // frmSuitShoot.cs:396
    public const int MaxNumExParticles = 200; // frmSuitShoot.cs:401
    public const int exhaustwidth = 6; // frmSuitShoot.cs:404
    public const int MaxNumParticlesFromEnemy = 50; // frmSuitShoot.cs:406
    public const int MinNumParticlesFromEnemy = 15; // frmSuitShoot.cs:407
    public const int numParticlesWhenDie = 100; // frmSuitShoot.cs:408

    // ---- Enemy behaviour (DEFAULTS - BEFORE MODIFIED FOR EACH STAGE) -------------------------------------------------

    public const double heartsMoveProb = 0.97; // frmSuitShoot.cs:416
    public const double heartsMoveRate = 2.0; // frmSuitShoot.cs:417
    public const double heartsAccuracey = 0.2; // frmSuitShoot.cs:419
    public const double heartsMoveScreenPercentage = 0.3333; // frmSuitShoot.cs:420
    public const double heartsMinYSpeed = 50; // frmSuitShoot.cs:421
    public const double heartsMaxYSpeed = 200; // frmSuitShoot.cs:422

    public static readonly double heartsMoveBarrier = GAMEHEIGHT * heartsMoveScreenPercentage; // frmSuitShoot.cs:418, :1143

    public const double spadesFireRate = 10000.0; // frmSuitShoot.cs:424
    public const double spadesAvoidanceSpeed = 3.0; // frmSuitShoot.cs:425
    public const double spadesAccuracey = 0.7; // frmSuitShoot.cs:426
    public const double spadesStateChangeDuration = 0.996; // frmSuitShoot.cs:427
    public const double spadesMaxXSpeed = 75; // frmSuitShoot.cs:428
    public const double spadesAcceleration = 2.5; // frmSuitShoot.cs:429
    public const double spadesMinYSpeed = 50; // frmSuitShoot.cs:430
    public const double spadesMaxYSpeed = 200; // frmSuitShoot.cs:431

    public const double clubInitialSpeed = 60.0; // frmSuitShoot.cs:434
    public const double clubsMaxSpeed = 380.0; // frmSuitShoot.cs:435
    public const double clubsAcceleration = 4; // frmSuitShoot.cs:436

    public const double diamondsMinYSpeed = 50.0; // frmSuitShoot.cs:438
    public const double diamondsMaxYSpeed = 100.0; // frmSuitShoot.cs:439

    public const double enemyBulletSpeed = 200; // frmSuitShoot.cs:441
    public const double enemySpacing = 28.0; // frmSuitShoot.cs:442 Spacing between enemies in formation

    public const int timeBetweenEnemyDeployment = 1000; // frmSuitShoot.cs:444 Default milli secs between enemy deployment

    // ---- Random dust bits --------------------------------------------------------------------------------------------

    public const int MinDustSpeed = 250; // frmSuitShoot.cs:465
    public const int MaxDustSpeed = 400; // frmSuitShoot.cs:466
    public const int MAXnumberOfDustBits = 200; // frmSuitShoot.cs:468
    public const double dustBitDensity = 0.150; // frmSuitShoot.cs:469 Chance at zero speed of dust bit
    public const double DustSpeedScaler = 1.8; // frmSuitShoot.cs:471
    public const double DustDensityWithSpeedScaler = 0.450; // frmSuitShoot.cs:472

    // ---- Weapons -----------------------------------------------------------------------------------------------------

    // Bullet times for BLUE, RED, YELLOW
    public static readonly double[] TimeBetweenBullets = { 0.16 / 1.5, 0.08 / 1.5, 0.06 / 1.5 }; // frmSuitShoot.cs:492 Deviation (decision 2026-11-14): easier guns, 2009 was { 0.16, 0.08, 0.06 }
    public static readonly double[] BulletEnergyCost = { 0.8 / 3, 0.4 / 3, 0.0 }; // frmSuitShoot.cs:493 Deviation (decision 2026-11-14): easier guns, 2009 was { 0.8, 0.4, 0.0 }

    // Gun types for the levels (TypexPower): row 0 = gun type, row 1 = power level (as read at frmSuitShoot.cs:1937, :3129-3130, :3166-3167)
    public static readonly int[,] stageGunSelection = { { 0, 0, 1, 2, 2, 0, 0, 1, 1, 2, 2, 2 }, { 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1 } }; // frmSuitShoot.cs:495

    // ---- Game setup --------------------------------------------------------------------------------------------------

    public const int GAME_TotalTime = 600000; // frmSuitShoot.cs:499 Milliseconds of game

    public const int GAME_PsuedoDistance = 10000; // frmSuitShoot.cs:502 Million Units in length

    public const int GAME_NumberOfStages = 12; // frmSuitShoot.cs:505

    public const int GAME_PauseBetweenStagesMS = 1500; // frmSuitShoot.cs:507

    // frmSuitShoot.cs:500, :1146 TOTAL DISTANCE IF NO SHIP ACCELERATION. The cast binds to ShipRestSpeed only.
    public static readonly int GAME_TotalDistance = (int)ShipRestSpeed * GAME_TotalTime;

    // Used to then calculate relative percentages, below
    public static readonly double[] stage_Portion_Values = { 1, 2, 2, 2, 3, 3, 2, 2, 2, 2, 2, 1 }; // frmSuitShoot.cs:550

    // frmSuitShoot.cs:551, :1150-1155. Declared after GAME_TotalDistance and stage_Portion_Values, which it reads.
    public static readonly int[] stage_Distance_Values = CalculateStageDistances();

    // ---- Power ups ---------------------------------------------------------------------------------------------------

    public const int PowerUpYSpeed = 150; // frmSuitShoot.cs:654

    public const int MaxNumPowerUps = 4; // frmSuitShoot.cs:656

    public const int TimeOfSuperGunMS = 25000; // frmSuitShoot.cs:663

    // ---- Pulses and flashes ------------------------------------------------------------------------------------------

    public const double PowerGunIndicationPulseSpeed = 1.4; // frmSuitShoot.cs:669
    public const double WeaponPulseSpeed = 1.4; // frmSuitShoot.cs:682
    public const double EnginePulseSpeed = 0.03; // frmSuitShoot.cs:689
    public const double WeaponMarkFlashSpeed = 0.01; // frmSuitShoot.cs:695

    // ---- Title screen and menu ---------------------------------------------------------------------------------------

    public const int lengthApePic = 2700; // frmSuitShoot.cs:719
    public const int lengthApe = 4000; // frmSuitShoot.cs:720
    public const int lengthCreated = 8000; // frmSuitShoot.cs:721
    public const int lengthTitle = 7000; // frmSuitShoot.cs:722

    public const int initialpause = 1000; // frmSuitShoot.cs:726
    public const int middlepause = 1000; // frmSuitShoot.cs:727
    public const int middlepausecreatedby = 3000; // frmSuitShoot.cs:728

    /// <summary>
    /// frmSuitShoot.cs:1148-1157, verbatim: sum the portions into a double (tempDouble), then the cumulative stage
    /// distances with the same double division and int casts.
    /// </summary>
    private static int[] CalculateStageDistances()
    {
        var stage_Distance_Values = new int[12]; // frmSuitShoot.cs:551
        double tempDouble = 0; // frmSuitShoot.cs:460

        //Set up the relative level lengths
        //Sum up all the lengths
        for (int i = 0; i < GAME_NumberOfStages; i++) tempDouble += stage_Portion_Values[i]; // frmSuitShoot.cs:1150
        for (int j = 0; j < GAME_NumberOfStages; j++) // frmSuitShoot.cs:1151
        {
            if (j > 0) //If not the first stage
                stage_Distance_Values[j] = (int)(stage_Distance_Values[j - 1] + ((stage_Portion_Values[j] / tempDouble) * GAME_TotalDistance)); //remmeber double must be cumulative to 1.0 // frmSuitShoot.cs:1154
            else stage_Distance_Values[j] = (int)((stage_Portion_Values[j] / tempDouble) * GAME_TotalDistance); // frmSuitShoot.cs:1155
        }

        return stage_Distance_Values;
    }
}
