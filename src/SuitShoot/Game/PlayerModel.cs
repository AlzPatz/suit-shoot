using SuitShoot.Engine;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>
/// The player's ship as a pure model, ported line by line from frmSuitShoot.cs: input and movement (Input(),
/// :6408-6595), gun, health and shield energies (UpdateEnergies(), :2095-2251), firing as <see cref="ShotEvent"/>s,
/// damage (CollisionDetection(), :3404-3418 and :3469-3483), JudderShip (:3178-3189) and the 200 ms hit flash.
/// </summary>
/// <remarks>
/// <para><see cref="Step"/> is the player's share of one not-paused frame of GameLoop (frmSuitShoot.cs:1912-2016), in
/// the 2009 order: the MouseMove event of the previous DoEvents (:6763), the super-gun timer (:1926-1938),
/// <c>ShipHitCount += timeamount</c> (:1990), Input() (:2012), UpdateEnergies() (:2014), then the player part of
/// UpdateGame() (:2015 → :2953-2995).</para>
/// <para>Time mapping (Q1): <c>frameTIME</c> → <see cref="StepTime.Seconds"/>; <c>timeamount</c> and
/// <c>frameCurrentTime − frameLastTime</c> → <see cref="StepTime.Ms"/>.</para>
/// <para>Left out here: exhaust particles (:2962-2977) and the FlashingTextDisplay latches. GameModel (P1e) owns the
/// explosion frames (:2173-2197), GAME_Over/boolJustGameOver (:2145-2146) and raises the SUPER WEAPON ACTIVE message
/// (:1942-1948) from <see cref="SuperWeaponActiveDue"/>; the final-stage end (:3071-3073) calls <see cref="EndOfGame"/>.
/// P1f reads <see cref="Warnings"/>.</para>
/// </remarks>
public sealed class PlayerModel
{
    private readonly FastRandom rnd;
    private readonly List<ShotEvent> shots = new();
    private readonly List<PlayerWarning> warnings = new();

    /// <summary>frmSuitShoot.cs:61, set at :1466.</summary>
    public double PlayerYInitial { get; internal set; } // (internal set: draw tests place the ship)

    public double PlayerX { get; internal set; } // frmSuitShoot.cs:271 (internal set: draw tests place the ship)
    public double PlayerY { get; internal set; } // frmSuitShoot.cs:272 (internal set: draw tests place the ship)
    public double PlayerXSpeed { get; private set; } // frmSuitShoot.cs:273
    public double PlayerYSpeed { get; private set; } // frmSuitShoot.cs:274

    public bool PlayerALIVE { get; internal set; } // frmSuitShoot.cs:284 (internal set: the debug keys, frmSuitShoot.cs:6715, :6720)

    public double PlayerHealth { get; internal set; } // frmSuitShoot.cs:289 (mutable state, starts at GameConstants.PlayerHealth) (internal set: the debug keys, frmSuitShoot.cs:6717)
    public double PlayerShield { get; private set; } // frmSuitShoot.cs:290 (mutable state, starts at GameConstants.PlayerShield)

    public double MaxLinearHealth { get; private set; } // frmSuitShoot.cs:298
    public double MaxLinearShield { get; private set; } // frmSuitShoot.cs:299
    public double LinearHealth { get; private set; } // frmSuitShoot.cs:300
    public double LinearShield { get; private set; } // frmSuitShoot.cs:301

    public int ShipHitCount { get; private set; } // frmSuitShoot.cs:305
    public bool boolShipHit { get; internal set; } // frmSuitShoot.cs:306 (internal set: draw tests set the hit flash)
    public int shipJudderMovement { get; private set; } // frmSuitShoot.cs:308

    public double RealGunEnergy { get; private set; } // frmSuitShoot.cs:338 (mutable state, starts at GameConstants.RealGunEnergy)
    public double LinearGunEnergy { get; private set; } // frmSuitShoot.cs:339
    public double MaxLinearEnergy { get; private set; } // frmSuitShoot.cs:342
    public bool boolJustChangedMaxGunEnergy { get; private set; } // frmSuitShoot.cs:344

    public bool cHealth { get; private set; } // frmSuitShoot.cs:215
    public bool cShield { get; private set; } // frmSuitShoot.cs:216

    public double bulletTImeCount { get; private set; } // frmSuitShoot.cs:259

    public int playerPowerLevel { get; internal set; } // frmSuitShoot.cs:488 (internal set: the debug keys, frmSuitShoot.cs:6726-6734)
    public GunType playerGunType { get; internal set; } // frmSuitShoot.cs:489 (internal set: the debug keys, frmSuitShoot.cs:6740-6750)

    public int GAME_CurrentStage { get; private set; } // frmSuitShoot.cs:514

    public int PlayerNumberSuperBoost { get; private set; } // frmSuitShoot.cs:657
    public bool boolIsSuperGun { get; private set; } // frmSuitShoot.cs:662
    public int TimeCountSuperGun { get; private set; } // frmSuitShoot.cs:664

    /// <summary>
    /// True when the last <see cref="Step"/> reached the SUPER WEAPON ACTIVE message point (frmSuitShoot.cs:1942): alive,
    /// super gun on and still on after the timer check. The <c>!FlashingTextDisplay.boolIsSuperGun</c> latch is P1f's.
    /// </summary>
    public bool SuperWeaponActiveDue { get; private set; }

    /// <summary>The bullets fired during the last <see cref="Step"/> (cleared at the start of every step).</summary>
    public IReadOnlyList<ShotEvent> Shots => shots;

    /// <summary>The warnings raised during the last <see cref="Step"/> (cleared at the start of every step).</summary>
    public IReadOnlyList<PlayerWarning> Warnings => warnings;

    /// <summary>A fresh player: ResetGameVariables (frmSuitShoot.cs:1463-1535) and the gauge init (:1164-1170).</summary>
    public PlayerModel(FastRandom rnd)
    {
        this.rnd = rnd;

        //Initial player starting places
        PlayerYInitial = 1.0 * ((GAMEHEIGHT - ShipDistanceFromBottom) - (ShipHeight)); // frmSuitShoot.cs:1466
        PlayerY = PlayerYInitial; // frmSuitShoot.cs:1467

        PlayerX = 1.0 * (GAMEWIDTH / 2); // frmSuitShoot.cs:1469
        //Set so can fire right away
        bulletTImeCount = TimeBetweenBullets[BLUE]; // frmSuitShoot.cs:1471

        PlayerALIVE = true; // frmSuitShoot.cs:1480
        PlayerHealth = GameConstants.PlayerHealth; // frmSuitShoot.cs:1481
        PlayerShield = GameConstants.PlayerShield; // frmSuitShoot.cs:1482

        ShipHitCount = 0; // frmSuitShoot.cs:1484
        RealGunEnergy = GameConstants.RealGunEnergy; // frmSuitShoot.cs:1485
        boolJustChangedMaxGunEnergy = false; // frmSuitShoot.cs:1486

        playerPowerLevel = BLUE; // frmSuitShoot.cs:1504
        playerGunType = GunType.SINGLE; // frmSuitShoot.cs:1505

        GAME_CurrentStage = 0; // frmSuitShoot.cs:1512

        PlayerNumberSuperBoost = 0; // frmSuitShoot.cs:1524
        TimeCountSuperGun = 0; // frmSuitShoot.cs:1526
        boolIsSuperGun = false; // frmSuitShoot.cs:1531

        boolShipHit = false; // frmSuitShoot.cs:306
        shipJudderMovement = 0; // frmSuitShoot.cs:308
        cHealth = false; // frmSuitShoot.cs:215
        cShield = false; // frmSuitShoot.cs:216

        //Sort out bullet energy set up
        MaxLinearEnergy = Math.Pow(MaxRealEnergy, 1 / 3d); // frmSuitShoot.cs:1164
        LinearGunEnergy = Math.Pow(RealGunEnergy, 1 / 3d); // frmSuitShoot.cs:1165

        MaxLinearHealth = Math.Pow(PlayerMaxHealth, 1 / 3d); // frmSuitShoot.cs:1167
        LinearHealth = Math.Pow(PlayerHealth, 1 / 3d); // frmSuitShoot.cs:1168
        // 2009 quirk kept: the shield gauge is computed from PlayerMaxHealth / PlayerHealth.
        MaxLinearShield = Math.Pow(PlayerMaxHealth, 1 / 3d); // frmSuitShoot.cs:1169
        LinearShield = Math.Pow(PlayerHealth, 1 / 3d); // frmSuitShoot.cs:1170
    }

    /// <summary>
    /// The player's share of one not-paused frame (frmSuitShoot.cs:1912-2016), in the 2009 order.
    /// </summary>
    /// <param name="input">This step's buttons and mouse.</param>
    /// <param name="time">The step; <see cref="StepTime.Seconds"/> replaces frameTIME, <see cref="StepTime.Ms"/> the ms sources.</param>
    /// <param name="numPBullets">Live player bullets, for the pool guards of frmSuitShoot.cs:6473, :6505, :6535 (P1e passes it).</param>
    public void Step(InputState input, StepTime time, int numPBullets = 0)
    {
        shots.Clear();
        warnings.Clear();
        SuperWeaponActiveDue = false;

        // The MouseMove event ran in the DoEvents before this frame (frmSuitShoot.cs:2076): a direct set.
        if (input.MouseMoved) PlayerX = input.MouseX; // frmSuitShoot.cs:6763

        if (PlayerALIVE) // frmSuitShoot.cs:1917-1923
        {
            //UPdate timer if supergun being used
            if (boolIsSuperGun) // frmSuitShoot.cs:1926
            {
                playerPowerLevel = YELLOW;//ensure on correct power level // frmSuitShoot.cs:1928
                TimeCountSuperGun += time.Ms; // frmSuitShoot.cs:1929 (frameCurrentTime - frameLastTime → Ms)

                if (TimeCountSuperGun > TimeOfSuperGunMS) // frmSuitShoot.cs:1931
                {
                    //Stop the gun
                    boolIsSuperGun = false; // frmSuitShoot.cs:1934
                    TimeCountSuperGun = 0; // frmSuitShoot.cs:1935
                    //Reset Power Levek
                    playerPowerLevel = stageGunSelection[1, GAME_CurrentStage]; //This stages power level // frmSuitShoot.cs:1937
                }

                //Now if using super gun, write to screen! (the message itself is GameModel's SuperWeaponActive event)
                if (boolIsSuperGun) SuperWeaponActiveDue = true; // frmSuitShoot.cs:1942 (PlayerALIVE is the enclosing branch)
            }
        }

        if (boolShipHit) ShipHitCount += time.Ms; //Update counter of hit if hit // frmSuitShoot.cs:1990 (timeamount → Ms)

        Input(input, numPBullets); // frmSuitShoot.cs:2012
        UpdateEnergies(input); // frmSuitShoot.cs:2014
        UpdateGame(); // frmSuitShoot.cs:2015
    }

    /// <summary>frmSuitShoot.cs:6408-6595, frameTIME → Seconds.</summary>
    private void Input(InputState input, int numPBullets)
    {
        const double frameTIME = StepTime.Seconds;
        bool RIGHT = input.Right;
        bool LEFT = input.Left;
        bool FIRE = input.Firing;
        bool THRUST = input.Thrusting;
        bool SUPERGUN = input.SuperGun;

        //ONLY TAKE INPUT IF PLAYER IS ALIVE
        if (PlayerALIVE) // frmSuitShoot.cs:6411
        {
            //Super Gun
            if (SUPERGUN) // frmSuitShoot.cs:6415
            {
                if ((!boolIsSuperGun) && (PlayerNumberSuperBoost > 0)) // frmSuitShoot.cs:6417
                {
                    boolIsSuperGun = true; // frmSuitShoot.cs:6419
                    PlayerNumberSuperBoost--; // frmSuitShoot.cs:6420
                    TimeCountSuperGun = 0; //reset timer // frmSuitShoot.cs:6421
                    //Ensure power level is on YELLOW
                    playerPowerLevel = YELLOW; // frmSuitShoot.cs:6423
                }
            }

            //Take the input and work it all out
            //Make sure not both together
            if ((RIGHT) && (LEFT)) // frmSuitShoot.cs:6429
            { //Decelerate
                PlayerXSpeed = PlayerXSpeed / (1.0 + (HorizontalBrakingFactor * frameTIME)); // frmSuitShoot.cs:6431
            }
            else
            {
                if (RIGHT) PlayerXSpeed += (PlayerXAcceleration * frameTIME); // frmSuitShoot.cs:6435
                if (LEFT) PlayerXSpeed -= (PlayerXAcceleration * frameTIME); // frmSuitShoot.cs:6436
            }

            if ((!RIGHT) && (!LEFT)) PlayerXSpeed = PlayerXSpeed / (1.0 + (HorizontalBrakingFactor * frameTIME)); // frmSuitShoot.cs:6439

            PlayerX += (PlayerXSpeed * frameTIME); // frmSuitShoot.cs:6441 (moves with the unclamped speed)

            //Limit the speed
            if (PlayerXSpeed < 0) // frmSuitShoot.cs:6444
            {
                if (PlayerXSpeed < -HorizontalMaxSpeed) PlayerXSpeed = -HorizontalMaxSpeed; // frmSuitShoot.cs:6446
            }
            else
            {
                if (PlayerXSpeed > HorizontalMaxSpeed) PlayerXSpeed = HorizontalMaxSpeed; // frmSuitShoot.cs:6450
            }

            //Make Sure not moving to far
            // Deviation (decision 2026-11-11): the centre's walls are 0 and GAMEWIDTH (300); 2009 used 21 and 272
            // ((ShipWidth / 2) + 1 and (GAMEWIDTH - FormEdgeBar) - (ShipWidth / 2)). The bounce is 2009's.
            if (PlayerX < PlayerXMinimum) // frmSuitShoot.cs:6455 (2009: < 21)
            {
                PlayerX = PlayerXMinimum; // frmSuitShoot.cs:6457 (2009: 21)
                PlayerXSpeed = -PlayerXSpeed / 2; //Smash to a stop at the wall // frmSuitShoot.cs:6458
            }
            if (PlayerX > PlayerXMaximum) // frmSuitShoot.cs:6460 (2009: > 272)
            {
                PlayerX = PlayerXMaximum; // frmSuitShoot.cs:6462 (2009: 272)
                PlayerXSpeed = -PlayerXSpeed / 2; //Smash to a stop at the wall // frmSuitShoot.cs:6463
            }

            //Work out if firing
            if (FIRE) // frmSuitShoot.cs:6467
            {
                // CONSTANTBULLETSPEED is const false (frmSuitShoot.cs:262), so only the else branches
                // (frmSuitShoot.cs:6493-6495, :6525-6526, :6549) are live; the true branches are :6487-6489, :6519-6520, :6547.
                // bmpShip.Height / 2 is ShipHeight / 2 = 22 (bmpShip = ShipNewSmallest, frmSuitShoot.cs:1137).
                switch (playerGunType) // frmSuitShoot.cs:6469
                {
                    case GunType.TRIPLE:

                        if (numPBullets < (MaxnumberOfPbullets - 3)) // frmSuitShoot.cs:6473
                        {
                            if (bulletTImeCount > (TimeBetweenBullets[playerPowerLevel]
                                + ((TimeBetweenBullets[playerPowerLevel] * EnergySlowDownMultiple) * (1.0 - (RealGunEnergy / MaxRealEnergy))))) // frmSuitShoot.cs:6476-6477
                            {
                                bulletTImeCount = 0; // frmSuitShoot.cs:6479

                                //Fire A Bullet and use up energy
                                RealGunEnergy -= BulletEnergyCost[playerPowerLevel]; // frmSuitShoot.cs:6482
                                if (RealGunEnergy < 1) RealGunEnergy = 1; // frmSuitShoot.cs:6483

                                shots.Add(new ShotEvent(PlayerX, PlayerY - (ShipHeight / 2), 0, speedBullet - PlayerYSpeed, playerPowerLevel)); // frmSuitShoot.cs:6493
                                shots.Add(new ShotEvent(PlayerX - 8, PlayerY, 0, speedBullet - PlayerYSpeed, playerPowerLevel)); // frmSuitShoot.cs:6494
                                shots.Add(new ShotEvent(PlayerX + 8, PlayerY, 0, speedBullet - PlayerYSpeed, playerPowerLevel)); // frmSuitShoot.cs:6495
                            }
                        }
                        break;

                    case GunType.DOUBLE:

                        if (numPBullets < (MaxnumberOfPbullets - 2)) // frmSuitShoot.cs:6505
                        {
                            if (bulletTImeCount > (TimeBetweenBullets[playerPowerLevel]
                             + ((TimeBetweenBullets[playerPowerLevel] * EnergySlowDownMultiple) * (1 - (RealGunEnergy / MaxRealEnergy))))) // frmSuitShoot.cs:6508-6509
                            {
                                //Fire A Bullet and use up energy
                                RealGunEnergy -= BulletEnergyCost[playerPowerLevel]; // frmSuitShoot.cs:6512
                                if (RealGunEnergy < 1) RealGunEnergy = 1; //not going to let it hit 0 for rectangle drawing // frmSuitShoot.cs:6513

                                bulletTImeCount = 0; // frmSuitShoot.cs:6515

                                shots.Add(new ShotEvent(PlayerX - 4, PlayerY - 5, 0, speedBullet - PlayerYSpeed, playerPowerLevel)); // frmSuitShoot.cs:6525
                                shots.Add(new ShotEvent(PlayerX + 4, PlayerY - 5, 0, speedBullet - PlayerYSpeed, playerPowerLevel)); // frmSuitShoot.cs:6526
                            }
                        }
                        break;

                    case GunType.SINGLE:
                        if (numPBullets < MaxnumberOfPbullets) // frmSuitShoot.cs:6535
                        {
                            if (bulletTImeCount > (TimeBetweenBullets[playerPowerLevel]
                                 + ((TimeBetweenBullets[playerPowerLevel] * EnergySlowDownMultiple) * (1 - (RealGunEnergy / MaxRealEnergy))))) // frmSuitShoot.cs:6538-6539
                            {
                                //Fire A Bullet and use up energy
                                RealGunEnergy -= BulletEnergyCost[playerPowerLevel]; // frmSuitShoot.cs:6542
                                if (RealGunEnergy < 1) RealGunEnergy = 1; // frmSuitShoot.cs:6543

                                bulletTImeCount = 0; // frmSuitShoot.cs:6545
                                shots.Add(new ShotEvent(PlayerX, PlayerY - (ShipHeight / 2), 0, speedBullet - PlayerYSpeed, playerPowerLevel)); // frmSuitShoot.cs:6549
                            }
                        }
                        break;
                }
                if (boolIsSuperGun) RealGunEnergy = MaxRealEnergy; //if super gun then energy is max! // frmSuitShoot.cs:6556
            }

            if (THRUST) // frmSuitShoot.cs:6559
            {
                //So do the acceleration
                PlayerYSpeed += YAcc * frameTIME; // frmSuitShoot.cs:6562
                if (PlayerYSpeed > MaxYSpeed) PlayerYSpeed = MaxYSpeed; // frmSuitShoot.cs:6564
            }
            else
            {
                // The YDec and ShipBrakingFactor lines here are commented out in 2009 (frmSuitShoot.cs:6570-6576, :6579-6580).
                PlayerYSpeed -= YAcc * frameTIME; // frmSuitShoot.cs:6578
                if (PlayerYSpeed < 0) PlayerYSpeed = 0; // frmSuitShoot.cs:6581
            }
        }
        else
        {
            //When Dead Slow down craft/vision speed (Same as above)
            //Curved
            PlayerYSpeed = PlayerYSpeed / (1 + (ShipBrakingFactor * frameTIME)); // frmSuitShoot.cs:6590
            //Do Linear bit to hurry the stopping up if near 0
            PlayerYSpeed -= YDec; // frmSuitShoot.cs:6592
            if (PlayerYSpeed < 0) PlayerYSpeed = 0; // frmSuitShoot.cs:6593
        }
    }

    /// <summary>frmSuitShoot.cs:2095-2251 without the explosion frames (:2173-2197); frameTIME → Seconds.</summary>
    private void UpdateEnergies(InputState input)
    {
        const double frameTIME = StepTime.Seconds;
        bool FIRE = input.Firing;

        //GUN ENERGY
        if (boolJustChangedMaxGunEnergy) // frmSuitShoot.cs:2099
        {
            boolJustChangedMaxGunEnergy = false; // frmSuitShoot.cs:2101
            MaxLinearEnergy = Math.Pow(MaxRealEnergy, 1 / 3d); // frmSuitShoot.cs:2103
        }

        LinearGunEnergy = Math.Pow(RealGunEnergy, 1 / 3d); // frmSuitShoot.cs:2108

        if (!FIRE) // frmSuitShoot.cs:2110
        {
            //Recharge if not firing
            if (PlayerALIVE) // frmSuitShoot.cs:2113
            {
                LinearGunEnergy += frameTIME * (MaxLinearEnergy / (1.0 * RechargeTime)); // frmSuitShoot.cs:2115
            }
            else LinearGunEnergy = 0; //if dead no energy in anything // frmSuitShoot.cs:2117

            if (LinearGunEnergy > MaxLinearEnergy) LinearGunEnergy = MaxLinearEnergy; // frmSuitShoot.cs:2119
        }

        RealGunEnergy = LinearGunEnergy * LinearGunEnergy * LinearGunEnergy; // frmSuitShoot.cs:2123
        //Check if need to say something (the !FlashingTextDisplay.boolIsLowWeapon latch is P1f's)
        if ((((1.0 * RealGunEnergy) / (1.0 * MaxRealEnergy)) < 0.2) && PlayerALIVE) // frmSuitShoot.cs:2125
        {
            warnings.Add(PlayerWarning.LowPower); // frmSuitShoot.cs:2129 "LOW POWER"
        }

        //Just before we update energies lets make sure that we are not dead
        // (2009 guards on !GAME_Over; PlayerALIVE gives the same once-only effect here, GAME_Over is P1e's.)
        if ((PlayerHealth <= 0) && PlayerALIVE) // frmSuitShoot.cs:2138
        {
            PlayerALIVE = false; // frmSuitShoot.cs:2140
            PlayerXSpeed = 0; //Stop it so doesnt look silly // frmSuitShoot.cs:2141
            //Set sheild to nothing
            PlayerShield = 0; // frmSuitShoot.cs:2143
        }

        //HEALTH ENERGY
        LinearHealth = Math.Pow(PlayerHealth, 1 / 3d); // frmSuitShoot.cs:2153

        //Recharge
        if (PlayerALIVE) LinearHealth += frameTIME * (MaxLinearHealth / (1.0 * PlayerHealthRechargeTime)); // frmSuitShoot.cs:2156

        if (LinearHealth > MaxLinearHealth) LinearHealth = MaxLinearHealth; // frmSuitShoot.cs:2158

        //SHIELD ENERGY
        LinearShield = Math.Pow(PlayerShield, 1 / 3d); // frmSuitShoot.cs:2164

        //Recharge
        if (PlayerALIVE) LinearShield += frameTIME * (MaxLinearShield / (1.0 * PlayerShieldRechargeTime)); // frmSuitShoot.cs:2167

        if (LinearShield > MaxLinearShield) LinearShield = MaxLinearShield; // frmSuitShoot.cs:2169

        PlayerHealth = LinearHealth * LinearHealth * LinearHealth; // frmSuitShoot.cs:2200

        if (((1.0 * PlayerHealth) / (1.0 * PlayerMaxHealth)) < 0.25) // frmSuitShoot.cs:2202
        {
            cHealth = true; // frmSuitShoot.cs:2204
        }
        else
            cHealth = false; // frmSuitShoot.cs:2207

        PlayerShield = LinearShield * LinearShield * LinearShield; // frmSuitShoot.cs:2209

        if (((1.0 * PlayerShield) / (1.0 * PlayerMaxShield)) < 0.10) // frmSuitShoot.cs:2211
        {
            cShield = true; // frmSuitShoot.cs:2213
        }
        else
            cShield = false; // frmSuitShoot.cs:2216

        //Check if we need low shield/energy message on screen (the !boolIsLowHealthOrShield latch is P1f's)
        if (PlayerALIVE) // frmSuitShoot.cs:2219
        {
            if (cHealth) // frmSuitShoot.cs:2223
            {
                warnings.Add(PlayerWarning.HullCritical); // frmSuitShoot.cs:2228 "HULL CRITICAL"
            }
            else
            {
                if (cShield) // frmSuitShoot.cs:2237
                {
                    warnings.Add(PlayerWarning.ShieldCritical); // frmSuitShoot.cs:2241 "SHIELD CRITICAL"
                }
            }
        }
    }

    /// <summary>The player part of UpdateGame() (frmSuitShoot.cs:2953-2995); exhaust particles (:2962-2977) are not here.</summary>
    private void UpdateGame()
    {
        if (PlayerALIVE) // frmSuitShoot.cs:2957
        {
            //Move ship forward depending on speed
            PlayerY = PlayerYInitial - (maxDistanceMoveForward * (PlayerYSpeed / MaxYSpeed)); // frmSuitShoot.cs:2960
        }

        //If we are hit and is past time then stop hit
        if (boolShipHit) // frmSuitShoot.cs:2982
        {
            //DO some juddering!
            JudderShip(); // frmSuitShoot.cs:2985

            if (ShipHitCount > ShipHitDuration) // frmSuitShoot.cs:2987
            {
                boolShipHit = false; // frmSuitShoot.cs:2989
            }
        }

        //Let bullet timer count tick up
        bulletTImeCount += StepTime.Seconds; // frmSuitShoot.cs:2995 (frameTIME → Seconds)
    }

    /// <summary>frmSuitShoot.cs:3178-3189, with the model's seeded FastRandom.</summary>
    private void JudderShip()
    {
        bool boolTemp = false; // frmSuitShoot.cs:3180
        int intTemp;

        do
        {
            intTemp = rnd.Next(2 * maxJudderStep + 1) - (maxJudderStep); // frmSuitShoot.cs:3184
            if (((shipJudderMovement + intTemp) <= maxJudderMovement) && ((shipJudderMovement + intTemp) >= -maxJudderMovement)) boolTemp = true; // frmSuitShoot.cs:3185
        } while (!boolTemp); // frmSuitShoot.cs:3186
        shipJudderMovement += intTemp; // frmSuitShoot.cs:3187
        PlayerX += intTemp; // frmSuitShoot.cs:3188
    }

    /// <summary>
    /// An enemy bullet hit (frmSuitShoot.cs:3404-3418). Shield first: when the shield holds less than
    /// BulletDamageToShield it is left alone and the full BulletDamageToHealth lands on health. Only while alive
    /// (the loop sits inside <c>if (PlayerALIVE)</c>, frmSuitShoot.cs:3374).
    /// </summary>
    public void TakeBulletHit()
    {
        if (!PlayerALIVE) return; // frmSuitShoot.cs:3374

        //We have hit!
        boolShipHit = true; // frmSuitShoot.cs:3404
        ShipHitCount = 0; // frmSuitShoot.cs:3405
        shipJudderMovement = 0; //reset judder movement // frmSuitShoot.cs:3406

        //Cause Damage
        if (PlayerShield >= BulletDamageToShield) // frmSuitShoot.cs:3409
        {
            PlayerShield -= BulletDamageToShield; // frmSuitShoot.cs:3411
            if (PlayerShield < 0) PlayerShield = 0; // frmSuitShoot.cs:3412
        }
        else
        {
            PlayerHealth -= BulletDamageToHealth; // frmSuitShoot.cs:3416
            if (PlayerHealth < 0) PlayerHealth = 0; // frmSuitShoot.cs:3417
        }
    }

    /// <summary>
    /// A collision with an enemy suit (frmSuitShoot.cs:3469-3483), the same rule with CollisionDamageToShield /
    /// CollisionDamageToHealth. Only while alive (frmSuitShoot.cs:3374).
    /// </summary>
    public void TakeCollisionHit()
    {
        if (!PlayerALIVE) return; // frmSuitShoot.cs:3374

        //We have hit!
        boolShipHit = true; // frmSuitShoot.cs:3469
        ShipHitCount = 0; // frmSuitShoot.cs:3470
        shipJudderMovement = 0; //reset judder movement // frmSuitShoot.cs:3471

        //Cause Damage
        if (PlayerShield >= CollisionDamageToShield) // frmSuitShoot.cs:3474
        {
            PlayerShield -= CollisionDamageToShield; // frmSuitShoot.cs:3476
            if (PlayerShield < 0) PlayerShield = 0; // frmSuitShoot.cs:3477
        }
        else
        {
            PlayerHealth -= CollisionDamageToHealth; // frmSuitShoot.cs:3481
            if (PlayerHealth < 0) PlayerHealth = 0; // frmSuitShoot.cs:3482
        }
    }

    /// <summary>
    /// Enter a stage's gun (frmSuitShoot.cs:3166-3167): row 0 of stageGunSelection is the gun type, row 1 the power
    /// level (as also read at :3129-3130 and :1937).
    /// </summary>
    public void SetStage(int stage)
    {
        GAME_CurrentStage = stage;
        playerGunType = (GunType)stageGunSelection[0, GAME_CurrentStage]; // frmSuitShoot.cs:3166
        playerPowerLevel = stageGunSelection[1, GAME_CurrentStage]; // frmSuitShoot.cs:3167
    }

    /// <summary>
    /// The last stage timed out (frmSuitShoot.cs:3071-3073, "Ensure guages reset!"): health, shield and alive go to zero.
    /// GameModel sets GAME_Over/boolJustGameOver/boolCheckedTime around it (:3067, :3075-3076).
    /// </summary>
    public void EndOfGame()
    {
        PlayerHealth = 0; // frmSuitShoot.cs:3071
        PlayerShield = 0; // frmSuitShoot.cs:3072
        PlayerALIVE = false; // frmSuitShoot.cs:3073
    }

    /// <summary>A SUPERWEAPON power-up was picked up (frmSuitShoot.cs:3569-3573); the pickup message is P1f's.</summary>
    public void CollectSuperBoost()
    {
        PlayerNumberSuperBoost++; // frmSuitShoot.cs:3569
        if (PlayerNumberSuperBoost > 4) // frmSuitShoot.cs:3570 (literal 4 in 2009)
        {
            PlayerNumberSuperBoost = 4; // frmSuitShoot.cs:3572
        }
    }
}
