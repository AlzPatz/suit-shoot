using SuitShoot.Engine;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>
/// The 2009 effects and on-screen messages of one game as a pure model: death debris (<see cref="Particle"/>), the
/// engine trail (<see cref="ExhaustParticle"/>), the dust (<see cref="DustBit"/>) and the flashing messages
/// (<see cref="FlashingTextDisplay"/>), in four capped pools. The drawing stage reads the pools; nothing here draws.
/// </summary>
/// <remarks>
/// <para><see cref="Step"/> is called right after <see cref="GameModel.Step"/> with the same time and input, while
/// that step's <see cref="GameModel.Events"/> and <see cref="PlayerModel.Warnings"/> are still there. It runs the
/// not-paused effects of GameLoop (frmSuitShoot.cs:1913-2022) in 2009 line order, then the updates that sat in
/// AnimateAndDraw (frmSuitShoot.cs:5308, :5532, :5665, :5883), which ran while paused too.</para>
/// <para>Deviations from 2009, both small: (1) the exhaust spawns at the player's X after the step, so after
/// JudderShip (2009 spawned at :2974, before JudderShip at :2985; the difference is at most maxJudderMovement 5 px,
/// and only while the ship is hit); (2) one seeded <see cref="FastRandom"/> serves the dust, particles and exhaust,
/// where 2009 had the form's rnd plus two unseeded static generators (:7538, :7659), so its sequence was never
/// reproducible anyway.</para>
/// <para>The title-screen reset of the dust (frmSuitShoot.cs:2762-2763, <c>numDustBits = 0</c>) is
/// <c>DustBits.Clear()</c>.</para>
/// </remarks>
public sealed class EffectsModel
{
    private readonly FastRandom rnd;

    // Message fonts, named by their 2009 Font field (frmSuitShoot.cs:193-198); the drawing stage maps the name.
    public const string fontLevelChange = "fontLevelChange"; // frmSuitShoot.cs:193
    public const string fontPowerUpCollected = "fontPowerUpCollected"; // frmSuitShoot.cs:194
    public const string fontWeaponUpgrade = "fontWeaponUpgrade"; // frmSuitShoot.cs:195
    public const string fontLowShieldsAndHull = "fontLowShieldsAndHull"; // frmSuitShoot.cs:196
    public const string fontLowWeapon = "fontLowWeapon"; // frmSuitShoot.cs:197
    public const string fontTimeLeft = "fontTimeLeft"; // frmSuitShoot.cs:198
    public const string fontBottomBorder = "fontBottomBorder"; // frmSuitShoot.cs:186 (the debug 't' message, :6667)

    // Message brushes (frmSuitShoot.cs:234-240).
    public static readonly ArgbColour brushLevelChange = ArgbColour.WhiteSmoke; // frmSuitShoot.cs:234
    public static readonly ArgbColour brushPowerUpCollected = ArgbColour.Yellow; // frmSuitShoot.cs:235
    public static readonly ArgbColour brushWeaponUpgrade = ArgbColour.Red; // frmSuitShoot.cs:236
    public static readonly ArgbColour brushLowShieldsAndHull = ArgbColour.Red; // frmSuitShoot.cs:237
    public static readonly ArgbColour brushLowWeapon = ArgbColour.Red; // frmSuitShoot.cs:238
    public static readonly ArgbColour brushTimeLeft = ArgbColour.Cyan; // frmSuitShoot.cs:239
    public static readonly ArgbColour brushSuperGunActive = ArgbColour.Cyan; // frmSuitShoot.cs:240

    /// <summary>One game's effects; <paramref name="rnd"/> is the seeded generator for dust, particles and exhaust.</summary>
    public EffectsModel(FastRandom rnd)
    {
        this.rnd = rnd;
    }

    /// <summary>particles/numParticles, 350 (frmSuitShoot.cs:395-397, :969); dead when !Alive (:4766).</summary>
    public EntityPool<Particle> Particles { get; } = new(MaxNumParticles, p => !p.Alive);

    /// <summary>exParticles/numExParticles, 200 (frmSuitShoot.cs:400-402, :970); dead when !Alive (:4814).</summary>
    public EntityPool<ExhaustParticle> ExParticles { get; } = new(MaxNumExParticles, p => !p.Alive);

    /// <summary>dustBits/numDustBits, 200 (frmSuitShoot.cs:467-470, :973); dead when !Alive (:4718).</summary>
    public EntityPool<DustBit> DustBits { get; } = new(MAXnumberOfDustBits, d => !d.Alive);

    /// <summary>ScreenMessages/numScreenMessages, 20 (frmSuitShoot.cs:201-203, :976); dead when !ALIVE (:4911).</summary>
    public EntityPool<FlashingTextDisplay> ScreenMessages { get; } = new(MaxNumFlashingScreenMessages, m => !m.ALIVE);

    /// <summary>The game's FlashingTextDisplay latches (FlashingTextDisplay.cs:16-20).</summary>
    public FlashingTextLatches Latches { get; } = new();

    /// <summary>
    /// The stage description and message (frmSuitShoot.cs:4554-4564; the same text as the first fade-in's :1766-1775):
    /// two messages, only when there is room for both.
    /// </summary>
    public void AddStageMessages(string stageDescription, string stageMessage)
    {
        //We have reached the new level so we should write the description to the screen!
        if (ScreenMessages.Count < MaxNumFlashingScreenMessages - 1) //Adding two messages! // frmSuitShoot.cs:4554
        {
            ScreenMessages.Add(new FlashingTextDisplay(LevelChangex, LevelChangey, stageDescription
                        , speedLevelChange, timeLevelChange, fontLevelChange, brushLevelChange, false, 0, Latches)); // frmSuitShoot.cs:4556-4557

            ScreenMessages.Add(new FlashingTextDisplay(LevelChangex, LevelChangey + 20, stageMessage
                        , speedLevelChange, timeLevelChange, fontLevelChange, brushLevelChange, false, 0, Latches)); // frmSuitShoot.cs:4559-4560
            // numScreenMessages += 2 (frmSuitShoot.cs:4562) is the two Adds.
        }
    }

    /// <summary>AddDustBits' chance threshold, the expression of frmSuitShoot.cs:3609 (0.150 at rest).</summary>
    public static double DustChance(double PlayerYSpeed) =>
        dustBitDensity + (((1.0 * PlayerYSpeed) / (1.0 * MaxYSpeed)) * (1 - dustBitDensity) * DustDensityWithSpeedScaler); // frmSuitShoot.cs:3609

    /// <summary>frmSuitShoot.cs:3601-3617: one chance per step of a new dust bit, rising with the ship's speed.</summary>
    public void AddDustBits(double PlayerYSpeed)
    {
        double temp; // frmSuitShoot.cs:3603

        if (DustBits.Count < MAXnumberOfDustBits) // frmSuitShoot.cs:3605
        {
            //Do random double to see if in range to do a dust bit
            temp = rnd.NextDouble(); // frmSuitShoot.cs:3608
            if (temp <= DustChance(PlayerYSpeed)) // frmSuitShoot.cs:3609
            {
                //Add Dust Bit
                DustBits.Add(new DustBit(rnd.Next(0, GAMEWIDTH), -50, 0, (double)rnd.Next(MinDustSpeed, MaxDustSpeed))); // frmSuitShoot.cs:3613-3614
            }
        }
    }

    /// <summary>
    /// The title screen and menu dust (frmSuitShoot.cs:3191-3264): compact, move by the step's ms, then one chance at
    /// the plain dustBitDensity of a new bit.
    /// </summary>
    public void ProcessDustBitsForMenus(StepTime time)
    {
        int timeamount = time.Ms; // frmSuitShoot.cs:1678 (timeamount → Ms)

        //Dust
        DustBits.Compact(); // frmSuitShoot.cs:3199-3241

        //Make Dust Move
        for (int k = 0; k < DustBits.Count; k++) // frmSuitShoot.cs:3245
        {
            var d = DustBits[k]!;
            d.YPosition += ((d.YSpeed * ((1.0 * timeamount) / 1000.0))); // frmSuitShoot.cs:3247
            if (d.YPosition > (GAMEHEIGHT + BOTTOMBARHEIGHT + FORMHEIGHTADJUSTMENT)) d.Alive = false;//If off screen // frmSuitShoot.cs:3248
        }

        //ADDING A DUST BIT
        if (DustBits.Count < MAXnumberOfDustBits) // frmSuitShoot.cs:3254
        {
            //Do random double to see if in range to do a dust bit
            if (rnd.NextDouble() <= (dustBitDensity)) // frmSuitShoot.cs:3257
            {
                //Add Dust Bit
                DustBits.Add(new DustBit(rnd.Next(0, GAMEWIDTH), -50, 0, (double)rnd.Next(MinDustSpeed, MaxDustSpeed))); // frmSuitShoot.cs:3260-3261
            }
        }
    }

    /// <summary>
    /// One frame of the in-game effects, called right after <see cref="GameModel.Step"/> with the same
    /// <paramref name="time"/> and <paramref name="input"/>.
    /// </summary>
    public void Step(GameModel game, StepTime time, InputState input)
    {
        double PlayerX = game.Player.PlayerX;
        double PlayerY = game.Player.PlayerY;
        double PlayerYSpeed = game.Player.PlayerYSpeed;
        bool PlayerALIVE = game.Player.PlayerALIVE;
        bool THRUST = input.Thrusting;
        const double frameTIME = StepTime.Seconds;

        //THE STUFF THAT CANNOT BE DONE PAUSED!
        if (!game.GAME_Paused) // frmSuitShoot.cs:1913
        {
            //Now if using super gun, write to screen!
            if (game.Events.OfType<SuperWeaponActive>().Any())
            {
                if (((ScreenMessages.Count < MaxNumFlashingScreenMessages)) && (!Latches.boolIsSuperGun) && (PlayerALIVE)) // frmSuitShoot.cs:1942
                {
                    ScreenMessages.Add(new FlashingTextDisplay(TimeSGx, TimeSGy, "SUPER WEAPON ACTIVE: F*CK EM UP!"
                                , speedSuperGunActive, timeSuperGunActive, fontTimeLeft, brushSuperGunActive, true, 5, Latches)); // frmSuitShoot.cs:1944-1946
                    Latches.boolIsSuperGun = true; // frmSuitShoot.cs:1947
                }
            }

            // UpdateEnergies' messages (frmSuitShoot.cs:2125-2133, :2219-2248), raised by the player as warnings.
            foreach (var w in game.Player.Warnings)
            {
                switch (w)
                {
                    case PlayerWarning.LowPower:
                        if (!Latches.boolIsLowWeapon) // frmSuitShoot.cs:2125
                        {
                            if ((ScreenMessages.Count < MaxNumFlashingScreenMessages)) // frmSuitShoot.cs:2127
                            {
                                ScreenMessages.Add(new FlashingTextDisplay(LowWeaponx, LowWeapony, "LOW POWER", speedLowWeapon, timeLowWeapon
                                    , fontLowWeapon, brushLowWeapon, true, 4, Latches)); // frmSuitShoot.cs:2129-2131
                                Latches.boolIsLowWeapon = true; // frmSuitShoot.cs:2132
                            }
                        }
                        break;
                    case PlayerWarning.HullCritical:
                        if (!Latches.boolIsLowHealthOrShield) // frmSuitShoot.cs:2221
                        {
                            if ((ScreenMessages.Count < MaxNumFlashingScreenMessages)) // frmSuitShoot.cs:2226
                            {
                                ScreenMessages.Add(new FlashingTextDisplay(LowShieldsAndHullx, LowShieldsAndHully, "HULL CRITICAL"
                                            , speedLowShieldsAndHull, timeLowShieldsAndHull, fontLowShieldsAndHull, brushLowShieldsAndHull, true, 2, Latches)); // frmSuitShoot.cs:2228-2230
                                Latches.boolIsLowHealthOrShield = true; // frmSuitShoot.cs:2231
                            }
                        }
                        break;
                    case PlayerWarning.ShieldCritical:
                        if (!Latches.boolIsLowHealthOrShield) // frmSuitShoot.cs:2221
                        {
                            if ((ScreenMessages.Count < MaxNumFlashingScreenMessages)) // frmSuitShoot.cs:2239
                            {
                                ScreenMessages.Add(new FlashingTextDisplay(LowShieldsAndHullx, LowShieldsAndHully, "SHIELD CRITICAL"
                                            , speedLowShieldsAndHull, timeLowShieldsAndHull, fontLowShieldsAndHull, brushLowShieldsAndHull, true, 2, Latches)); // frmSuitShoot.cs:2241-2243
                                Latches.boolIsLowHealthOrShield = true; // frmSuitShoot.cs:2244
                            }
                        }
                        break;
                }
            }

            //Silly place really, but if on frame 0 of explosion, let's shoot out the particles
            foreach (var e in game.Events.OfType<PlayerExploded>())
            {
                for (int i = 0; i < numParticlesWhenDie; i++) // frmSuitShoot.cs:2181
                {
                    // EntityPool.Add is the numParticles < MaxNumParticles guard (frmSuitShoot.cs:2183).
                    Particles.Add(new Particle(e.X, e.Y, 0.0, 0.0, rnd)); // frmSuitShoot.cs:2185-2186
                }
            }

            //Add Exhaust Trail stuff
            if (PlayerALIVE) // frmSuitShoot.cs:2957
            {
                int intTemp4 = (int)(8 * (PlayerYSpeed / MaxYSpeed)) + 2; // frmSuitShoot.cs:2962

                //Let's add some exhaust
                if (ExParticles.Count < MaxNumExParticles - intTemp4) // frmSuitShoot.cs:2965
                {
                    for (int k = 0; k < intTemp4; k++) // frmSuitShoot.cs:2968
                    {
                        int intTemp2;
                        int intTemp = rnd.Next(2); // frmSuitShoot.cs:2970
                        if (intTemp == 0) intTemp2 = +1; // frmSuitShoot.cs:2971
                        else intTemp2 = -1; // frmSuitShoot.cs:2972
                        int intTemp3 = rnd.Next(exhaustwidth + 1); // frmSuitShoot.cs:2973
                        ExParticles.Add(new ExhaustParticle((int)(PlayerX), PlayerY, intTemp2, intTemp3, PlayerYSpeed, ShipRestSpeed, THRUST, exhaustwidth, rnd)); // frmSuitShoot.cs:2974-2975
                    }
                }
            }

            //Make Dust Move
            for (int k = 0; k < DustBits.Count; k++) // frmSuitShoot.cs:3030
            {
                var d = DustBits[k]!;
                d.YPosition += ((d.YSpeed * frameTIME) + (PlayerYSpeed * DustSpeedScaler * frameTIME)); // frmSuitShoot.cs:3032
                if (d.YPosition > GAMEHEIGHT + 100) d.Alive = false;//If off screen // frmSuitShoot.cs:3033
            }

            if (game.Events.OfType<WeaponUpgraded>().Any()) // frmSuitShoot.cs:3133 (the condition is GameModel's)
            {
                if ((ScreenMessages.Count < MaxNumFlashingScreenMessages)) // frmSuitShoot.cs:3135
                {
                    ScreenMessages.Add(new FlashingTextDisplay(WeaponUpgradex, WeaponUpgradey, "WEAPON UPGRADED!"
                                , speedWeaponUpgrade, timeWeaponUpgrade, fontWeaponUpgrade, brushWeaponUpgrade, true, 0, Latches)); // frmSuitShoot.cs:3137-3139
                }
            }

            foreach (var e in game.Events.OfType<StageMessages>())
            {
                AddStageMessages(e.stageDescription, e.stageMessage); // frmSuitShoot.cs:4554-4564
            }

            // UpdateArrays' compaction (UpdateGame :3047 runs before CollisionDetection :2016).
            DustBits.Compact(); // frmSuitShoot.cs:4716-4759
            Particles.Compact(); // frmSuitShoot.cs:4764-4807
            ExParticles.Compact(); // frmSuitShoot.cs:4812-4855
            ScreenMessages.Compact(); // frmSuitShoot.cs:4909-4952

            //Add particle effects!
            foreach (var e in game.Events.OfType<SuitDestroyed>())
            {
                for (int i = 0; i < e.ParticleCount; i++) // frmSuitShoot.cs:3356, :3458
                {
                    // EntityPool.Add is the numParticles < MaxNumParticles guard (frmSuitShoot.cs:3358, :3460).
                    Particles.Add(new Particle(e.X, e.Y, e.XSpeed, e.YSpeed, rnd)); // frmSuitShoot.cs:3360-3361, :3462-3463
                }
            }

            if (game.Events.OfType<PowerUpCollected>().Any())
            {
                if ((ScreenMessages.Count < MaxNumFlashingScreenMessages) && (!Latches.boolIsPowerUp)) // frmSuitShoot.cs:3579
                {
                    Latches.boolIsPowerUp = true; // frmSuitShoot.cs:3581
                    ScreenMessages.Add(new FlashingTextDisplay(PowerUpCollectedx, PowerUpCollectedy, "Super Weapon Upgrade Collected"
                                , speedPowerUpCollected, timePowerUpCollected, fontPowerUpCollected, brushPowerUpCollected, true, 1, Latches)); // frmSuitShoot.cs:3582-3584
                }
            }

            AddDustBits(PlayerYSpeed); // frmSuitShoot.cs:2017
        }

        // AnimateAndDraw's updates (they ran while paused too).

        //DRAWING THE PARTICLES
        for (int i = 0; i < Particles.Count; i++) // frmSuitShoot.cs:5308
        {
            Particles[i]!.Update(time, ShipRestSpeed, PlayerYSpeed); // frmSuitShoot.cs:5310
        }

        //DRAWING THE SHIP (the exhaust loop sits inside it)
        if (PlayerALIVE) // frmSuitShoot.cs:5337
        {
            //DRAWING THE EXHAUST PARTICLES
            for (int i = 0; i < ExParticles.Count; i++) // frmSuitShoot.cs:5532
            {
                ExParticles[i]!.Update(time, PlayerX); // frmSuitShoot.cs:5534
            }
        }

        //DRAWING SCREEN MESSAGES!
        for (int i = 0; i < ScreenMessages.Count; i++) // frmSuitShoot.cs:5665
        {
            if (ScreenMessages[i]!.ALIVE) // frmSuitShoot.cs:5667
            {
                ScreenMessages[i]!.Update(time); // frmSuitShoot.cs:5669
            }
        }

        //WRITE IN THE TOP BAR TEXT
        if (!game.GAME_Over) // frmSuitShoot.cs:5875
        {
            int intTemp2 = (GAME_TotalTime - game.GAME_CurrentTime) / 1000; // frmSuitShoot.cs:5883
            //If close to destruction lets addin a warning!
            if ((intTemp2 < 20) && (PlayerALIVE)) // frmSuitShoot.cs:5885
            {
                if (((ScreenMessages.Count < MaxNumFlashingScreenMessages)) && (!Latches.boolIsTimeLeft)) // frmSuitShoot.cs:5887
                {
                    Latches.boolIsTimeLeft = true; // frmSuitShoot.cs:5889
                    ScreenMessages.Add(new FlashingTextDisplay(TimeLeftx, TimeLefty, "WARNING - SHIP DESTRUCTION IMMINENT"
                        , speedTimeLeft, timeTimeLeft, fontTimeLeft, brushTimeLeft, true, 3, Latches)); // frmSuitShoot.cs:5890-5892
                }
            }
        }
    }
}
