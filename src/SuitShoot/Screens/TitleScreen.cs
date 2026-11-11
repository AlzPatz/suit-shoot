using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Game;
using SuitShoot.Graphics;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Screens;

/// <summary>
/// The 2009 title sequence: the TITLESCREEN branch of GameLoop (frmSuitShoot.cs:1720-1724) running RunTitleScreen
/// (:2528-2946), the fade processing of the same pass (:2029-2050) and the TITLESCREEN branch of AnimateAndDraw
/// (:4979-5037), recorded onto the step's <see cref="ISpriteDraw"/>. ResetTitleScreenVariables (:1411-1460) runs on
/// <see cref="Enter"/>. Pure: no yak2d types; input arrives as the latched <see cref="StepInputState"/>.
/// </summary>
/// <remarks>
/// <para>Time mapping (Q1): <c>frameTIME</c> → <see cref="StepTime.Seconds"/>; <c>timeamount</c>,
/// <c>frameCurrentTime − frameLastTime</c> and <c>frameTimer.ElapsedMilliseconds − frameFPSlasttime</c> →
/// <see cref="StepTime.Ms"/>.</para>
/// <para>Leaving: a screen holds no <see cref="ScreenManager{TStep}"/>, so the change goes through the
/// <c>changeTo</c> seam (P3c passes <c>s =&gt; screens.ChangeTo(s)</c>). ChangeTo is deferred: the step that asks
/// still runs and draws the title, and the menu's first Update is the next step (ScreenManager.Step). In 2009 the
/// pass that saw q (DoEvents, :2076) or finishtitle (:1722) already ran and drew the menu: one frame of difference.</para>
/// </remarks>
public sealed class TitleScreen : IScreen<GameStep>
{
    // Bitmap sizes the 2009 code read from the loaded bitmaps (frmSuitShoot.cs:984, :1026-1046); the sizes are those of
    // the pixel-exact conversions in assets/manifest.json (checked by TitleScreenTests).
    private const string Ape2 = "Ape2"; // bmpApe, PatsPokerPal.Bitmaps.TitleScreen.Ape2.bmp (:1033)
    private const int ApeWidth = 102; // images/Ape2.png
    private const int ApeHeight = 151; // images/Ape2.png
    private const string ApeLikeTitle = "ApeLikeTitle"; // bmpApeLikePresents (:1026), 300×510
    private const string CreatedByAlex = "CreatedByAlex"; // bmpAGameBy (:1027), 300×510
    private const string ShootSuit = "ShootSuit"; // bmpSuitShootTitle (:1028), 300×510
    private const string ShootSuitBorder = "ShootSuitBorder"; // bmpSuitShootMenu (:1030), 300×510
    private const int FullWidth = 300; // the four full-screen title pngs are 300×510
    private const int FullHeight = 510;
    private const string MM = "MM"; // bmpMMlogo (:1032)
    private const int MMWidth = 80; // images/MM.png
    private const int MMHeight = 70; // images/MM.png
    private const string ShipLarge = "ShipLarge"; // bmpLargeShip, PatsPokerPal.Bitmaps.ShipLarge.bmp (:984)
    private const int LargeShipWidth = 240; // images/ShipLarge.png
    private const int LargeShipHeight = 266; // images/ShipLarge.png
    private const string StartWhite = "StartWhite"; // bmpStartWhite (:1041)
    private const int StartWhiteWidth = 120; // images/StartWhite.png (height 18)
    private const int StartWhiteHeight = 18;
    private const string HighScoresWhite = "HighScoresWhite"; // bmpHighScoresWhite (:1043)
    private const int HighScoresWhiteWidth = 226; // images/HighScoresWhite.png (height 18)
    private const int HighScoresWhiteHeight = 18;
    private const string ExitWhite = "ExitWhite"; // bmpExitWhite (:1045); the png is see-through (decision O4)
    private const int ExitWhiteWidth = 79; // images/ExitWhite.png (height 18)
    private const int ExitWhiteHeight = 18;
    // bmpBigSpade (:1029) is loaded in 2009 but its draw (:5014) is commented out: kept quirk, not drawn.

    private static readonly Argb Red = Argb.FromArgb(255, 0, 0); // Brushes.Red

    private readonly FastRandom rnd; // frmSuitShoot.cs:452 (the form's one rnd)
    private readonly EffectsModel effects; // dustBits/numDustBits (frmSuitShoot.cs:467-470)
    private readonly MusicPlayer? music; // HP and GP (frmSuitShoot.cs:29-30)
    private readonly Func<TitleMenuState, IScreen<GameStep>> toMenu;
    private readonly Action<IScreen<GameStep>> changeTo;

    // Set once this screen has asked for the menu; cleared on Enter. 2009 left the title state at once, so the title
    // never asked twice; here the asking step still runs, and later steps (without a manager) must not ask again.
    private bool _leaving;

    // Fade (frmSuitShoot.cs:139-147; IN, OUT and fadeSpeed are GameConstants :141-145)
    private bool boolFadingToBlack = false; // frmSuitShoot.cs:139
    private bool boolFadeComplete = false; // frmSuitShoot.cs:140
    private int fadeDirection = IN; // frmSuitShoot.cs:143
    private double doublefadeAlphaCount; // frmSuitShoot.cs:146
    private int fadeAlphaCount = 0; // frmSuitShoot.cs:147

    // The shared form temporaries (frmSuitShoot.cs:455-456)
    private bool boolTemp = false; // frmSuitShoot.cs:455
    private int intTemp = 0; // frmSuitShoot.cs:456

    // Title screen (frmSuitShoot.cs:718-746). lengthApePic, lengthApe, lengthCreated, lengthTitle, initialpause,
    // middlepause and middlepausecreatedby are GameConstants (:719-728); timeamount (:725) is the step's Ms.
    private bool finishtitle = false; // frmSuitShoot.cs:718
    private int screen = -1; // frmSuitShoot.cs:723
    private int timer = 0; // frmSuitShoot.cs:724
    private bool fadeInandOut = false; // frmSuitShoot.cs:729
    private int middlepausecount = 0; // frmSuitShoot.cs:730
    //Ape
    private int ApeY = -100; // frmSuitShoot.cs:732
    private const int ApeX = (GAMEWIDTH / 2) - (ApeWidth / 2); // frmSuitShoot.cs:733, :1178 (99)
    private const int ApeYStop = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - (ApeHeight / 2) - 15; // frmSuitShoot.cs:734, :1179 (165)
    private const int ApeYSpeed = 4; // frmSuitShoot.cs:735
    private const int ApeWobbleTime = 200; // frmSuitShoot.cs:736
    private int ApeWobbleCount = 0; // frmSuitShoot.cs:737
    private bool ApeWobbleState = false; // frmSuitShoot.cs:738
    private const int maxApeJudderStep = 1; // frmSuitShoot.cs:739
    private const int maxApeJudderMovement = 1; // frmSuitShoot.cs:740
    private int ApeJudderMovement = 0; // frmSuitShoot.cs:741
    private bool ApeWobbleFinish = false; // frmSuitShoot.cs:742
    private int ApeWaitCount = 0; // frmSuitShoot.cs:743

    private bool stagejuststarted = true; // frmSuitShoot.cs:745
    private bool boolDoingStars = false; // frmSuitShoot.cs:746

    private double bigspadeY; // frmSuitShoot.cs:748
    private double bigspadeSpeed = 0; // frmSuitShoot.cs:749
    private const double bigspadeAcc = 0.05; // frmSuitShoot.cs:750
    private bool BigSpadeMove = false; // frmSuitShoot.cs:751
    private bool BigSpadeGone = false; // frmSuitShoot.cs:752
    private int BigSpadeWaitCount = 0; // frmSuitShoot.cs:753
    private const int BigSpadeWait = 2000; // frmSuitShoot.cs:754

    //Border
    private int menuBorderY = GAMEHEIGHT + BOTTOMBARHEIGHT + 200; // frmSuitShoot.cs:757
    private const int menuBorderSpeed = 8; // frmSuitShoot.cs:758
    private bool boolBorderDone = false; // frmSuitShoot.cs:759

    //Options
    private int menuItemMoveComplete = 0; //None complete // frmSuitShoot.cs:762

    private int menuItemShakeCount = 0; // frmSuitShoot.cs:764
    private const int menuItemShakeTime = 90; // frmSuitShoot.cs:765

    private const int menItemSpacing = 50; // frmSuitShoot.cs:767
    private int menuStartY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - menItemSpacing; // frmSuitShoot.cs:768
    private int menuHighScoreY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2); // frmSuitShoot.cs:769
    private int menuExitY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) + menItemSpacing; // frmSuitShoot.cs:770
    private int StartX = -200; // frmSuitShoot.cs:771
    private int HighScoreX = -200; // frmSuitShoot.cs:772
    private int ExitX = -200; // frmSuitShoot.cs:773

    private int menuItemMoveSpeed = 3; // frmSuitShoot.cs:775 (reset at :1454)
    private const int maxMenuJudderStep = 2; // frmSuitShoot.cs:776
    private const int maxMenuJudderMovement = 1; // frmSuitShoot.cs:777
    private int MenuJudderMovement = 0; // frmSuitShoot.cs:778
    private bool boolMenuItemsComplete = false; // frmSuitShoot.cs:779

    //Title Screen
    private bool boolInitialTitleFadeInComplete = false; // frmSuitShoot.cs:782

    /// <param name="rnd">The seeded generator: the ape judder (frmSuitShoot.cs:2571) and the menu-item judder (:2836,
    /// :2875, :2914); pass the one the <paramref name="effects"/> use, as 2009 had one form rnd (:452).</param>
    /// <param name="effects">The dust pool and ProcessDustBitsForMenus (frmSuitShoot.cs:3191-3264).</param>
    /// <param name="music">The music player; null runs without music.</param>
    /// <param name="toMenu">Gives the menu screen to change to, from the shared menu fields the title leaves
    /// (<see cref="TitleMenuState"/>, frmSuitShoot.cs:746-779).</param>
    /// <param name="changeTo">The seam to <see cref="ScreenManager{TStep}.ChangeTo"/>.</param>
    public TitleScreen(
        FastRandom rnd,
        EffectsModel effects,
        MusicPlayer? music,
        Func<TitleMenuState, IScreen<GameStep>> toMenu,
        Action<IScreen<GameStep>> changeTo)
    {
        this.rnd = rnd;
        this.effects = effects;
        this.music = music;
        this.toMenu = toMenu;
        this.changeTo = changeTo;
        bigspadeY = GAMEHEIGHT - (LargeShipHeight / 2) - 150; // frmSuitShoot.cs:1432 (bigspadeY has no initialiser at :748)
    }

    /// <summary>For callers that don't take the state; the menu they give then starts from its own start values.</summary>
    /// <param name="rnd">As the other constructor.</param>
    /// <param name="effects">As the other constructor.</param>
    /// <param name="music">As the other constructor.</param>
    /// <param name="toMenu">Gives the menu screen to change to; the handed-over state is dropped.</param>
    /// <param name="changeTo">As the other constructor.</param>
    public TitleScreen(
        FastRandom rnd,
        EffectsModel effects,
        MusicPlayer? music,
        Func<IScreen<GameStep>> toMenu,
        Action<IScreen<GameStep>> changeTo)
        : this(rnd, effects, music, _ => toMenu(), changeTo)
    {
    }

    public string Name => "Title";

    /// <summary>screen (frmSuitShoot.cs:723): −1 initial pause, 0 the ape, 1 ApeLike presents, 2 created by, 3 the title.</summary>
    internal int Screen => screen;

    internal bool FinishTitle => finishtitle;

    internal bool BoolFadingToBlack => boolFadingToBlack;

    internal bool BoolFadeComplete => boolFadeComplete;

    internal int FadeDirection => fadeDirection;

    internal int FadeAlphaCount => fadeAlphaCount;

    /// <summary>MMbouncecount (frmSuitShoot.cs:171), the logo bounce advanced by the case-2 draw (:4994-4995).</summary>
    internal double MMbouncecount { get; private set; } = 0; // frmSuitShoot.cs:171

    internal bool BoolInitialTitleFadeInComplete => boolInitialTitleFadeInComplete;

    internal double BigSpadeY => bigspadeY;

    /// <summary>
    /// Entering the title: ResetTitleScreenVariables (frmSuitShoot.cs:1411-1460, the :1708 path "to do before going
    /// back through the title screen loop"), then the GP.Stop() of :2547.
    /// </summary>
    public void Enter()
    {
        _leaving = false;
        ResetTitleScreenVariables();

        // Cursor.Hide() (frmSuitShoot.cs:2531) has no equivalent here.

        //Stop Song if game was playing. 2009's GP.Stop() (frmSuitShoot.cs:2547) sits after the break of case -1 and never
        // ran; the port runs it on entering the title, before the first case -1 step, so git is stopped before happy
        // starts (:2618). The port fades git out and stops it when the fade ends, where 2009 cut hard (decision
        // 3bd9959d).
        music?.FadeOutAndStop(SoundTable.Git, SoundTable.MusicFadeOutMs); // frmSuitShoot.cs:2547
    }

    public void Exit()
    {
    }

    /// <summary>frmSuitShoot.cs:1411-1460, verbatim.</summary>
    private void ResetTitleScreenVariables() //To do before going back through the title screen loop
    {
        finishtitle = false; // frmSuitShoot.cs:1413
        screen = -1; // frmSuitShoot.cs:1414
        timer = 0; // frmSuitShoot.cs:1415
        // timeamount = 0 (:1416) has no field here: it is each step's Ms.
        // initialpause = 1000 and middlepause = 1000 (:1417-1418) are the GameConstants of the same values.
        fadeInandOut = false; // frmSuitShoot.cs:1419
        middlepausecount = 0; // frmSuitShoot.cs:1420
        //Ape
        ApeY = -100; // frmSuitShoot.cs:1422
        ApeWobbleCount = 0; // frmSuitShoot.cs:1423
        ApeWobbleState = false; // frmSuitShoot.cs:1424
        ApeJudderMovement = 0; // frmSuitShoot.cs:1425
        ApeWobbleFinish = false; // frmSuitShoot.cs:1426
        ApeWaitCount = 0; // frmSuitShoot.cs:1427

        stagejuststarted = true; // frmSuitShoot.cs:1429
        boolDoingStars = false; // frmSuitShoot.cs:1430

        bigspadeY = GAMEHEIGHT - (LargeShipHeight / 2) - 150; // frmSuitShoot.cs:1432 (bmpLargeShip.Height)
        bigspadeSpeed = 0; // frmSuitShoot.cs:1433
        BigSpadeMove = false; // frmSuitShoot.cs:1434
        BigSpadeGone = false; // frmSuitShoot.cs:1435
        BigSpadeWaitCount = 0; // frmSuitShoot.cs:1436

        //Border
        menuBorderY = GAMEHEIGHT + BOTTOMBARHEIGHT + 200; // frmSuitShoot.cs:1439
        boolBorderDone = false; // frmSuitShoot.cs:1440

        //Options
        menuItemMoveComplete = 0; //None complete // frmSuitShoot.cs:1443

        menuItemShakeCount = 0; // frmSuitShoot.cs:1445

        menuStartY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - menItemSpacing; // frmSuitShoot.cs:1447
        menuHighScoreY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2); // frmSuitShoot.cs:1448
        menuExitY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) + menItemSpacing; // frmSuitShoot.cs:1449
        StartX = -200; // frmSuitShoot.cs:1450
        HighScoreX = -200; // frmSuitShoot.cs:1451
        ExitX = -200; // frmSuitShoot.cs:1452

        menuItemMoveSpeed = 3; // frmSuitShoot.cs:1454
        MenuJudderMovement = 0; // frmSuitShoot.cs:1455
        boolMenuItemsComplete = false; // frmSuitShoot.cs:1456

        //Title Screen
        boolInitialTitleFadeInComplete = false; // frmSuitShoot.cs:1459
    }

    /// <summary>One pass of GameLoop with PROGRAM_State TITLESCREEN (frmSuitShoot.cs:1666-2076), in the 2009 order.</summary>
    public void Update(GameStep step)
    {
        var time = step.Time;
        int timeamount = time.Ms; // frmSuitShoot.cs:1678 (timeamount → Ms)

        //If hit q go to main menu. The q KeyPress (frmSuitShoot.cs:6617-6623) ran in the DoEvents at the end of the
        // previous pass (:2076), so the title's fields at the start of this step are what 2009's menu inherited. The
        // menu gets them (TitleMenuState, ViaQ true) and on Enter runs ResetMainMenuVariables() (:6620), then sets
        // boolMainMenuNeedsOptionsAnimation = true (:6621): the animation continues from wherever the title had the
        // items. ChangeTo is deferred, so this step still runs and draws the title; the menu's first Update is the next
        // step (in 2009 this pass already ran the menu).
        if (step.Input.Keys.QPressed && !_leaving) // frmSuitShoot.cs:6618
        {
            _leaving = true;
            changeTo(toMenu(MenuState(viaQ: true))); // frmSuitShoot.cs:6620-6622
        }

        RunTitleScreen(time); // frmSuitShoot.cs:1721

        //Move to the menu (finishtitle is set in RunTitleScreen), exactly where 2009 sets PROGRAM_STATE.MENU. The menu
        // gets the title's shared fields as RunTitleScreen left them (TitleMenuState, ViaQ false) and on Enter runs the
        // ResetMainMenuVariables() 2009 ran on every title pass (:1723), which leaves
        // boolMainMenuNeedsOptionsAnimation false (:1395): the items stay where the title slid them. If the title ended
        // before the items were all in (boolMenuItemsComplete false; at the port's fixed step Exit is still sliding),
        // the menu sets the flag and finishes that one slide (MenuScreen.Enter remarks). ChangeTo is deferred, so this
        // step still draws the title where 2009's pass drew the menu.
        if (finishtitle && !_leaving) // frmSuitShoot.cs:1722
        {
            _leaving = true;
            changeTo(toMenu(MenuState(viaQ: false))); // frmSuitShoot.cs:1722-1723
        }

        //Process fading
        if (boolFadingToBlack) // frmSuitShoot.cs:2029
        {
            if (!boolFadeComplete) // frmSuitShoot.cs:2031
            {
                doublefadeAlphaCount += fadeSpeed * 1.0 * timeamount; // frmSuitShoot.cs:2033 (elapsed ms → Ms)
                if (doublefadeAlphaCount > 255.0) // frmSuitShoot.cs:2034
                {
                    doublefadeAlphaCount = 255.0; // frmSuitShoot.cs:2036
                    boolFadeComplete = true; //rem still have to set boolfadingtoblack to false, when wanna see again // frmSuitShoot.cs:2037
                }
            }
            if (fadeDirection == OUT) // frmSuitShoot.cs:2042
            {
                fadeAlphaCount = (int)doublefadeAlphaCount; // frmSuitShoot.cs:2044
            }
            else//IN
            {
                fadeAlphaCount = 255 - (int)doublefadeAlphaCount; // frmSuitShoot.cs:2048
            }
        }

        Draw(step.Draw, time); // frmSuitShoot.cs:2054
    }

    /// <summary>The form fields the title shares with the menu (frmSuitShoot.cs:746-779), as they are now.</summary>
    private TitleMenuState MenuState(bool viaQ) => new(
        viaQ,
        StartX, HighScoreX, ExitX, // frmSuitShoot.cs:771-773
        menuItemMoveComplete, // frmSuitShoot.cs:762
        menuItemShakeCount, // frmSuitShoot.cs:764
        menuItemMoveSpeed, // frmSuitShoot.cs:775
        MenuJudderMovement, // frmSuitShoot.cs:778
        boolMenuItemsComplete, // frmSuitShoot.cs:779
        menuStartY, menuHighScoreY, menuExitY, // frmSuitShoot.cs:768-770
        menuBorderY, // frmSuitShoot.cs:757
        boolBorderDone, // frmSuitShoot.cs:759
        boolDoingStars); // frmSuitShoot.cs:746

    /// <summary>RunTitleScreen (frmSuitShoot.cs:2528-2946), verbatim.</summary>
    private void RunTitleScreen(StepTime time)
    {
        int timeamount = time.Ms; // frmSuitShoot.cs:1678 (timeamount → Ms)

        // Cursor.Hide() (frmSuitShoot.cs:2531) has no equivalent here.

        //Update our time count
        timer += timeamount; //timer is the timing i have been using for these screens // frmSuitShoot.cs:2534 (frameCurrentTime − frameLastTime → Ms)

        switch (screen) // frmSuitShoot.cs:2536
        {
            case -1:
                if (timer > initialpause) // frmSuitShoot.cs:2539
                {
                    timer = 0; // frmSuitShoot.cs:2541
                    screen++; // frmSuitShoot.cs:2542
                }
                break;

            // GP.Stop() (frmSuitShoot.cs:2547) is unreachable after this break in 2009; the port runs it in Enter.

            case 0:
                //Here is the Ape doing its thing
                if ((!ApeWobbleState) && (!ApeWobbleFinish)) // frmSuitShoot.cs:2551
                {
                    ApeY = ApeY + (ApeYSpeed * timeamount); // frmSuitShoot.cs:2553
                    if (ApeY >= ApeYStop) // frmSuitShoot.cs:2554
                    {
                        ApeY = ApeYStop; // frmSuitShoot.cs:2556
                        ApeWobbleState = true; // frmSuitShoot.cs:2557
                        boolTemp = false; // frmSuitShoot.cs:2558
                        ApeJudderMovement = 0; // frmSuitShoot.cs:2559
                        ApeWobbleCount = 0; // frmSuitShoot.cs:2560
                        boolFadingToBlack = false; // frmSuitShoot.cs:2561
                    }
                }

                if ((ApeWobbleState) && (!ApeWobbleFinish)) // frmSuitShoot.cs:2565
                {
                    ApeWobbleCount += timeamount; // frmSuitShoot.cs:2567

                    // boolTemp is never set false inside the loop, so after the first passing draw every later pass
                    // takes the first draw, whatever it is (as in 2009).
                    do
                    {
                        intTemp = rnd.Next(2 * maxApeJudderStep + 1) - (maxApeJudderStep); // frmSuitShoot.cs:2571
                        if (((ApeJudderMovement + intTemp) <= maxApeJudderMovement) && ((ApeJudderMovement + intTemp) >= -maxApeJudderMovement)) boolTemp = true; // frmSuitShoot.cs:2572
                    } while (!boolTemp); // frmSuitShoot.cs:2573
                    ApeJudderMovement += intTemp; // frmSuitShoot.cs:2574
                    ApeY += intTemp; // frmSuitShoot.cs:2575

                    if (ApeWobbleCount > ApeWobbleTime) // frmSuitShoot.cs:2577
                    {
                        ApeY = ApeYStop; // frmSuitShoot.cs:2579
                        ApeWobbleFinish = true; // frmSuitShoot.cs:2580
                        boolTemp = false; //reseting as is used somewhere else in code // frmSuitShoot.cs:2581
                        ApeWaitCount = 0; // frmSuitShoot.cs:2582
                    }
                }

                //Fading out
                if ((!boolFadingToBlack) && (ApeWobbleFinish)) // frmSuitShoot.cs:2588
                {
                    ApeWaitCount += timeamount; // frmSuitShoot.cs:2590

                    if (ApeWaitCount > middlepause) // frmSuitShoot.cs:2592
                    {
                        fadeDirection = OUT; // frmSuitShoot.cs:2594
                        doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:2595
                        fadeAlphaCount = 0; // frmSuitShoot.cs:2596
                        boolFadingToBlack = true; // frmSuitShoot.cs:2597
                        boolFadeComplete = false; // frmSuitShoot.cs:2598
                    }
                }

                if (timer > lengthApePic) // frmSuitShoot.cs:2602
                {
                    timer = 0; // frmSuitShoot.cs:2604
                    screen++; // frmSuitShoot.cs:2605
                }
                break;
            case 1:

                if (stagejuststarted) // frmSuitShoot.cs:2610
                {
                    //reset fade
                    boolFadingToBlack = false; // frmSuitShoot.cs:2613
                    boolFadeComplete = false; // frmSuitShoot.cs:2614
                    stagejuststarted = false; // frmSuitShoot.cs:2615

                    //Start Happy
                    // HP.PlayLooping() (frmSuitShoot.cs:2618), faded in from 0 (decision 3bd9959d).
                    music?.FadeInLooping(SoundTable.Happy, SoundTable.HappyTargetVolume, SoundTable.MusicFadeInMs); // frmSuitShoot.cs:2618
                }

                if (!boolFadingToBlack) // frmSuitShoot.cs:2621
                {
                    fadeDirection = IN; // frmSuitShoot.cs:2623
                    doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:2624
                    fadeAlphaCount = 0; // frmSuitShoot.cs:2625
                    boolFadingToBlack = true; // frmSuitShoot.cs:2626
                    boolFadeComplete = false; // frmSuitShoot.cs:2627
                }
                else
                {
                    if (boolFadeComplete) // frmSuitShoot.cs:2631
                    {
                        middlepausecount += timeamount; // frmSuitShoot.cs:2633
                        if (middlepausecount > middlepause) // frmSuitShoot.cs:2634
                        {
                            if (fadeDirection == OUT) fadeInandOut = true; // frmSuitShoot.cs:2636
                            else
                            {
                                doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:2639
                                fadeAlphaCount = 0; // frmSuitShoot.cs:2640
                                fadeDirection = OUT; // frmSuitShoot.cs:2641
                                boolFadingToBlack = true; // frmSuitShoot.cs:2642
                                boolFadeComplete = false; // frmSuitShoot.cs:2643
                            }
                        }
                    }
                }


                if ((timer > lengthApe) && (fadeInandOut)) // frmSuitShoot.cs:2650
                {
                    fadeInandOut = false; // frmSuitShoot.cs:2652
                    timer = 0; // frmSuitShoot.cs:2653
                    middlepausecount = 0; // frmSuitShoot.cs:2654
                    screen++; // frmSuitShoot.cs:2655
                    stagejuststarted = true; // frmSuitShoot.cs:2656
                }
                break;
            case 2:

                if (stagejuststarted) // frmSuitShoot.cs:2661
                {
                    //reset fade
                    boolFadingToBlack = false; // frmSuitShoot.cs:2664
                    boolFadeComplete = false; // frmSuitShoot.cs:2665
                    stagejuststarted = false; // frmSuitShoot.cs:2666
                }

                if (!boolFadingToBlack) // frmSuitShoot.cs:2669
                {
                    fadeDirection = IN; // frmSuitShoot.cs:2671
                    doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:2672
                    fadeAlphaCount = 0; // frmSuitShoot.cs:2673
                    boolFadingToBlack = true; // frmSuitShoot.cs:2674
                    boolFadeComplete = false; // frmSuitShoot.cs:2675
                }
                else
                {
                    if (boolFadeComplete) // frmSuitShoot.cs:2679
                    {
                        middlepausecount += timeamount; // frmSuitShoot.cs:2681
                        if (middlepausecount > middlepausecreatedby) // frmSuitShoot.cs:2682
                        {
                            if (fadeDirection == OUT) // frmSuitShoot.cs:2684
                            {
                                fadeInandOut = true; // frmSuitShoot.cs:2686
                            }
                            else
                            {
                                // Unlike case 1 (:2642), 2009 does not set boolFadingToBlack here (it is already true).
                                doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:2691
                                fadeAlphaCount = 0; // frmSuitShoot.cs:2692
                                fadeDirection = OUT; // frmSuitShoot.cs:2693
                                boolFadeComplete = false; // frmSuitShoot.cs:2694
                            }

                        }
                    }
                }


                if ((timer > lengthCreated) && (fadeInandOut)) // frmSuitShoot.cs:2702
                {
                    stagejuststarted = true; // frmSuitShoot.cs:2704
                    timer = 0; // frmSuitShoot.cs:2705
                    middlepausecount = 0; // frmSuitShoot.cs:2706
                    screen++; // frmSuitShoot.cs:2707
                }
                break;
            case 3: //TITLE SCREEN OF SUIT SHOOT
                if (stagejuststarted) // frmSuitShoot.cs:2711
                {
                    //reset fade
                    boolFadingToBlack = false; //Not Needed // frmSuitShoot.cs:2714

                    stagejuststarted = false; // frmSuitShoot.cs:2716

                    boolFadingToBlack = true; // frmSuitShoot.cs:2718
                    doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:2719
                    fadeAlphaCount = 0; // frmSuitShoot.cs:2720
                    fadeDirection = IN; // frmSuitShoot.cs:2721
                    boolFadeComplete = false; // frmSuitShoot.cs:2722

                    //Reset Spade Move ****
                    bigspadeSpeed = 0; // frmSuitShoot.cs:2725
                    bigspadeY = GAMEHEIGHT - (LargeShipHeight / 2) - 150; // frmSuitShoot.cs:2726 (bmpLargeShip.Height)
                    BigSpadeWaitCount = 0; // frmSuitShoot.cs:2727
                    BigSpadeGone = false; // frmSuitShoot.cs:2728
                    BigSpadeMove = false; // frmSuitShoot.cs:2729

                    //Reset the Menu Option bits
                    menuItemMoveComplete = 0; //None complete // frmSuitShoot.cs:2732

                    menuItemShakeCount = 0; // frmSuitShoot.cs:2734

                    menuStartY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - menItemSpacing; // frmSuitShoot.cs:2736
                    menuHighScoreY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2); // frmSuitShoot.cs:2737
                    menuExitY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) + menItemSpacing; // frmSuitShoot.cs:2738
                    StartX = -200; // frmSuitShoot.cs:2739
                    HighScoreX = -200; // frmSuitShoot.cs:2740
                    ExitX = -200; // frmSuitShoot.cs:2741

                    MenuJudderMovement = 0; // frmSuitShoot.cs:2743
                    boolMenuItemsComplete = false; // frmSuitShoot.cs:2744

                    //Border stuff
                    menuBorderY = GAMEHEIGHT + BOTTOMBARHEIGHT + 200; // frmSuitShoot.cs:2747
                    boolBorderDone = false; // frmSuitShoot.cs:2748
                }

                //Check to see if initial fade in is complete
                if ((!boolInitialTitleFadeInComplete) && (boolFadeComplete)) // frmSuitShoot.cs:2752
                {
                    boolInitialTitleFadeInComplete = true; // frmSuitShoot.cs:2754
                    //reset fade
                    boolFadingToBlack = false; // frmSuitShoot.cs:2756
                    boolFadeComplete = false; // frmSuitShoot.cs:2757

                    boolDoingStars = true; //Are we doing stars in the background? // frmSuitShoot.cs:2759

                    //Reset the stars array
                    effects.DustBits.Clear(); // frmSuitShoot.cs:2762-2763 (numDustBits = 0; dustBits[k] = null)

                    BigSpadeWaitCount = 0; // frmSuitShoot.cs:2765
                }


                if (boolDoingStars) // frmSuitShoot.cs:2769
                {

                    effects.ProcessDustBitsForMenus(time); // frmSuitShoot.cs:2772

                    // 2009's reorder loop (:3210-3217) wrote the shared boolTemp and left it true whenever it ran
                    // (numDustBits > 0), which is what the menu-item judder loops (:2834-2838) then see. The port's
                    // count is taken after the add (:3260), not before it.
                    if (effects.DustBits.Count > 0) boolTemp = true; // frmSuitShoot.cs:3212-3217

                }//End of bool doing stars


                //Update Big Spade Movement
                if (boolDoingStars) //Just using this as a test as these start after fade which is when i wanna start // frmSuitShoot.cs:2778
                {
                    BigSpadeWaitCount += timeamount; // frmSuitShoot.cs:2780
                    if (BigSpadeWaitCount > BigSpadeWait) BigSpadeMove = true; //Get moving! // frmSuitShoot.cs:2781
                }

                //Update movement
                if (BigSpadeMove) // frmSuitShoot.cs:2785
                {
                    bigspadeSpeed += bigspadeAcc; // frmSuitShoot.cs:2787
                    //Addd the negative as we going upwards
                    bigspadeY -= bigspadeSpeed; // frmSuitShoot.cs:2789

                    if (bigspadeY < -GAMEHEIGHT) // frmSuitShoot.cs:2791
                    {
                        BigSpadeGone = true; // frmSuitShoot.cs:2793
                        BigSpadeMove = false; // frmSuitShoot.cs:2794
                    }
                }

                if ((BigSpadeGone) && (!boolBorderDone)) // frmSuitShoot.cs:2798
                {
                    menuBorderY -= menuBorderSpeed; // frmSuitShoot.cs:2800

                    if (menuBorderY <= 0) // frmSuitShoot.cs:2802
                    {
                        menuBorderY = 0; // frmSuitShoot.cs:2804
                        boolBorderDone = true; // frmSuitShoot.cs:2805
                    }

                }

                if ((boolBorderDone) && (!boolMenuItemsComplete)) // frmSuitShoot.cs:2810
                {
                    // The judder loops' condition reads maxMenuJudderMovement + intTemp (:2837, :2876, :2915), not
                    // MenuJudderMovement + intTemp: a 2009 typo, kept.
                    //Bring in the options in white
                    switch (menuItemMoveComplete) // frmSuitShoot.cs:2813
                    {
                        case 0: //START
                            //None are finished
                            if (StartX < (GAMEWIDTH / 2)) // frmSuitShoot.cs:2817
                            {
                                //Move him in!
                                StartX += menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2820
                                if (StartX >= (GAMEWIDTH / 2)) // frmSuitShoot.cs:2821
                                {
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2823
                                    StartX = GAMEWIDTH / 2; // frmSuitShoot.cs:2824

                                    //Get ready for judder
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2827
                                }
                            }
                            else
                            {
                                menuItemShakeCount += timeamount; // frmSuitShoot.cs:2832

                                do
                                {
                                    intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep); // frmSuitShoot.cs:2836
                                    if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true; // frmSuitShoot.cs:2837
                                } while (!boolTemp); // frmSuitShoot.cs:2838
                                MenuJudderMovement += intTemp; // frmSuitShoot.cs:2839
                                StartX += intTemp; // frmSuitShoot.cs:2840

                                if (menuItemShakeCount > menuItemShakeTime) // frmSuitShoot.cs:2842
                                {
                                    //Finish shake
                                    StartX = GAMEWIDTH / 2; // frmSuitShoot.cs:2845
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2846
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2847
                                    menuItemMoveComplete = 1; // frmSuitShoot.cs:2848

                                }
                            }
                            break;

                        case 1: //HIGHSCORE
                            //None are finished
                            if (HighScoreX < (GAMEWIDTH / 2)) // frmSuitShoot.cs:2856
                            {
                                //Move him in!
                                HighScoreX += menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2859
                                if (HighScoreX >= (GAMEWIDTH / 2)) // frmSuitShoot.cs:2860
                                {
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2862
                                    HighScoreX = GAMEWIDTH / 2; // frmSuitShoot.cs:2863

                                    //Get ready for judder
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2866
                                }
                            }
                            else
                            {
                                menuItemShakeCount += timeamount; // frmSuitShoot.cs:2871

                                do
                                {
                                    intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep); // frmSuitShoot.cs:2875
                                    if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true; // frmSuitShoot.cs:2876
                                } while (!boolTemp); // frmSuitShoot.cs:2877
                                MenuJudderMovement += intTemp; // frmSuitShoot.cs:2878
                                HighScoreX += intTemp; // frmSuitShoot.cs:2879

                                if (menuItemShakeCount > menuItemShakeTime) // frmSuitShoot.cs:2881
                                {
                                    //Finish shake
                                    HighScoreX = GAMEWIDTH / 2; // frmSuitShoot.cs:2884
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2885
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2886
                                    menuItemMoveComplete = 2; // frmSuitShoot.cs:2887

                                }
                            }
                            break;

                        case 2: //EXIT
                            //None are finished
                            if (ExitX < (GAMEWIDTH / 2)) // frmSuitShoot.cs:2895
                            {
                                //Move him in!
                                ExitX += menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2898
                                if (ExitX >= (GAMEWIDTH / 2)) // frmSuitShoot.cs:2899
                                {
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2901
                                    ExitX = GAMEWIDTH / 2; // frmSuitShoot.cs:2902

                                    //Get ready for judder
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2905
                                }
                            }
                            else
                            {
                                menuItemShakeCount += timeamount; // frmSuitShoot.cs:2910

                                do
                                {
                                    intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep); // frmSuitShoot.cs:2914
                                    if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true; // frmSuitShoot.cs:2915
                                } while (!boolTemp); // frmSuitShoot.cs:2916
                                MenuJudderMovement += intTemp; // frmSuitShoot.cs:2917
                                ExitX += intTemp; // frmSuitShoot.cs:2918

                                if (menuItemShakeCount > menuItemShakeTime) // frmSuitShoot.cs:2920
                                {
                                    //Finish shake
                                    ExitX = GAMEWIDTH / 2; // frmSuitShoot.cs:2923
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2924
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2925
                                    menuItemMoveComplete = 3; // frmSuitShoot.cs:2926

                                }
                            }
                            break;

                        case 3:
                            boolMenuItemsComplete = true; // frmSuitShoot.cs:2933
                            break;
                    }
                }


                // As in 2009, the title can end here before the ship, border and menu items have finished moving.
                if ((timer > lengthTitle)) // frmSuitShoot.cs:2939
                {
                    timer = 0; // frmSuitShoot.cs:2941
                    finishtitle = true; // frmSuitShoot.cs:2942
                }
                break;
        }
    }

    /// <summary>
    /// AnimateAndDraw's TITLESCREEN case (frmSuitShoot.cs:4979-5037) in its call order. The logo bounce update
    /// (:4994-4995) runs here, as in 2009. Every half below is the 2009 int division.
    /// </summary>
    internal void Draw(ISpriteDraw g, StepTime time)
    {
        const double frameTIME = StepTime.Seconds; // frmSuitShoot.cs:1677 (frameTIME → Seconds)

        switch (screen) // frmSuitShoot.cs:4982
        {
            case 0: //The Ape
                g.DrawImage(Ape2, ApeX, ApeY, ApeWidth, ApeHeight); // frmSuitShoot.cs:4985
                break;
            case 1: //ApeLike Presents
                g.DrawImage(ApeLikeTitle, 0, 0, FullWidth, FullHeight); // frmSuitShoot.cs:4988
                break;
            case 2: //A Game by...
                g.DrawImage(CreatedByAlex, 0, 0, FullWidth, FullHeight); // frmSuitShoot.cs:4991

                //Draw the logo
                MMbouncecount += MMbouncespeed * frameTIME; // frmSuitShoot.cs:4994
                if (MMbouncecount > 0.2) MMbouncecount = 0.0; // frmSuitShoot.cs:4995
                int w = (int)(MMWidth * (1.0 + MMbouncecount));
                int h = (int)(MMHeight * (1.0 + MMbouncecount));
                g.DrawImage(MM, 60 - (w / 2), GAMEHEIGHT - 120 - (h / 2), w, h); // frmSuitShoot.cs:4996

                // "With Funky Fresh Tunes\n By MistaMerlin" in fontRetry, Brushes.Red at (100, GAMEHEIGHT − 135) (:4997).
                // DrawString draws no line breaks, so the second line goes one baked font height (xirod6, 8 px)
                // lower; GDI+'s line height for Xirod 6 differs by a few px (the 1–3 px text quirk).
                var lines = "With Funky Fresh Tunes\n By MistaMerlin".Split('\n');
                float lineHeight = RetryLineHeight;
                for (int i = 0; i < lines.Length; i++)
                {
                    g.DrawString(GameFont.Retry, lines[i], Red, 100, GAMEHEIGHT - 135 + (i * lineHeight)); // frmSuitShoot.cs:4997
                }
                break;
            case 3: //Titlescreen for SuitShoot
                //Draw the Dust. DrawRectangle(Pens.WhiteSmoke, x, y, 1, 1) with a 1-px pen covers 2×2 pixels
                // (DustBit.Size + 1), the same assumption as GameScreen's dust (:5179).
                if (boolDoingStars) // frmSuitShoot.cs:5001
                {
                    var whiteSmoke = GameScreen.ToArgb(DustBit.Colour);
                    for (int i = 0; i < effects.DustBits.Count; i++) // frmSuitShoot.cs:5003
                    {
                        var d = effects.DustBits[i]!;
                        g.FillRectangle(whiteSmoke, (int)d.XPosition, (int)d.YPosition, DustBit.Size + 1, DustBit.Size + 1); // frmSuitShoot.cs:5005
                    }
                }

                //Title Words "SuitShoot"
                g.DrawImage(ShootSuit, 0, 0, FullWidth, FullHeight); // frmSuitShoot.cs:5010
                //Big Spade
                if (!BigSpadeGone) // frmSuitShoot.cs:5012
                {
                    // The BigSpade draw (:5014) is commented out in 2009: only the large ship is drawn.
                    g.DrawImage(ShipLarge, (GAMEWIDTH / 2) - (LargeShipWidth / 2), (int)bigspadeY, LargeShipWidth, LargeShipHeight); // frmSuitShoot.cs:5015
                }
                //Border
                if (BigSpadeGone) g.DrawImage(ShootSuitBorder, 0, menuBorderY, FullWidth, FullHeight); // frmSuitShoot.cs:5018
                //Menu Options/Text
                if (boolBorderDone) // frmSuitShoot.cs:5020
                {
                    //Draw the Menu Items
                    g.DrawImage(StartWhite, StartX - (StartWhiteWidth / 2), menuStartY, StartWhiteWidth, StartWhiteHeight); // frmSuitShoot.cs:5023
                    g.DrawImage(HighScoresWhite, HighScoreX - (HighScoresWhiteWidth / 2), menuHighScoreY, HighScoresWhiteWidth, HighScoresWhiteHeight); // frmSuitShoot.cs:5024
                    g.DrawImage(ExitWhite, ExitX - (ExitWhiteWidth / 2), menuExitY, ExitWhiteWidth, ExitWhiteHeight); // frmSuitShoot.cs:5025
                }

                break;

        }
        //Draw in the fade to black
        if (boolFadingToBlack) // frmSuitShoot.cs:5032
        {
            g.FillRectangle(Argb.FromArgb(fadeAlphaCount, 0, 0, 0), 0, 0, GAMEWIDTH, GAMEHEIGHT + BOTTOMBARHEIGHT); // frmSuitShoot.cs:5034-5035
        }
    }

    /// <summary>The baked size of fontRetry's file (xirod6, <see cref="GameFonts.All"/>), used as its line height.</summary>
    private static readonly float RetryLineHeight =
        GameFonts.All.First(f => f.Name == GameFonts.FileFor(GameFont.Retry)).Size;
}
