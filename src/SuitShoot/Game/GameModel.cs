using SuitShoot.Engine;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>
/// One game in progress: the not-paused block of the GAME branch of GameLoop (frmSuitShoot.cs:1912-2022) as a pure
/// fixed step, tying together the player (<see cref="PlayerModel"/>), the pools (<see cref="GamePools"/>) and
/// spawning (<see cref="SpawnSystem"/>), with UpdateGame (:2953-3048), UpdateGameStage (:3052-3176), UpdateArrays
/// (:4540-4895) and CollisionDetection (:3266-3597). The 2009 names are kept.
/// </summary>
/// <remarks>
/// <para>Time mapping (Q1): <c>frameTIME</c> → <see cref="StepTime.Seconds"/>; <c>timeamount</c>,
/// <c>frameCurrentTime − frameLastTime</c> and <c>frameTimer.ElapsedMilliseconds − frameFPSlasttime</c> →
/// <see cref="StepTime.Ms"/>.</para>
/// <para>Effects and messages are raised as <see cref="Events"/> for P1f; dust bits (:2017, :3030-3034), particles,
/// exhaust, the colour pulses (:1952-1983) and drawing are not here. The p key (:6610) is a later ticket's: it sets
/// <see cref="GAME_Paused"/>.</para>
/// </remarks>
public sealed class GameModel
{
    private readonly FastRandom rnd; // frmSuitShoot.cs:452 (one seeded instance shared with the player and spawning)
    private readonly List<GameEvent> events = new();

    //Temp bullet for the enemy AI's shots (frmSuitShoot.cs:393)
    private Bullet tempBullet = new Bullet(0, 0, 0, 0, 0); // frmSuitShoot.cs:393

    public PlayerModel Player { get; }
    public GamePools Pools { get; }
    public SpawnSystem Spawn { get; }

    public int PlayerScore { get; internal set; } // frmSuitShoot.cs:277, 0 at :1479 (internal set: tests place a score)

    public int TotalEnemiesKilledThisRound { get; internal set; } // frmSuitShoot.cs:601

    public int GAME_CurrentTime { get; internal set; } // frmSuitShoot.cs:511 (internal set: tests place it at GAME_TotalTime)
    public int GAME_CurrentDistance { get; internal set; } // frmSuitShoot.cs:512 (internal set: tests place it at a threshold)
    public int GAME_CurrentPSuedoDistanceLeft { get; private set; } // frmSuitShoot.cs:503

    /// <summary>frmSuitShoot.cs:514; <see cref="PlayerModel.SetStage"/> is the single writer.</summary>
    public int GAME_CurrentStage => Player.GAME_CurrentStage;

    public bool boolCurrentlyBetweenStages { get; private set; } // frmSuitShoot.cs:509
    public int GAME_CurrentPauseBetweenStages { get; private set; } // frmSuitShoot.cs:508

    public bool GAME_Over { get; private set; } // frmSuitShoot.cs:518
    public bool boolJustGameOver { get; internal set; } // frmSuitShoot.cs:519 (internal set: GameScreen clears it, :1788)
    public bool boolCheckedTime { get; private set; } // frmSuitShoot.cs:840

    public int playerExplosionFrame { get; internal set; } // frmSuitShoot.cs:355 (internal set: the debug keys, frmSuitShoot.cs:6721)
    public int playerExplosionFrameTimer { get; private set; } // frmSuitShoot.cs:357

    /// <summary>frmSuitShoot.cs:876. While true, <see cref="Step"/> does nothing (frmSuitShoot.cs:1913).</summary>
    public bool GAME_Paused { get; set; }

    /// <summary>The facts raised during the last <see cref="Step"/> (cleared at the start of every step).</summary>
    public IReadOnlyList<GameEvent> Events => events;

    /// <summary>
    /// A fresh game (ResetGameVariables, frmSuitShoot.cs:1463-1535): one seeded <paramref name="rnd"/> drives the
    /// player, spawning and the model's own draws, as the form's single rnd did (frmSuitShoot.cs:452).
    /// </summary>
    /// <param name="rnd">The game's seeded random source.</param>
    /// <param name="stages">The stage table; null means <see cref="StageTable.SetUpGameProperties"/>.</param>
    public GameModel(FastRandom rnd, StageProperties[]? stages = null)
    {
        stages ??= StageTable.SetUpGameProperties(); // frmSuitShoot.cs:1186
        this.rnd = rnd;
        Player = new PlayerModel(rnd);
        Pools = new GamePools();
        Spawn = new SpawnSystem(Pools, stages, rnd);

        PlayerScore = 0; // frmSuitShoot.cs:1479
        playerExplosionFrame = 1; // frmSuitShoot.cs:1488
        playerExplosionFrameTimer = 0; // frmSuitShoot.cs:1489
    }

    /// <summary>One not-paused frame of the GAME branch (frmSuitShoot.cs:1912-2022), in the 2009 order.</summary>
    public void Step(StepTime time, InputState input)
    {
        events.Clear();

        //THE STUFF THAT CANNOT BE DONE PAUSED!
        if (GAME_Paused) return; // frmSuitShoot.cs:1913

        //If Dead Update Explosion Frame Counter
        if (!Player.PlayerALIVE) // frmSuitShoot.cs:1917
        {
            playerExplosionFrameTimer += time.Ms; // frmSuitShoot.cs:1919 (frameCurrentTime - frameLastTime → Ms)
        }
        // The alive branch's super-gun timer (:1926-1938) and ShipHitCount (:1990) run inside Player.Step.

        //UPdate Current Time
        GAME_CurrentTime += time.Ms; // frmSuitShoot.cs:1995 (timeamount → Ms)
        //Update Current Distance (PlayerYSpeed as it is before Input(), :2012)
        double PlayerYSpeed = Player.PlayerYSpeed;
        GAME_CurrentDistance += (int)((ShipRestSpeed + PlayerYSpeed) * (StepTime.Seconds * 1000)); //* 1000 top rebase frameTIME to milliseconds // frmSuitShoot.cs:1997

        //Update Pseudo Distance Calculation (Distance to start of last stage!)
        GAME_CurrentPSuedoDistanceLeft = GAME_PsuedoDistance - (int)((1.0 * GAME_CurrentDistance / (1.0 * stage_Distance_Values[GAME_NumberOfStages - 2])) * 1.0 * GAME_PsuedoDistance); // frmSuitShoot.cs:2000
        if (GAME_CurrentPSuedoDistanceLeft < 0) GAME_CurrentPSuedoDistanceLeft = 0; // frmSuitShoot.cs:2001

        //Also update enemy deployment counter
        Spawn.AddDeploymentTime(time); // frmSuitShoot.cs:2004
        //And the stage pause bit!
        if (boolCurrentlyBetweenStages) // frmSuitShoot.cs:2006
        {
            GAME_CurrentPauseBetweenStages += time.Ms; // frmSuitShoot.cs:2008 (elapsed ms → Ms)
        }

        //GAME COMPONENTS
        // Input() :2012, UpdateEnergies() :2014 and the player part of UpdateGame() :2957-2995 (SoundManger :2013 is empty).
        Player.Step(input, time, Pools.PlayerBullets.Count); // frmSuitShoot.cs:2012-2015
        foreach (var s in Player.Shots)
        {
            Pools.PlayerBullets.Add(new Bullet(s.X, s.Y, s.XSpeed, s.YSpeed, s.ColourType)); // frmSuitShoot.cs:6487-6549
        }

        // UpdateEnergies' game-over latch; PlayerModel does :2140-2143 at the same point, and nothing between :2146 and
        // :2995 reads GAME_Over.
        if ((Player.PlayerHealth <= 0) && (!GAME_Over)) // frmSuitShoot.cs:2138
        {
            //End the Game!
            GAME_Over = true; // frmSuitShoot.cs:2145
            boolJustGameOver = true; // frmSuitShoot.cs:2146
        }

        //Now if using super gun, write to screen!
        if (Player.SuperWeaponActiveDue) events.Add(new SuperWeaponActive()); // frmSuitShoot.cs:1942-1948

        if (!Player.PlayerALIVE) // frmSuitShoot.cs:2173
        {
            //if dead we need animate the explosion frames
            if (playerExplosionFrameTimer > playerMillisecsBetweenExplosionFrames) // frmSuitShoot.cs:2176
            {
                //Silly place really, but if on frame 0 of explosion, let's shoot out the particles
                if (playerExplosionFrame == 1) // frmSuitShoot.cs:2179
                {
                    events.Add(new PlayerExploded(Player.PlayerX, Player.PlayerY)); // frmSuitShoot.cs:2181-2188 (numParticlesWhenDie particles)
                }

                playerExplosionFrameTimer = 0; // frmSuitShoot.cs:2192
                playerExplosionFrame++; // frmSuitShoot.cs:2193

                if (playerExplosionFrame > numPlayerExplosionFrames) playerExplosionFrame = 15; //END // frmSuitShoot.cs:2195
            }
        }

        UpdateGame(time); // frmSuitShoot.cs:2015 (the rest of UpdateGame, :2997-3047)
        CollisionDetection(); // frmSuitShoot.cs:2016
        // AddDustBits (:2017) is effects; the RIGHT/LEFT clearing (:2019-2020) is the input sampler's (see InputState).
    }

    /// <summary>The non-player rest of UpdateGame (frmSuitShoot.cs:2997-3047), after the player part (:2957-2995).</summary>
    private void UpdateGame(StepTime time)
    {
        // The ref arguments of CalculateAI, with the post-Input player values (:2998 follows :2960). CalculateAI never
        // writes the player values, so locals are equivalent to the form's fields.
        double PlayerX = Player.PlayerX;
        double PlayerY = Player.PlayerY;
        double PlayerXSpeed = Player.PlayerXSpeed;
        double PlayerYSpeed = Player.PlayerYSpeed;
        double frameTIME = StepTime.Seconds;
        double timeBetweenExplosionFramesRef = timeBetweenExplosionFrames;
        bool ENEMIESMOVEAFTERHITRef = ENEMIESMOVEAFTERHIT;
        double enemyBulletSpeedRef = enemyBulletSpeed;
        bool PlayerALIVE = Player.PlayerALIVE;

        //Make Enemies call their Update Methods (AI)
        for (int i = 0; i < Pools.Enemies.Count; i++) // frmSuitShoot.cs:2998
        {
            tempBullet.XSpeed = 0; //0 will be the check // frmSuitShoot.cs:3000
            Pools.Enemies[i]!.CalculateAI(ref PlayerX, ref PlayerY, ref PlayerXSpeed, ref frameTIME, ref timeBetweenExplosionFramesRef,
                ref ENEMIESMOVEAFTERHITRef, ref PlayerYSpeed, ref tempBullet, ref enemyBulletSpeedRef, ref PlayerALIVE, time); // frmSuitShoot.cs:3001-3002

            if (tempBullet.XSpeed != 0) // frmSuitShoot.cs:3004
            {
                //We can add a bullet! (EntityPool.Add is the numEBullets < MAXnumberOfEbullets guard, :3007)
                Pools.EnemyBullets.Add(new Bullet(tempBullet.XPosition, tempBullet.YPosition, tempBullet.XSpeed, tempBullet.YSpeed, RED)); // frmSuitShoot.cs:3007-3011
            }
        }
        //Make Bullets Move
        for (int i = 0; i < Pools.PlayerBullets.Count; i++) // frmSuitShoot.cs:3016
        {
            Pools.PlayerBullets[i]!.UpdateAsPlayerBullet(frameTIME, PlayerYSpeed); // frmSuitShoot.cs:3018-3019
        }
        for (int i = 0; i < Pools.EnemyBullets.Count; i++) // frmSuitShoot.cs:3021
        {
            Pools.EnemyBullets[i]!.UpdateAsEnemyBullet(frameTIME, PlayerYSpeed); // frmSuitShoot.cs:3023-3026
        }

        // Dust (:3030-3034) is effects (P1f/P2a).

        //Make PowerUps Move
        for (int k = 0; k < Pools.PowerUps.Count; k++) // frmSuitShoot.cs:3037
        {
            var p = Pools.PowerUps[k]!;
            p.YPos += ((p.YSpeed * frameTIME) + (PlayerYSpeed * DustSpeedScaler * frameTIME)); // frmSuitShoot.cs:3039
            if (p.YPos > GAMEHEIGHT + 100) p.Alive = false;//If off screen // frmSuitShoot.cs:3040
        }


        //Update the Game Status (Stages etc)
        UpdateGameStage(); // frmSuitShoot.cs:3045
        //Run Enemy Number, Creation and Placement Method, and Deadness
        UpdateArrays(); // frmSuitShoot.cs:3047
    }

    /// <summary>frmSuitShoot.cs:3052-3176.</summary>
    private void UpdateGameStage()
    {
        //This simply checks the current stage and distance (was timings) and adds one to the stage
        if (GAME_CurrentDistance > stage_Distance_Values[GAME_CurrentStage]) // frmSuitShoot.cs:3057
        {

            //If on last level
            if (GAME_CurrentStage == GAME_NumberOfStages - 1) // frmSuitShoot.cs:3061
            {
                //Need to ensure have reached max game time as will have longer on last level if boost
                if ((GAME_CurrentTime >= GAME_TotalTime) && (!GAME_Over)) // frmSuitShoot.cs:3064
                {
                    //Have reached the end of the game
                    GAME_Over = true; // frmSuitShoot.cs:3067
                    if (!boolCheckedTime) // frmSuitShoot.cs:3068
                    {
                        //Ensure guages reset!
                        Player.EndOfGame(); // frmSuitShoot.cs:3071-3073

                        boolJustGameOver = true; // frmSuitShoot.cs:3075
                        boolCheckedTime = true; // frmSuitShoot.cs:3076
                    }
                }
            }
            else//For all other stages
            {
                // Strict >; with 0 deployed the ratio is NaN and nothing drops (as in 2009).
                if (((1.0 * TotalEnemiesKilledThisRound) / (1.0 * Spawn.TotalEnemiesDeployedThisRound)) > Spawn.GAME_CurrentStageProperties.percentageNeedForPowerUp) // frmSuitShoot.cs:3083
                {
                    if (Pools.PowerUps.Count < MaxNumPowerUps) // frmSuitShoot.cs:3085
                    {
                        // Start Y is -PowerUpYSpeed and the fall speed the literal 100, verbatim.
                        Pools.PowerUps.Add(new PowerUp(rnd.Next(EnemeySpawnEdges, GAMEWIDTH - EnemeySpawnEdges), -PowerUpYSpeed, PowerUp.PowerUpType.SUPERWEAPON, 100)); // frmSuitShoot.cs:3087-3088
                    }
                }
                int newStage = GAME_CurrentStage + 1; // frmSuitShoot.cs:3091 (GAME_CurrentStage++; written by Player.SetStage below)

                // boolJustStageChange (:3092), TotalEnemiesDeployedThisRound = 0 (:3095), boolIsFirstRowOfFinalRow (:3103-3107),
                // GAME_CurrentFormationEnum (:3120) and the stage properties (:3123).
                Spawn.SetStage(newStage); // frmSuitShoot.cs:3092-3123

                //Reset the Killing Counters
                TotalEnemiesKilledThisRound = 0; // frmSuitShoot.cs:3096

                //Set up pause when changing levels
                boolCurrentlyBetweenStages = true; // frmSuitShoot.cs:3099
                GAME_CurrentPauseBetweenStages = 0; // frmSuitShoot.cs:3100

                //Now if we hit the first level, then we let it know we have hit for the first time
                if (newStage == GAME_NumberOfStages - 1) // frmSuitShoot.cs:3103
                {
                    //as is final stage then destroy all current enemies
                    for (int i = 0; i < Pools.Enemies.Count; i++) // frmSuitShoot.cs:3111
                    {
                        Pools.Enemies[i]!.JUSTDIE = true; // frmSuitShoot.cs:3113
                        Pools.Enemies[i]!.ISALIVE = false; // frmSuitShoot.cs:3114
                    }
                }

                //Check for changes in gun and weapon and display message
                bool Gun = false; // frmSuitShoot.cs:3126
                bool Power = false; // frmSuitShoot.cs:3127

                if (stageGunSelection[0, newStage] > stageGunSelection[0, newStage - 1]) Gun = true; // frmSuitShoot.cs:3129
                if (stageGunSelection[1, newStage] > stageGunSelection[1, newStage - 1]) Power = true; // frmSuitShoot.cs:3130


                if ((Gun || Power) && (Player.PlayerALIVE)) // frmSuitShoot.cs:3133
                {
                    events.Add(new WeaponUpgraded()); // frmSuitShoot.cs:3137 "WEAPON UPGRADED!"
                }

                //Ensure bullet and power levels are set correctly (also makes GAME_CurrentStage the new stage)
                Player.SetStage(newStage); // frmSuitShoot.cs:3166-3167
                // The Console.WriteLine (:3169) is dropped.
            }
        }
    }

    /// <summary>
    /// frmSuitShoot.cs:4540-4895: the end of the pause between stages, spawning, and the compaction of the four arrays.
    /// Dust, particles and exhaust (:4716-4860) are P1f's.
    /// </summary>
    private void UpdateArrays()
    {
        if (GAME_CurrentPauseBetweenStages > GAME_PauseBetweenStagesMS) // frmSuitShoot.cs:4546
        {
            //start game again
            boolCurrentlyBetweenStages = false; // frmSuitShoot.cs:4550
            GAME_CurrentPauseBetweenStages = 0; // frmSuitShoot.cs:4551

            //We have reached the new level so we should write the description to the screen!
            events.Add(new StageMessages(Spawn.GAME_CurrentStageProperties.stageDescription,
                Spawn.GAME_CurrentStageProperties.stageMessage)); // frmSuitShoot.cs:4556-4560
        }

        //If pausing between stages, do not add enemies!!
        if (!boolCurrentlyBetweenStages) // frmSuitShoot.cs:4568
        {
            Spawn.CalculateEnemiesToAdd(Player.PlayerYSpeed); // frmSuitShoot.cs:4570
        }

        Pools.Enemies.Compact(); // frmSuitShoot.cs:4573-4616
        Pools.PlayerBullets.Compact(); // frmSuitShoot.cs:4622-4630, :4645-4677
        Pools.EnemyBullets.Compact(); // frmSuitShoot.cs:4632-4640, :4679-4711
        Pools.PowerUps.Compact(); // frmSuitShoot.cs:4861-4895
    }

    /// <summary>
    /// frmSuitShoot.cs:3266-3597 verbatim. The 2009 bitmap sizes are the GameConstants of the same names; every half is
    /// an int division (BulletBlue 3, Enemy 9×11, ship hit box 13×14, Star 11, ship explosion 50) compared with doubles.
    /// </summary>
    internal void CollisionDetection()
    {
        //Work out the collisions between the bullets and the shapes
        int b; // frmSuitShoot.cs:3269
        int s; // frmSuitShoot.cs:3270

        //For the four expressions (makes it easier to write)
        bool A; // frmSuitShoot.cs:3273
        bool B;
        bool C;
        bool D;

        double PlayerX = Player.PlayerX;
        double PlayerY = Player.PlayerY;

        // 2009 does not test the bullet's own Alive here, so a spent bullet keeps hitting later suits in the same pass.
        for (b = 0; b < Pools.PlayerBullets.Count; b++) // frmSuitShoot.cs:3279
        {
            var bullet = Pools.PlayerBullets[b]!;
            //For each bullet
            for (s = 0; s < Pools.Enemies.Count; s++) // frmSuitShoot.cs:3284
            {
                var suit = Pools.Enemies[s]!;
                if (suit.ISALIVE) //Only if suit is not already dead // frmSuitShoot.cs:3286
                {
                    //For each enemy
                    if (((bullet.XPosition - (BulletBlueWidth / 2)) > (suit.XPosition - (EnemyWidth / 2))) &&
                        ((bullet.XPosition - (BulletBlueWidth / 2)) < (suit.XPosition + (EnemyWidth / 2)))) A = true; // frmSuitShoot.cs:3289-3290
                    else A = false;

                    if (((bullet.XPosition + (BulletBlueWidth / 2)) > (suit.XPosition - (EnemyWidth / 2))) &&
                    ((bullet.XPosition + (BulletBlueWidth / 2)) < (suit.XPosition + (EnemyWidth / 2)))) B = true; // frmSuitShoot.cs:3293-3294
                    else B = false;

                    if (((bullet.YPosition - (BulletBlueHeight / 2)) > (suit.YPosition - (EnemyHeight / 2))) &&
                       ((bullet.YPosition - (BulletBlueHeight / 2)) < (suit.YPosition + (EnemyHeight / 2)))) C = true; // frmSuitShoot.cs:3297-3298
                    else C = false;

                    if (((bullet.YPosition + (BulletBlueHeight / 2)) > (suit.YPosition - (EnemyHeight / 2))) &&
                       ((bullet.YPosition + (BulletBlueHeight / 2)) < (suit.YPosition + (EnemyHeight / 2)))) D = true; // frmSuitShoot.cs:3301-3302
                    else D = false;

                    if ((A || B) && (C || D)) // frmSuitShoot.cs:3305
                    {
                        //We have a hit!!
                        switch (bullet.ColourType) // frmSuitShoot.cs:3308
                        {
                            case BLUE:

                                bullet.HitsLeft--; // frmSuitShoot.cs:3312
                                break;
                            case RED:
                                bullet.HitsLeft--; // frmSuitShoot.cs:3315
                                break;
                            case YELLOW:
                                //Do nothing as hits left = 10
                                break;

                        }

                        //Update Score
                        switch (suit.SuitType) // frmSuitShoot.cs:3324
                        {
                            case DIAMONDS:
                                PlayerScore += DIAMONDSCORE; // frmSuitShoot.cs:3327
                                break;
                            case CLUBS:
                                PlayerScore += CLUBSCORE; // frmSuitShoot.cs:3330
                                break;
                            case HEARTS:
                                PlayerScore += HEARTSSCORE; // frmSuitShoot.cs:3333
                                break;
                            case SPADES:
                                PlayerScore += SPADESSCORE; // frmSuitShoot.cs:3336
                                break;

                        }

                        if (bullet.HitsLeft < 0) // frmSuitShoot.cs:3341
                        {
                            bullet.Alive = false; // frmSuitShoot.cs:3343
                        }

                        TotalEnemiesKilledThisRound++;//Add one to number killed // frmSuitShoot.cs:3346

                        //Get rid of enemies
                        suit.ISALIVE = false; // frmSuitShoot.cs:3349
                        suit.JUSTDIE = true; // frmSuitShoot.cs:3350

                        {
                            //Add particle effects! (the draw is kept so the seeded sequence matches 2009)
                            int intTemp = rnd.Next(MaxNumParticlesFromEnemy - MinNumParticlesFromEnemy) + MinNumParticlesFromEnemy; // frmSuitShoot.cs:3354

                            events.Add(new SuitDestroyed(suit.XPosition, suit.YPosition, suit.XSpeed, suit.YSpeed, intTemp)); // frmSuitShoot.cs:3356-3364
                        }
                    }
                }
            }

        }


        //Work out the collisions between the Suits and Player and the shapes and bullets
        if (Player.PlayerALIVE) //Only do if alive // frmSuitShoot.cs:3374
        {
            //For each ENEMY BULLET
            for (b = 0; b < Pools.EnemyBullets.Count; b++) // frmSuitShoot.cs:3377
            {
                var bullet = Pools.EnemyBullets[b]!;
                if (bullet.Alive) // frmSuitShoot.cs:3379
                {
                    //For each enemy (CHECK FOR SMALLER BOX CORNERS INSIDE BIGGER BOX!!)
                    if (((bullet.XPosition - (BulletBlueWidth / 2)) > (PlayerX - (ShipHitBoxWidth / 2))) &&
                        ((bullet.XPosition - (BulletBlueWidth / 2)) < (PlayerX + (ShipHitBoxWidth / 2)))) A = true; // frmSuitShoot.cs:3382-3383
                    else A = false;

                    if (((bullet.XPosition + (BulletBlueWidth / 2)) > (PlayerX - (ShipHitBoxWidth / 2))) &&
                        ((bullet.XPosition + (BulletBlueWidth / 2)) < (PlayerX + (ShipHitBoxWidth / 2)))) B = true; // frmSuitShoot.cs:3386-3387
                    else B = false;

                    if (((bullet.YPosition - (BulletBlueHeight / 2)) > (PlayerY - (ShipHitBoxHeight / 2))) &&
                        ((bullet.YPosition - (BulletBlueHeight / 2)) < (PlayerY + (ShipHitBoxHeight / 2)))) C = true; // frmSuitShoot.cs:3390-3391
                    else C = false;

                    if (((bullet.YPosition + (BulletBlueHeight / 2)) > (PlayerY - (ShipHitBoxHeight / 2))) &&
                       ((bullet.YPosition + (BulletBlueHeight / 2)) < (PlayerY + (ShipHitBoxHeight / 2)))) D = true; // frmSuitShoot.cs:3394-3395
                    else D = false;

                    if ((A || B) && (C || D)) // frmSuitShoot.cs:3398
                    {
                        //Destroy bullet
                        bullet.Alive = false; // frmSuitShoot.cs:3401

                        //We have hit! Cause Damage (shield first, then health)
                        Player.TakeBulletHit(); // frmSuitShoot.cs:3404-3418
                    }
                }
            }

            //STILL ALL WRAPPED IN IF PLAYER ALIVE!

            //For each ENEMY SUIT (ENEMY SQUARES INSIDE PLAYER SQUARES! The suit box uses the bullet halves, as in 2009.)
            for (s = 0; s < Pools.Enemies.Count; s++) // frmSuitShoot.cs:3427
            {
                var suit = Pools.Enemies[s]!;
                if (suit.ISALIVE) //Only if suit is not already dead // frmSuitShoot.cs:3429
                {
                    //For each enemy
                    if (((suit.XPosition - (BulletBlueWidth / 2)) > (PlayerX - (ShipHitBoxWidth / 2))) &&
                         ((suit.XPosition - (BulletBlueWidth / 2)) < (PlayerX + (ShipHitBoxWidth / 2)))) A = true; // frmSuitShoot.cs:3432-3433
                    else A = false;

                    if (((suit.XPosition + (BulletBlueWidth / 2)) > (PlayerX - (ShipHitBoxWidth / 2))) &&
                        ((suit.XPosition + (BulletBlueWidth / 2)) < (PlayerX + (ShipHitBoxWidth / 2)))) B = true; // frmSuitShoot.cs:3436-3437
                    else B = false;

                    if (((suit.YPosition - (BulletBlueHeight / 2)) > (PlayerY - (ShipHitBoxHeight / 2))) &&
                        ((suit.YPosition - (BulletBlueHeight / 2)) < (PlayerY + (ShipHitBoxHeight / 2)))) C = true; // frmSuitShoot.cs:3440-3441
                    else C = false;

                    if (((suit.YPosition + (BulletBlueHeight / 2)) > (PlayerY - (ShipHitBoxHeight / 2))) &&
                       ((suit.YPosition + (BulletBlueHeight / 2)) < (PlayerY + (ShipHitBoxHeight / 2)))) D = true; // frmSuitShoot.cs:3444-3445
                    else D = false;

                    if ((A || B) && (C || D)) // frmSuitShoot.cs:3448
                    {
                        //Get rid of enemies
                        suit.ISALIVE = false; // frmSuitShoot.cs:3451
                        suit.JUSTDIE = true; // frmSuitShoot.cs:3452

                        //Add particle effects!
                        int intTemp = rnd.Next(MaxNumParticlesFromEnemy - MinNumParticlesFromEnemy) + MinNumParticlesFromEnemy; // frmSuitShoot.cs:3455

                        // 2009 passed EnemySuits[b].XSpeed/YSpeed with the stale enemy-bullet index b (an index slip, :3462);
                        // the suit's own speeds are raised here.
                        events.Add(new SuitDestroyed(suit.XPosition, suit.YPosition, suit.XSpeed, suit.YSpeed, intTemp)); // frmSuitShoot.cs:3458-3466

                        //We have hit! Cause Damage (shield first, then health)
                        Player.TakeCollisionHit(); // frmSuitShoot.cs:3469-3483
                    }
                }
            }

        }
        else
        {
            //If player is dead, then if explosion frame is not 15 (final one) blow up any nearby
            if (playerExplosionFrame != 15) // frmSuitShoot.cs:3493
            {
                //Ensure we are sufficiently into our explosion animation to ensure realistc
                if (playerExplosionFrame > ((int)numPlayerExplosionFrames / 2)) // frmSuitShoot.cs:3496
                {
                    //For each ENEMY SUIT
                    for (s = 0; s < Pools.Enemies.Count; s++) // frmSuitShoot.cs:3500
                    {
                        var suit = Pools.Enemies[s]!;
                        //Enemies INSIDE Player Square
                        if (suit.ISALIVE) // frmSuitShoot.cs:3503
                        {
                            //For each enemy
                            if (((suit.XPosition - (BulletBlueWidth / 2)) > (PlayerX - (ShipExplosionWidth / 2))) &&
                                 ((suit.XPosition - (BulletBlueWidth / 2)) < (PlayerX + (ShipExplosionWidth / 2)))) A = true; // frmSuitShoot.cs:3506-3507
                            else A = false;

                            if (((suit.XPosition + (BulletBlueWidth / 2)) > (PlayerX - (ShipExplosionWidth / 2))) &&
                                ((suit.XPosition + (BulletBlueWidth / 2)) < (PlayerX + (ShipExplosionWidth / 2)))) B = true; // frmSuitShoot.cs:3510-3511
                            else B = false;

                            if (((suit.YPosition - (BulletBlueHeight / 2)) > (PlayerY - (ShipExplosionHeight / 2))) &&
                                ((suit.YPosition - (BulletBlueHeight / 2)) < (PlayerY + (ShipExplosionHeight / 2)))) C = true; // frmSuitShoot.cs:3514-3515
                            else C = false;

                            if (((suit.YPosition + (BulletBlueHeight / 2)) > (PlayerY - (ShipExplosionHeight / 2))) &&
                               ((suit.YPosition + (BulletBlueHeight / 2)) < (PlayerY + (ShipExplosionHeight / 2)))) D = true; // frmSuitShoot.cs:3518-3519
                            else D = false;


                            if ((A || B) && (C || D)) // frmSuitShoot.cs:3523
                            {
                                //Get rid of enemies
                                suit.ISALIVE = false; // frmSuitShoot.cs:3526
                                suit.JUSTDIE = true; // frmSuitShoot.cs:3527

                            }
                        }
                    }
                }
            }
        }

        //CHECK FOR POWER UPS
        if (Player.PlayerALIVE) //Only do if alive // frmSuitShoot.cs:3537
        {
            for (b = 0; b < Pools.PowerUps.Count; b++) // frmSuitShoot.cs:3540
            {
                var p = Pools.PowerUps[b]!;
                if (p.Alive) //(swap shipboxwidth as the smaller one) // frmSuitShoot.cs:3542
                {
                    //(CHECK FOR SMALLER BOX CORNERS INSIDE BIGGER BOX!!)
                    if (((PlayerX - (ShipHitBoxWidth / 2)) > (p.XPos - (StarWidth / 2))) &&
                        ((PlayerX - (ShipHitBoxWidth / 2)) < (p.XPos + (StarWidth / 2)))) A = true; // frmSuitShoot.cs:3545-3546
                    else A = false;

                    if (((PlayerX + (ShipHitBoxWidth / 2)) > (p.XPos - (StarWidth / 2))) &&
                         ((PlayerX + (ShipHitBoxWidth / 2)) < (p.XPos + (StarWidth / 2)))) B = true; // frmSuitShoot.cs:3549-3550
                    else B = false;

                    if (((PlayerY - (ShipHitBoxHeight / 2)) > (p.YPos - (StarHeight / 2))) &&
                        ((PlayerY - (ShipHitBoxHeight / 2)) < (p.YPos + (StarHeight / 2)))) C = true; // frmSuitShoot.cs:3553-3554
                    else C = false;

                    if (((PlayerY + (ShipHitBoxHeight / 2)) > (p.YPos - (StarHeight / 2))) &&
                         ((PlayerY + (ShipHitBoxHeight / 2)) < (p.YPos + (StarHeight / 2)))) D = true; // frmSuitShoot.cs:3557-3558
                    else D = false;

                    if ((A || B) && (C || D)) // frmSuitShoot.cs:3561
                    {
                        //Destroy bullet
                        p.Alive = false; // frmSuitShoot.cs:3564

                        switch (p.Type) // frmSuitShoot.cs:3566
                        {
                            case PowerUp.PowerUpType.SUPERWEAPON: //At the moment the only power up // frmSuitShoot.cs:3568
                                int before = Player.PlayerNumberSuperBoost;
                                Player.CollectSuperBoost(); // frmSuitShoot.cs:3569-3573
                                // The message is the else of the > 4 cap (:3574-3587).
                                if (!(before + 1 > 4)) events.Add(new PowerUpCollected()); // frmSuitShoot.cs:3582
                                break;
                        }
                    }
                }
            }
        }

    }
}
