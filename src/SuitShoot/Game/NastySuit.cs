using SuitShoot.Engine;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>
/// The enemy suit, ported line by line from <c>class NastySuit</c> (frmSuitShoot.cs:6806-7345), with the 2009 names.
/// <c>suitTYPE</c> is 0 SPADES, 1 HEARTS, 2 CLUBS, 3 DIAMONDS (GameConstants, frmSuitShoot.cs:76-79 and :6826-6829).
/// </summary>
/// <remarks>
/// Changes from 2009:
/// <list type="bullet">
/// <item>Q2: the per-spawn timer object (frmSuitShoot.cs:6840, started at :6961) is gone. The three counters that added
/// its total elapsed time every frame (:6979, :6988, :6989) now add the step's <see cref="StepTime.Ms"/>.</item>
/// <item>The shared static <c>rnd</c> (frmSuitShoot.cs:6873) is a seeded <see cref="FastRandom"/> passed to the
/// constructor (the ground rule for game logic).</item>
/// <item>The static scratch variables tempdouble/tempint/tempbool/UnitX/UnitY/TriangleHyp (frmSuitShoot.cs:6875-6881)
/// are always written before they are read within one call, so they are locals of <see cref="CalculateAI"/>.</item>
/// <item>The constructor takes the stage's <see cref="StageProperties"/> and applies the per-suit attribute mapping that
/// AddEnemy passed in (frmSuitShoot.cs:4029-4051); the screen size is GAMEWIDTH/GAMEHEIGHT as AddEnemy passes it
/// (frmSuitShoot.cs:4030).</item>
/// </list>
/// </remarks>
public class NastySuit // frmSuitShoot.cs:6806
{
    //Static variables
    public int DistanceOffScreenBeforeDead = 100; // frmSuitShoot.cs:6809
    private int suitTYPE; // frmSuitShoot.cs:6810

    private int frameNumber; // frmSuitShoot.cs:6812

    private double xposition; // frmSuitShoot.cs:6814
    private double yposition; // frmSuitShoot.cs:6815
    private double xspeed; // frmSuitShoot.cs:6816
    private double yspeed; // frmSuitShoot.cs:6817

    private double xacceleration; // frmSuitShoot.cs:6819

    private bool IsAlive; // frmSuitShoot.cs:6821
    private bool JustDie; // frmSuitShoot.cs:6822
    private bool IsDead; // frmSuitShoot.cs:6823

    // Suit types SPADES/HEARTS/CLUBS/DIAMONDS (frmSuitShoot.cs:6826-6829) come from GameConstants (same values).

    //Screen Dimension
    private int ScreenWidth; // frmSuitShoot.cs:6832
    private int ScreenHeight; // frmSuitShoot.cs:6833

    //Suit Attributes
    private bool boolDoingAction; //So for hearts is start to move in, spades is too fire etc // frmSuitShoot.cs:6836

    public double framecount = 0; // frmSuitShoot.cs:6838

    // frmSuitShoot.cs:6841-6843. Read-only to the tests (InternalsVisibleTo SuitShoot.Tests) for the Q2 checks.
    internal int timerSinceLastAction { get; private set; } = 0;
    internal int timeSinceLastBullet { get; private set; } = 0;
    internal int timeSinceSpadesFlee { get; private set; } = 0;

    //AI Variables
    private double hMoveProb; // frmSuitShoot.cs:6847
    private double hMoveSpeed; // frmSuitShoot.cs:6848
    private double hMoveBarrier; // frmSuitShoot.cs:6849
    private double hAccuracey; // frmSuitShoot.cs:6850
    private double sShootRate; // frmSuitShoot.cs:6851
    private double sAvoidanceSpeed; // frmSuitShoot.cs:6852
    private double sAccuracey; // frmSuitShoot.cs:6853
    private double sAcc; // frmSuitShoot.cs:6854
    private double sStateChangeDuration; // frmSuitShoot.cs:6855
    private double sMaxXSpeed; // frmSuitShoot.cs:6856
    private double cMaxSpeed; // frmSuitShoot.cs:6857
    private double cAcc; // frmSuitShoot.cs:6858
    private double cInitialSpeed; // frmSuitShoot.cs:6859

    private double noMoveBarrier; // frmSuitShoot.cs:6862

    //Non referenced for suit specific
    private bool clubAttacking = false; // frmSuitShoot.cs:6865
    private int spadesState = 2; //For Stop // frmSuitShoot.cs:6866
    private bool boolspadesJustflee = false; //allows us to set direction when first encounter human // frmSuitShoot.cs:6867
    public static int spadesMinFleeTime = 1200; // frmSuitShoot.cs:6868

    // frmSuitShoot.cs:6869. Kept static, so every spade shares one flee direction as in 2009 (a kept quirk): the last
    // spade to start fleeing sets the direction for all fleeing spades.
    private static int spadeFleeDirection = 0;// (will be + OrderedEnumerableRowCollection - 1)

    // frmSuitShoot.cs:6873 was one static FastRandom for all suits; here each suit takes the seeded game instance.
    private readonly FastRandom rnd;

    //=================================================
    //HARD CODED VARIABLES HERE!
    public static double NOACTIONBARRIERHEARTS = 0.70; // Enemies will not attack on last 25% of screen // frmSuitShoot.cs:6885
    public static double NOACTIONBARRIERSPADES = 0.85; // Enemies will not attack on last 15% of screen // frmSuitShoot.cs:6886
    public static double NOACTIONBARRIERCLUBS = 0.20; // Cannot activte cluibs until 40% of screen // frmSuitShoot.cs:6887
    public static bool USEAGRESSIVETRACKER = false; // frmSuitShoot.cs:6888
    public static double HEARTSDIRECTIONREVERSESPEED = 250.0; // frmSuitShoot.cs:6889
    public static double HEARTSDIRECTIONADDITIONSPEED = 80.0; // frmSuitShoot.cs:6890
    public static bool ELLEGANTAGRESSIVETRACKER = false; // frmSuitShoot.cs:6891
    public static double SPADESCHANCEOFFIRE = 0.99; // frmSuitShoot.cs:6892
    public static double DISTANCEBELOWENEMYTOPLACEBULLET = 15; // frmSuitShoot.cs:6893
    public static double HalfWIDTHOFCLUBVPLAYERXCHECK = 12.0; // frmSuitShoot.cs:6894
    public static double halfWIDTHOFSPADESPLAYERXCHECK = 20.0; // wider this is the more the further away spades will flee from // frmSuitShoot.cs:6895
    public const int LEFT = 0; // frmSuitShoot.cs:6896
    public const int RIGHT = 1; // frmSuitShoot.cs:6897
    public const int STOP = 2; // frmSuitShoot.cs:6898
    public const int FLEE = 3; // frmSuitShoot.cs:6899

    //=================================================

    /// <summary>
    /// frmSuitShoot.cs:6905-6963 with AddEnemy's arguments folded in (frmSuitShoot.cs:4029-4051): ScreenW/ScreenH are
    /// GAMEWIDTH/GAMEHEIGHT, and the six attributes are the suit's fields of <paramref name="stage"/>.
    /// </summary>
    public NastySuit(int suitType, double Xpos, double Ypos, double Xspeed, double Yspeed, in StageProperties stage,
        bool rndSpeed, FastRandom rnd)
    {
        this.rnd = rnd;
        int ScreenW = GAMEWIDTH; // frmSuitShoot.cs:4030 (ref GAMEWIDTH)
        int ScreenH = GAMEHEIGHT; // frmSuitShoot.cs:4030 (ref GAMEHEIGHT)

        //Set up the variables
        ScreenHeight = ScreenH; // frmSuitShoot.cs:6910
        ScreenWidth = ScreenW; // frmSuitShoot.cs:6911

        suitTYPE = suitType; // frmSuitShoot.cs:6913
        frameNumber = 0; //0 is normal frame // frmSuitShoot.cs:6914
        xposition = Xpos; // frmSuitShoot.cs:6915
        yposition = Ypos; // frmSuitShoot.cs:6916
        xspeed = Xspeed; // frmSuitShoot.cs:6917
        yspeed = Yspeed; // frmSuitShoot.cs:6918

        IsAlive = true; // frmSuitShoot.cs:6920
        JustDie = false; // frmSuitShoot.cs:6921
        IsDead = false; // frmSuitShoot.cs:6922

        noMoveBarrier = ScreenH * NOACTIONBARRIERHEARTS; // frmSuitShoot.cs:6924

        //set the attributes depending on suit type
        switch (suitType) // frmSuitShoot.cs:6927
        {
            case SPADES:
                sShootRate = stage.SPADES_FireRate; // frmSuitShoot.cs:6930, :4030
                sAvoidanceSpeed = stage.SPADES_AvoidanceSpeedMultiple; // frmSuitShoot.cs:6931, :4030
                sAccuracey = stage.SPADES_Accuracey; // frmSuitShoot.cs:6932, :4031
                sAcc = stage.SPADES_Acceleration; // frmSuitShoot.cs:6933, :4031
                sStateChangeDuration = stage.SPADES_StateChangeDuration; // frmSuitShoot.cs:6934, :4032
                sMaxXSpeed = stage.SPADES_MaxXSpeed; // frmSuitShoot.cs:6935, :4032
                break;

            case HEARTS:
                hMoveProb = stage.HEARTS_MoveProb; // frmSuitShoot.cs:6939, :4036
                hMoveSpeed = stage.HEARTS_MoveRate; //used as acceleration rate // frmSuitShoot.cs:6940, :4036
                hMoveBarrier = stage.HEARTS_MoveBarrier; // frmSuitShoot.cs:6941, :4037
                hAccuracey = stage.HEARTS_Accuracey; //not used right now // frmSuitShoot.cs:6942, :4037
                break;
            case CLUBS:
                cMaxSpeed = stage.CLUBS_MaxSpeed; // frmSuitShoot.cs:6945, :4042
                cAcc = stage.CLUBS_Acceleration; // frmSuitShoot.cs:6946, :4042
                cInitialSpeed = stage.CLUBS_InitialSpeed; // frmSuitShoot.cs:6947, :4043
                yspeed = cInitialSpeed; // frmSuitShoot.cs:6948
                break;
            case DIAMONDS:
                // frmSuitShoot.cs:6951 with AttributeOne/Two = DIAMONDS_MinYSpeed/MaxYSpeed (:4049)
                if (rndSpeed) yspeed = stage.DIAMONDS_MinYSpeed + ((stage.DIAMONDS_MaxYSpeed - stage.DIAMONDS_MinYSpeed) * rnd.NextDouble()); //NOT REALLY USED ANY MORE I THINK
                break;
            default:
                break;
        }

        xacceleration = 0.0; // frmSuitShoot.cs:6957
        boolDoingAction = false; // frmSuitShoot.cs:6958

        // frmSuitShoot.cs:6960-6961 started the per-spawn clock here; Q2 removes it (the counters add step Ms instead).
    }

    /// <summary>
    /// One step of the suit's AI, frmSuitShoot.cs:6966-7293 verbatim, with <paramref name="step"/> added for Q2.
    /// </summary>
    /// <remarks>
    /// Spade shots go out through <paramref name="tempBullet"/> as in 2009: the caller sets
    /// <c>tempBullet.XSpeed = 0</c> before the call (frmSuitShoot.cs:3000), and an <c>XSpeed != 0</c> afterwards means a
    /// shot was fired, with its position and speeds in tempBullet (frmSuitShoot.cs:3004-3011, written at :7108-7126).
    /// </remarks>
    public void CalculateAI(ref double PLAYERX, ref double PLAYERY, ref double PLAYERXSPEED, ref double FrameTIME,
        ref double timeBetweenFrames, ref bool MoveAfterHit, ref double PLAYERYSPEED, ref Bullet tempBullet, ref double bulletspeedMulti, ref bool boolPlayerAlive,
        StepTime step)
    {
        // frmSuitShoot.cs:6875-6881 scratch statics, as locals (each is written before it is read).
        double tempdouble;
        int tempint;
        bool tempbool;
        double UnitX;
        double UnitY;
        double TriangleHyp;

        //Check if Alive
        if ((!IsAlive) && (JustDie)) // frmSuitShoot.cs:6970
        {
            //Runs once per deth
            frameNumber = 1; // frmSuitShoot.cs:6973
            framecount = 0; // frmSuitShoot.cs:6974
            JustDie = false; // frmSuitShoot.cs:6975
        }

        //Update the Timer
        timerSinceLastAction += step.Ms; // Q2: frmSuitShoot.cs:6979 added the time since spawn; now the step's ms

        if ((IsAlive) || ((!IsAlive) && (MoveAfterHit))) //Allow to move if either 1. Alive or 2. Dead and Move after Hit is true // frmSuitShoot.cs:6981
        {
            //Now do AI based on actual enemy it is
            switch (suitTYPE) // frmSuitShoot.cs:6984
            {
                case SPADES:
                    //SPADE AI
                    timeSinceLastBullet += step.Ms; // Q2: frmSuitShoot.cs:6988 added the time since spawn; now the step's ms
                    timeSinceSpadesFlee += step.Ms; // Q2: frmSuitShoot.cs:6989 added the time since spawn; now the step's ms


                    //RUN X AXIS MOVEMENT AND AVOIDANCE CODE
                    //run chance of direction change

                    //This utilisation of temp bool is too see if need to do state change
                    //and stopping us doing one if spade is fleeing!
                    tempbool = true; // frmSuitShoot.cs:6997

                    //if fleeing then enough time has passed
                    if (spadesState == 3) // frmSuitShoot.cs:7000
                    {
                        timeSinceSpadesFlee++; // frmSuitShoot.cs:7002 (kept as in 2009)
                        tempbool = false;
                        if (timeSinceSpadesFlee > spadesMinFleeTime) // frmSuitShoot.cs:7004
                        {
                            tempbool = true;
                        }
                    }

                    if (tempbool) // frmSuitShoot.cs:7010
                    {
                        if (rnd.NextDouble() > sStateChangeDuration) // frmSuitShoot.cs:7012
                        {
                            //Reset the time since spades flee (from code above), in case
                            timeSinceSpadesFlee = 0; // frmSuitShoot.cs:7015

                            tempbool = false; //quick switch to using tempbool for something else!
                            do
                            {

                                tempint = rnd.Next(3); //0 to 2 (flee 3 is activated another way) // frmSuitShoot.cs:7021
                                if (tempint != spadesState)
                                {
                                    spadesState = tempint;
                                    tempbool = true;
                                }
                            } while (!tempbool); // frmSuitShoot.cs:7027
                        }
                    }

                    if (boolPlayerAlive) // frmSuitShoot.cs:7031
                    {
                        //Check for fleeing worthyness
                        if (((PLAYERX - this.xposition) < halfWIDTHOFSPADESPLAYERXCHECK) && ((PLAYERX - this.xposition) > -halfWIDTHOFSPADESPLAYERXCHECK)) // frmSuitShoot.cs:7034
                        {
                            //Have a hit, club accelerate!
                            spadesState = FLEE; // frmSuitShoot.cs:7037
                            boolspadesJustflee = true; // frmSuitShoot.cs:7038
                            timeSinceSpadesFlee = 0; //reset counter // frmSuitShoot.cs:7039

                        }

                    }
                    //Now if near edges, ensure are going to turn around

                    if (xposition < 10) spadesState = RIGHT; // frmSuitShoot.cs:7046
                    if (xposition > (ScreenWidth - 10)) spadesState = LEFT; // frmSuitShoot.cs:7047

                    //Now we switch the spade state and do what we need to do
                    switch (spadesState) // frmSuitShoot.cs:7050
                    {

                        case LEFT:
                            xspeed = xspeed - sAcc; // frmSuitShoot.cs:7054
                            if (xspeed < -sMaxXSpeed) xspeed = -sMaxXSpeed; //Limit Speed // frmSuitShoot.cs:7055
                            break;

                        case RIGHT:
                            xspeed = xspeed + sAcc; // frmSuitShoot.cs:7059
                            if (xspeed > sMaxXSpeed) xspeed = sMaxXSpeed; // frmSuitShoot.cs:7060
                            break;

                        case STOP:
                            if (Math.Abs((decimal)xspeed) > (decimal)0.01) // frmSuitShoot.cs:7064
                                xspeed = xspeed / 1.02;
                            else xspeed = 0.0;
                            break;

                        case FLEE:
                            //if just flee then set up where player is
                            if (boolspadesJustflee) // frmSuitShoot.cs:7071
                            {

                                //Console.WriteLine("Made it Here");
                                boolspadesJustflee = false;
                                //go opposite way to player
                                if (PLAYERX >= xposition) spadeFleeDirection = -1; //go left // frmSuitShoot.cs:7077
                                else spadeFleeDirection = +1; // go right // frmSuitShoot.cs:7078

                            }

                            //Now update speed
                            xspeed = xspeed + ((1.0 * spadeFleeDirection) * sAcc * sAvoidanceSpeed); // frmSuitShoot.cs:7083
                            if (xspeed < -sMaxXSpeed) xspeed = -sMaxXSpeed; //Limit Speed in both directions // frmSuitShoot.cs:7084
                            if (xspeed > sMaxXSpeed) xspeed = sMaxXSpeed; // frmSuitShoot.cs:7085

                            break;


                    }

                    if (boolPlayerAlive) // frmSuitShoot.cs:7092
                    {
                        //Make them shoot
                        if (timeSinceLastBullet > sShootRate) // frmSuitShoot.cs:7095
                        {
                            //Has Chance to shoot
                            timeSinceLastBullet = 0; // frmSuitShoot.cs:7098

                            //Must not be too far dfown the screen
                            if (this.yposition < (ScreenHeight * NOACTIONBARRIERSPADES)) // frmSuitShoot.cs:7101
                            {
                                if (rnd.NextDouble() > SPADESCHANCEOFFIRE) // frmSuitShoot.cs:7103
                                {

                                    //Fire
                                    //set up the enemy bullet variables
                                    tempBullet.XPosition = this.xposition; // frmSuitShoot.cs:7108
                                    tempBullet.YPosition = this.yposition + DISTANCEBELOWENEMYTOPLACEBULLET; // frmSuitShoot.cs:7109

                                    //Now work out the firing angle and relative velocities
                                    UnitX = PLAYERX - tempBullet.XPosition; // frmSuitShoot.cs:7112
                                    UnitY = PLAYERY - tempBullet.YPosition; // frmSuitShoot.cs:7113

                                    //need unit vectors in direction to player
                                    TriangleHyp = Math.Sqrt((UnitX * UnitX) + (UnitY * UnitY)); // frmSuitShoot.cs:7116
                                    UnitX = UnitX / TriangleHyp; // frmSuitShoot.cs:7117
                                    UnitY = UnitY / TriangleHyp; // frmSuitShoot.cs:7118

                                    //Add in the chance factor
                                    UnitX = UnitX * (1.0 + (((rnd.NextDouble() * sAccuracey) - (sAccuracey / 2.0)))); // frmSuitShoot.cs:7121
                                    UnitY = UnitY * (1.0 + (((rnd.NextDouble() * sAccuracey) - (sAccuracey / 2.0)))); // frmSuitShoot.cs:7122

                                    //set up speed as as suit so can get relative veolicities easily
                                    tempBullet.YSpeed = UnitY * bulletspeedMulti; // frmSuitShoot.cs:7125
                                    tempBullet.XSpeed = UnitX * bulletspeedMulti; // frmSuitShoot.cs:7126
                                }
                            }
                        }
                    }

                    //Update Positions
                    yposition += (yspeed * FrameTIME) + (PLAYERYSPEED * FrameTIME); // frmSuitShoot.cs:7133
                    xposition += (xspeed * FrameTIME); // frmSuitShoot.cs:7134

                    timerSinceLastAction = 0; // frmSuitShoot.cs:7136
                    break;

                case HEARTS:
                    //HEARTS AI

                    //Hearts try to get near the ship, so if below a third of the screen starts to consider moving in
                    //then we play a lottery to see if can get it to start moving in (ensure is far enough dfown screen too)

                    if (boolPlayerAlive) //Only look to track if player is alive // frmSuitShoot.cs:7145
                    {
                        if ((!boolDoingAction) && (!(yposition <= hMoveBarrier)) && (yposition < noMoveBarrier)) //So if not active yet and below the barrier - give a chance for activation // frmSuitShoot.cs:7147
                        {
                            //Console.WriteLine("Got Here");

                            tempdouble = rnd.NextDouble(); // frmSuitShoot.cs:7151
                            if (tempdouble > hMoveProb) // frmSuitShoot.cs:7152
                            {
                                boolDoingAction = true; // frmSuitShoot.cs:7154

                                if (!USEAGRESSIVETRACKER) // frmSuitShoot.cs:7156
                                {
                                    //Calculated Path to hit method

                                    tempdouble = ((double)((PLAYERY - this.yposition) / (this.yspeed))); // frmSuitShoot.cs:7160
                                    xacceleration = (2.0 * ((xposition - PLAYERX) / (Math.Pow(tempdouble, 2.0)))); // frmSuitShoot.cs:7161

                                    //Add in the chance factor
                                    xacceleration = xacceleration * (1.0 + (((rnd.NextDouble() * hAccuracey) - (hAccuracey / 2.0)))); // frmSuitShoot.cs:7164

                                    //Flip the sign (For some reason works this way round, cant be bothered to find out error,
                                    //this is harmonised with other heart move method so can use same speed update line
                                    //so am happy to leave it this way
                                    xacceleration = xacceleration * -1.0; // frmSuitShoot.cs:7169
                                }
                            }
                        }
                    }

                    //UPDATE MOVEMENT IN X IF ALIVE AND ALREADY ACTIVE
                    if ((boolDoingAction) && (IsAlive == true)) //if alive and active - update movement // frmSuitShoot.cs:7176
                    {

                        if (USEAGRESSIVETRACKER) // frmSuitShoot.cs:7179
                        {

                            if (ELLEGANTAGRESSIVETRACKER) // frmSuitShoot.cs:7182
                            {
                                //TO DO - SMOOTH ON THE FLY ACC AND DECC OF HEART TO PLAYER X COORD OVER TIME

                                //!!!!!!!!!!!!!!!!!!!!TO DO !!!!!!!!!!!!!!!!!!!!!!!!!!!!!
                            }
                            else
                            {
                                //NON ELEGANT AGREEIVE TRACKING
                                if (PLAYERX <= xposition) // frmSuitShoot.cs:7191
                                {
                                    if (xspeed < 0)
                                    {
                                        xacceleration = -hMoveSpeed * HEARTSDIRECTIONADDITIONSPEED; // frmSuitShoot.cs:7195
                                    }
                                    else
                                    {
                                        xacceleration = -hMoveSpeed * HEARTSDIRECTIONREVERSESPEED; // frmSuitShoot.cs:7199
                                    }
                                }
                                else
                                {
                                    if (xspeed < 0)
                                    {
                                        xacceleration = hMoveSpeed * HEARTSDIRECTIONREVERSESPEED; // frmSuitShoot.cs:7206
                                    }
                                    else
                                    {
                                        xacceleration = hMoveSpeed * HEARTSDIRECTIONADDITIONSPEED; // frmSuitShoot.cs:7210
                                    }
                                }
                            }
                        }
                    }



                    //Must make heart swarm towards the player, using calcualted acceleration
                    xspeed += (xacceleration * FrameTIME); // frmSuitShoot.cs:7220

                    //Just update x and y position
                    xposition += (xspeed * FrameTIME); //no adjustment for player speed // frmSuitShoot.cs:7223
                    yposition += (yspeed * FrameTIME) + (PLAYERYSPEED * FrameTIME); // frmSuitShoot.cs:7224
                    timerSinceLastAction = 0; // frmSuitShoot.cs:7225
                    break;

                case CLUBS:
                    //CLUBS AI

                    //So we see if in attacking mode, if not check for playerx cross over
                    if (clubAttacking) // frmSuitShoot.cs:7232
                    {
                        yspeed += cAcc; // frmSuitShoot.cs:7234
                        if (yspeed > cMaxSpeed) yspeed = cMaxSpeed; // frmSuitShoot.cs:7235
                    }
                    else
                    {
                        if (boolPlayerAlive) //Only attack is player alive // frmSuitShoot.cs:7239
                        {
                            if (this.yposition > (NOACTIONBARRIERCLUBS * ScreenHeight)) // frmSuitShoot.cs:7241
                            {
                                if (((PLAYERX - this.xposition) < HalfWIDTHOFCLUBVPLAYERXCHECK) && ((PLAYERX - this.xposition) > -HalfWIDTHOFCLUBVPLAYERXCHECK)) // frmSuitShoot.cs:7243
                                {
                                    //Have a hit, club accelerate!
                                    clubAttacking = true; // frmSuitShoot.cs:7246
                                }
                            }
                        }
                    }


                    //Just update y position for now
                    yposition += (yspeed * FrameTIME) + (PLAYERYSPEED * FrameTIME); // frmSuitShoot.cs:7254
                    timerSinceLastAction = 0; // frmSuitShoot.cs:7255
                    break;

                case DIAMONDS:
                    //DIAMONDS AI
                    //Just update y position for now (and forever hahah! basic basic boring diamonds)
                    yposition += (yspeed * FrameTIME) + (PLAYERYSPEED * FrameTIME); // frmSuitShoot.cs:7261
                    timerSinceLastAction = 0; //Just to make sure int doesnt get too high counting // frmSuitShoot.cs:7262
                    break;
            }
        }

        //Work out frames etc
        if (IsAlive == false) // frmSuitShoot.cs:7268
        {
            framecount += FrameTIME; // frmSuitShoot.cs:7270
            if (framecount > timeBetweenFrames) // frmSuitShoot.cs:7271
            {
                framecount = 0;
                frameNumber++; // frmSuitShoot.cs:7274
                if (frameNumber == 11)//Has reached the end of its life // frmSuitShoot.cs:7275
                {
                    IsAlive = false;
                    JustDie = false;
                    IsDead = true; // frmSuitShoot.cs:7279
                }
            }
        }


        //If off the bottom of the screen then totally dead
        if (yposition > (double)(ScreenHeight + DistanceOffScreenBeforeDead)) // frmSuitShoot.cs:7286
        {
            //Its all dead
            IsAlive = false; // frmSuitShoot.cs:7289
            JustDie = false; // frmSuitShoot.cs:7290
            IsDead = true; // frmSuitShoot.cs:7291
        }
    }


    //Now the variables accessors
    public double XPosition // frmSuitShoot.cs:7297
    {
        get { return xposition; }
        set { xposition = value; }
    }

    public double YPosition // frmSuitShoot.cs:7303
    {
        get { return yposition; }
        set { yposition = value; }
    }

    public double XSpeed // frmSuitShoot.cs:7309
    {
        get { return xspeed; }
        set { xspeed = value; }
    }
    public double YSpeed // frmSuitShoot.cs:7314
    {
        get { return yspeed; }
        set { yspeed = value; }
    }
    public int SuitType // frmSuitShoot.cs:7319
    {
        get { return suitTYPE; }
        set { suitTYPE = value; }
    }
    public int FrameNumber // frmSuitShoot.cs:7324
    {
        get { return frameNumber; }
        set { frameNumber = value; }
    }
    public bool ISALIVE // frmSuitShoot.cs:7329
    {
        get { return IsAlive; }
        set { IsAlive = value; }
    }
    public bool JUSTDIE // frmSuitShoot.cs:7334
    {
        get { return JustDie; }
        set { JustDie = value; }
    }
    public bool ISDEAD // frmSuitShoot.cs:7339
    {
        get { return IsDead; }
        set { IsDead = value; }
    }

}
