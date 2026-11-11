using System.Globalization;
using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Game;
using SuitShoot.Graphics;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Screens;

/// <summary>
/// The 2009 main menu: the MENU branch of GameLoop (frmSuitShoot.cs:1726-1729) running RunMainMenu (:2256-2525), the
/// menu keys of frmSuitShoot_KeyDown (:6237-6349), the fade processing of the same pass (:2029-2050) and the MENU
/// branch of AnimateAndDraw (:5039-5118) with DrawHighScoreTable (:6075-6195), recorded onto the step's
/// <see cref="ISpriteDraw"/>. ResetMainMenuVariables (:1390-1409) runs on <see cref="Enter"/>. Submenus: Start
/// (menuGAME, the instruction screen, then the game), High Scores (menuHIGHSCORES, the table read from HScore.ppp) and
/// Exit (<see cref="IAppControl.Quit"/>). Pure: no yak2d types.
/// </summary>
/// <remarks>
/// <para>Time mapping (Q1): <c>timeamount</c> → <see cref="StepTime.Ms"/>.</para>
/// <para>Pass order, as 2009: the KeyDown handled in the previous pass's DoEvents (:2076), then RunMainMenu (:1727),
/// then the fade (:2029-2050), then the draw (:2054).</para>
/// <para>Leaving for the game goes through the <c>changeTo</c> seam (deferred, as the title's): the step that asks still
/// draws the menu, and the game's first Update is the next step.</para>
/// </remarks>
public sealed class MenuScreen : IScreen<GameStep>
{
    // Bitmap sizes the 2009 code read from the loaded bitmaps (frmSuitShoot.cs:1028-1046); the sizes are those of the
    // pixel-exact conversions in assets/manifest.json (checked by MenuScreenTests).
    private const string ShootSuit = "ShootSuit"; // bmpSuitShootTitle (:1028), 300×510
    private const string ShootSuitBorder = "ShootSuitBorder"; // bmpSuitShootMenu (:1030), 300×510
    private const string tempInstructionScreen = "tempInstructionScreen"; // bmpInstructionScreen (:1034), 300×510
    private const int FullWidth = 300; // the three full-screen menu pngs are 300×510
    private const int FullHeight = 510;
    private const string HighScoreFrame = "HighScoreFrame"; // bmpHighScoreFrame (:1036)
    private const int HighScoreFrameWidth = 239; // images/HighScoreFrame.png
    private const int HighScoreFrameHeight = 321; // images/HighScoreFrame.png
    private const string StartWhite = "StartWhite"; // bmpStartWhite (:1041)
    private const string StartRed = "StartRed"; // bmpStartRed (:1042)
    private const int StartWidth = 120; // images/StartWhite.png, images/StartRed.png (height 18)
    private const int StartHeight = 18;
    private const string HighScoresWhite = "HighScoresWhite"; // bmpHighScoresWhite (:1043)
    private const string HighScoresRed = "HighScoresRed"; // bmpHighScoresRed (:1044)
    private const int HighScoresWidth = 226; // images/HighScoresWhite.png, images/HighScoresRed.png (height 18)
    private const int HighScoresHeight = 18;
    private const string ExitWhite = "ExitWhite"; // bmpExitWhite (:1045); the see-through png (decision O4)
    private const string ExitRed = "ExitRed"; // bmpExitRed (:1046); the see-through png (decision O4)
    private const int ExitWidth = 79; // images/ExitWhite.png, images/ExitRed.png (height 18)
    private const int ExitHeight = 18;

    private static readonly Argb Cyan = Argb.FromArgb(0, 255, 255); // Brushes.Cyan (:6089)
    private static readonly Argb DarkCyan = Argb.FromArgb(0, 139, 139); // Brushes.DarkCyan (:6184)

    private readonly FastRandom rnd; // frmSuitShoot.cs:452 (the form's one rnd)
    private readonly EffectsModel effects; // dustBits/numDustBits (frmSuitShoot.cs:467-470), shared with the title
    private readonly MusicPlayer? music; // HP (frmSuitShoot.cs:29)
    private readonly Func<IScreen<GameStep>> toGame;
    private readonly Action<IScreen<GameStep>> changeTo;
    private readonly IAppControl app;
    private readonly TitleMenuState? titleState; // the title's shared fields at the handover; null without a title

    // Set once this screen has asked for the game; cleared on Enter. 2009 left the menu state at once; here the asking
    // step still runs, and later steps (without a manager) must not ask again.
    private bool _leaving;

    // High score table (frmSuitShoot.cs:40-46)
    private readonly string HighScoreFileName; // frmSuitShoot.cs:40
    private readonly HighScoreTable Highscoretable = new HighScoreTable(); // frmSuitShoot.cs:42
    private readonly string[] HighScoreNames = new string[HighScoreTable.NumberOfHighScoresInTable]; // frmSuitShoot.cs:44
    private readonly int[] HighScoreScores = new int[HighScoreTable.NumberOfHighScoresInTable]; // frmSuitShoot.cs:45
    private readonly int[] ValidationCodes = new int[HighScoreTable.NumberOfHighScoresInTable]; // frmSuitShoot.cs:46

    // Fade (frmSuitShoot.cs:139-147; IN, OUT and fadeSpeed are GameConstants :141-145)
    private bool boolFadingToBlack = false; // frmSuitShoot.cs:139
    private bool boolFadeComplete = false; // frmSuitShoot.cs:140
    private int fadeDirection = IN; // frmSuitShoot.cs:143
    private double doublefadeAlphaCount; // frmSuitShoot.cs:146
    private int fadeAlphaCount = 0; // frmSuitShoot.cs:147

    // The shared form temporaries (frmSuitShoot.cs:455-456)
    private bool boolTemp = false; // frmSuitShoot.cs:455
    private int intTemp = 0; // frmSuitShoot.cs:456

    private bool boolDoingStars = false; // frmSuitShoot.cs:746

    //Border
    private int menuBorderY = GAMEHEIGHT + BOTTOMBARHEIGHT + 200; // frmSuitShoot.cs:757
    private const int menuBorderSpeed = 8; // frmSuitShoot.cs:758 (the menu's border slide is a port deviation, decision db94dbce)
    // boolBorderDone and boolMenuItemsComplete are never read by 2009's MENU code (RunMainMenu :2256-2525, the MENU
    // draw :5039-5118); they are carried from the title so the form state is whole. The port's border slide (decision
    // db94dbce) sets boolBorderDone as the title does (:2805).
    private bool boolBorderDone = false; // frmSuitShoot.cs:759
    private bool boolMenuItemsComplete = false; // frmSuitShoot.cs:779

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

    private int menuItemMoveSpeed = 3; // frmSuitShoot.cs:775
    private const int maxMenuJudderStep = 2; // frmSuitShoot.cs:776
    private const int maxMenuJudderMovement = 1; // frmSuitShoot.cs:777
    private int MenuJudderMovement = 0; // frmSuitShoot.cs:778

    //When going to start screen
    private bool boolMovingToStart = false; // frmSuitShoot.cs:785

    //Main Menu Variables
    private int numOptionSelected = 0; //generics for menus (ie 0 is first time etc) // frmSuitShoot.cs:790

    private int numCurrentMenu = 0; //Start at Main // frmSuitShoot.cs:792

    private bool boolMainMenuNeedsOptionsAnimation = false; // frmSuitShoot.cs:794

    private bool boolJustGotToStartScreen = false; //Used so i know when i have just have to start fading in the instructions screen // frmSuitShoot.cs:796

    internal const int menuMAIN = 0; // frmSuitShoot.cs:798
    internal const int menuGAME = 1; // frmSuitShoot.cs:799
    internal const int menuHIGHSCORES = 2; // frmSuitShoot.cs:800
    internal const int menuEXIT = 3; // frmSuitShoot.cs:801

    private bool boolJustGotToMenu = true; // frmSuitShoot.cs:803
    private bool boolTransistionComplete = false; // frmSuitShoot.cs:804
    private bool boolLeavingScreen = false; // frmSuitShoot.cs:805

    private int HighScoreTableX = -500; // frmSuitShoot.cs:807
    private int HighScoreTableY = (GAMEHEIGHT / 2) + 30; // frmSuitShoot.cs:808
    private const int HighScoreTableSpeed = 3; // frmSuitShoot.cs:809

    private bool boolTableInComplete = false; // frmSuitShoot.cs:811

    private const int hsRankx = 7; // frmSuitShoot.cs:813
    private const int hsNamex = 28; // frmSuitShoot.cs:814
    private const int hsScorex = 142; // frmSuitShoot.cs:815
    private const int hsLineSpacing = 27; // frmSuitShoot.cs:816
    private const int hsYAdjust = -30; // frmSuitShoot.cs:817

    private Argb myTopScoreBrush; // frmSuitShoot.cs:819
    private double TopScoreColourCount = 0; // frmSuitShoot.cs:820
    private const double TopScoreColourRate = 1.3; // frmSuitShoot.cs:821
    private int TopScoreColourDirection = +1; // frmSuitShoot.cs:822

    /// <param name="rnd">The seeded generator for the menu-item judder (frmSuitShoot.cs:2334, :2373, :2411); pass the
    /// one the title and <paramref name="effects"/> use, as 2009 had one form rnd (:452).</param>
    /// <param name="effects">The dust pool and ProcessDustBitsForMenus (frmSuitShoot.cs:3191-3264); the title's, so the
    /// dust carries over as the form's one dustBits array did.</param>
    /// <param name="music">The music player; null runs without music.</param>
    /// <param name="toGame">Gives the game screen to change to.</param>
    /// <param name="changeTo">The seam to <see cref="ScreenManager{TStep}.ChangeTo"/>.</param>
    /// <param name="app">Exit's quit hook (frmSuitShoot.cs:6332-6334).</param>
    /// <param name="highScoreFileName">The table file; null is <see cref="HighScoreTable.DefaultFileName"/>
    /// (frmSuitShoot.cs:40).</param>
    /// <param name="titleState">The shared fields the title left (frmSuitShoot.cs:746-779); null when no title came
    /// before this menu.</param>
    public MenuScreen(
        FastRandom rnd,
        EffectsModel effects,
        MusicPlayer? music,
        Func<IScreen<GameStep>> toGame,
        Action<IScreen<GameStep>> changeTo,
        IAppControl app,
        string? highScoreFileName = null,
        TitleMenuState? titleState = null)
    {
        this.rnd = rnd;
        this.effects = effects;
        this.music = music;
        this.toGame = toGame;
        this.changeTo = changeTo;
        this.app = app;
        this.titleState = titleState;
        HighScoreFileName = highScoreFileName ?? HighScoreTable.DefaultFileName; // frmSuitShoot.cs:40
        for (int i = 0; i < HighScoreNames.Length; i++) HighScoreNames[i] = ""; // filled by the first Update's read
    }

    public string Name => "Menu";

    internal int NumOptionSelected => numOptionSelected;

    internal int NumCurrentMenu => numCurrentMenu;

    internal bool BoolMainMenuNeedsOptionsAnimation => boolMainMenuNeedsOptionsAnimation;

    internal bool BoolFadingToBlack => boolFadingToBlack;

    internal bool BoolFadeComplete => boolFadeComplete;

    internal int FadeDirection => fadeDirection;

    internal bool BoolTransistionComplete => boolTransistionComplete;

    internal bool BoolTableInComplete => boolTableInComplete;

    internal int HighScoreTableXPosition => HighScoreTableX;

    internal int StartXPosition => StartX;

    internal int HighScoreXPosition => HighScoreX;

    internal int ExitXPosition => ExitX;

    internal int MenuBorderYPosition => menuBorderY;

    internal bool BoolDoingStars => boolDoingStars;

    internal bool BoolBorderDone => boolBorderDone;

    internal bool BoolMenuItemsComplete => boolMenuItemsComplete;

    internal int MenuItemMoveComplete => menuItemMoveComplete;

    internal IReadOnlyList<string> HighScoreNamesList => HighScoreNames;

    internal IReadOnlyList<int> HighScoreScoresList => HighScoreScores;

    internal string HighScoreFile => HighScoreFileName;

    /// <summary>
    /// Entering the menu: ResetMainMenuVariables (frmSuitShoot.cs:1390-1409) over the shared fields the title handed
    /// over (<see cref="TitleMenuState"/>, :746-779), as 2009's menu inherited the form's fields from the title.
    /// </summary>
    /// <remarks>
    /// <para>Natural end of the title (ResetMainMenuVariables at :1723): boolMainMenuNeedsOptionsAnimation is left false
    /// (:1395), so the items stay where the title slid them and Start just turns red (numOptionSelected 0, :5073).</para>
    /// <para>Port deviation on the natural end: the title's big spade (:2787-2789) and border (:2800) move per frame, so
    /// at 2009's uncapped frame rate (:2076-2078) all three items were in long before lengthTitle (:2939). At the port's
    /// fixed step the title ends with Exit still sliding (Start and High Scores at rest), and the flag left false would
    /// freeze Exit off-screen for good. So when the title had not finished the items (boolMenuItemsComplete false,
    /// :2810, :2933) the flag is set true and the menu's animation (:2308-2431) carries on from the handed-over
    /// positions: the items already in stay, the rest finish their one slide. Nothing restarts from −200.</para>
    /// <para>q (:6618-6623): ResetMainMenuVariables (:6620), then the flag true (:6621), so the options animation
    /// continues from wherever the title had the items (once from −200 after an early q; nothing more to slide after a
    /// late one).</para>
    /// <para>No title state (a menu with no title before it): today's start values, items at −200 (:1450-1452) with the
    /// flag true (:6621), border at rest (:2804), dust on (:2759).</para>
    /// <para>Port deviation after a q (operator decision db94dbce, 2026-11-11): in 2009 an early q handed over the
    /// border at 710 (GAMEHEIGHT + BOTTOMBARHEIGHT + 200, :757, :1439), which the menu never moved (:2256-2525), and
    /// boolDoingStars false (:2759), so that menu showed no border and no dust. Here the title-state path sets
    /// boolDoingStars true, so every menu draws the dust (:5043); and each menu step finishes the title's border slide
    /// with the title's rule (:2798-2805): while menuBorderY &gt; 0 it drops by menuBorderSpeed (8), then clamps to 0 with
    /// boolBorderDone true. Nothing restarts; a border already at 0 stays there. The slide runs on every page, and the
    /// border is still not drawn on the game-instructions page (menuGAME, :5052).</para>
    /// <para>The fade is reset on both paths (not part of the handover).</para>
    /// </remarks>
    public void Enter()
    {
        _leaving = false;
        if (titleState is { } t)
        {
            // The form fields the title left (frmSuitShoot.cs:746-779), as the 2009 menu inherited them.
            StartX = t.StartX; // frmSuitShoot.cs:771
            HighScoreX = t.HighScoreX; // frmSuitShoot.cs:772
            ExitX = t.ExitX; // frmSuitShoot.cs:773
            menuItemMoveComplete = t.MenuItemMoveComplete; // frmSuitShoot.cs:762
            menuItemShakeCount = t.MenuItemShakeCount; // frmSuitShoot.cs:764
            menuItemMoveSpeed = t.MenuItemMoveSpeed; // frmSuitShoot.cs:775
            MenuJudderMovement = t.MenuJudderMovement; // frmSuitShoot.cs:778
            boolMenuItemsComplete = t.BoolMenuItemsComplete; // frmSuitShoot.cs:779
            menuStartY = t.MenuStartY; // frmSuitShoot.cs:768
            menuHighScoreY = t.MenuHighScoreY; // frmSuitShoot.cs:769
            menuExitY = t.MenuExitY; // frmSuitShoot.cs:770
            menuBorderY = t.MenuBorderY; // frmSuitShoot.cs:757
            boolBorderDone = t.BoolBorderDone; // frmSuitShoot.cs:759
            boolDoingStars = true; // port deviation (decision db94dbce): 2009 inherited t.BoolDoingStars (:746)

            ResetMainMenuVariables(); // natural end frmSuitShoot.cs:1723 / q :6620 (flag false, :1395)
            if (t.ViaQ) boolMainMenuNeedsOptionsAnimation = true; // frmSuitShoot.cs:6621, q only
            // Port deviation (see remarks): a natural end before the title finished sliding the items in keeps the
            // animation going from where the title left them, instead of freezing the rest off-screen.
            else if (!t.BoolMenuItemsComplete) boolMainMenuNeedsOptionsAnimation = true; // frmSuitShoot.cs:2810, :2933
        }
        else
        {
            // No title before this menu: today's start values (see remarks).
            ResetMainMenuVariables();
            boolMainMenuNeedsOptionsAnimation = true; // frmSuitShoot.cs:6621

            StartX = -200; // frmSuitShoot.cs:1450
            HighScoreX = -200; // frmSuitShoot.cs:1451
            ExitX = -200; // frmSuitShoot.cs:1452
            menuItemMoveComplete = 0; // frmSuitShoot.cs:1443
            menuItemShakeCount = 0; // frmSuitShoot.cs:1445
            menuItemMoveSpeed = 3; // frmSuitShoot.cs:1454
            MenuJudderMovement = 0; // frmSuitShoot.cs:1455
            menuStartY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) - menItemSpacing; // frmSuitShoot.cs:1447
            menuHighScoreY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2); // frmSuitShoot.cs:1448
            menuExitY = ((GAMEHEIGHT + BOTTOMBARHEIGHT) / 2) + menItemSpacing; // frmSuitShoot.cs:1449
            menuBorderY = 0; // frmSuitShoot.cs:2804 (the finished title's border; the menu only draws it, :5052)
            boolDoingStars = true; // frmSuitShoot.cs:2759 (the finished title's dust)
        }

        // Both paths: no fade carried over.
        boolFadingToBlack = false;
        boolFadeComplete = false;
        fadeDirection = IN;
        doublefadeAlphaCount = 0.0;
        fadeAlphaCount = 0;
    }

    public void Exit()
    {
    }

    /// <summary>frmSuitShoot.cs:1390-1409, verbatim.</summary>
    private void ResetMainMenuVariables()
    {

        numOptionSelected = 0; //generics for menus (ie 0 is first time etc) // frmSuitShoot.cs:1393
        numCurrentMenu = 0; //Start at Main // frmSuitShoot.cs:1394
        boolMainMenuNeedsOptionsAnimation = false; // frmSuitShoot.cs:1395
        boolJustGotToStartScreen = false; //Used so i know when i have just have to start fading in the instructions screen // frmSuitShoot.cs:1396
        boolJustGotToMenu = true; // frmSuitShoot.cs:1397
        boolTransistionComplete = false; // frmSuitShoot.cs:1398
        boolLeavingScreen = false; // frmSuitShoot.cs:1399
        HighScoreTableX = -500; // frmSuitShoot.cs:1400
        HighScoreTableY = (GAMEHEIGHT / 2) + 30; // frmSuitShoot.cs:1401
        boolTableInComplete = false; // frmSuitShoot.cs:1402
        TopScoreColourCount = 0; // frmSuitShoot.cs:1403
        TopScoreColourDirection = +1; // frmSuitShoot.cs:1404

        //Not going to main menu!
        boolMovingToStart = false; // frmSuitShoot.cs:1407

    }

    /// <summary>One pass of GameLoop with PROGRAM_State MENU (frmSuitShoot.cs:1666-2076), in the 2009 order.</summary>
    public void Update(GameStep step)
    {
        var time = step.Time;
        int timeamount = time.Ms; // frmSuitShoot.cs:1678 (timeamount → Ms)

        Input(step.Input.Keys); // frmSuitShoot_KeyDown, in the previous pass's DoEvents (:2076)

        RunMainMenu(time); // frmSuitShoot.cs:1727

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

        Draw(step.Draw, timeamount); // frmSuitShoot.cs:2054
    }

    /// <summary>
    /// The PROGRAM_State MENU parts of frmSuitShoot_KeyDown (frmSuitShoot.cs:6237-6349). Left/Right/Space/A only set
    /// the game's key flags (:6244-6245, :6354-6355) and are ignored here.
    /// </summary>
    private void Input(KeyboardState keys)
    {
        //ON ANY KEY PRESS FROM HIGH SCORE WILL EXIT. Runs before the Enter switch, so the Enter that starts a game or
        // opens the table does not count as leaving.
        if (keys.AnyPressed) // frmSuitShoot.cs:6211 (any KeyDown)
        {
            if ((numCurrentMenu == menuHIGHSCORES) || (numCurrentMenu == menuGAME)) // frmSuitShoot.cs:6238
            {
                boolLeavingScreen = true; //Activates the leaving thing // frmSuitShoot.cs:6240
            }
        }

        if (keys.UpPressed) // frmSuitShoot.cs:6246 (THRUST, :6248, is the game's and comes from Left Ctrl, decision 2026-11-11)
        {
            numOptionSelected--; // frmSuitShoot.cs:6251
            if (numOptionSelected < 0) // frmSuitShoot.cs:6252
            {
                //Max to max menu option
                switch (numCurrentMenu) // frmSuitShoot.cs:6255
                {
                    case menuMAIN:
                        numOptionSelected = 2; // frmSuitShoot.cs:6258
                        break;
                    case menuHIGHSCORES:
                        numOptionSelected = 0; // frmSuitShoot.cs:6261
                        break;
                    case menuEXIT:
                        numOptionSelected = 0; // frmSuitShoot.cs:6264
                        break;
                    case menuGAME:
                        numOptionSelected = 0; // frmSuitShoot.cs:6267
                        break;
                }
            }
        }
        if (keys.DownPressed) // frmSuitShoot.cs:6273
        {
            numOptionSelected++; // frmSuitShoot.cs:6277

            //Max to max menu option
            switch (numCurrentMenu) // frmSuitShoot.cs:6280
            {
                case menuMAIN:
                    if (numOptionSelected > 2) numOptionSelected = 0; // frmSuitShoot.cs:6283
                    break;
                case menuHIGHSCORES:
                    if (numOptionSelected > 0) numOptionSelected = 0; // frmSuitShoot.cs:6286
                    break;
                case menuEXIT:
                    if (numOptionSelected > 0) numOptionSelected = 0; // frmSuitShoot.cs:6289
                    break;
                case menuGAME:
                    if (numOptionSelected > 0) numOptionSelected = 0; // frmSuitShoot.cs:6292
                    break;
            }
        }


        if (keys.EnterPressed) // frmSuitShoot.cs:6300
        {
            //Depends on the menu
            switch (numCurrentMenu) // frmSuitShoot.cs:6307
            {
                case menuMAIN:
                    switch (numOptionSelected) // frmSuitShoot.cs:6310
                    {
                        case 0: //START
                            boolMovingToStart = true; // frmSuitShoot.cs:6313
                            fadeDirection = OUT; // frmSuitShoot.cs:6314
                            fadeAlphaCount = 0; // frmSuitShoot.cs:6315
                            doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:6316
                            boolFadingToBlack = true; // frmSuitShoot.cs:6317
                            boolFadeComplete = false; // frmSuitShoot.cs:6318
                            break;
                        case 1: //HIGH SCORE
                            numCurrentMenu = menuHIGHSCORES; // frmSuitShoot.cs:6321
                            boolTransistionComplete = false; // frmSuitShoot.cs:6322
                            boolLeavingScreen = false; // frmSuitShoot.cs:6323
                            boolTableInComplete = false; // frmSuitShoot.cs:6324
                            boolMainMenuNeedsOptionsAnimation = false; //Reseting this :) // frmSuitShoot.cs:6325

                            //This is true when a transistion is finished
                            break;
                        case 2: //EXIT
                            //At the moment there is no extra **** when hit exit, just straight quit
                            app.Quit(); // frmSuitShoot.cs:6332-6334 (running = false; ALIVE = false; this.Dispose())
                            break;
                    }
                    break;

                // menuHIGHSCORES, menuEXIT, menuGAME: nothing (:6339-6347).
            }
        }
    }

    /// <summary>RunMainMenu (frmSuitShoot.cs:2256-2525), verbatim.</summary>
    private void RunMainMenu(StepTime time)
    {
        int timeamount = time.Ms; // frmSuitShoot.cs:1678 (timeamount → Ms)

        //CHECK AND SET UP THE HIGH SCORE TABLE!
        if (boolJustGotToMenu) // frmSuitShoot.cs:2259
        {
            boolJustGotToMenu = false; //dont want to do this every frame lol!! // frmSuitShoot.cs:2261

            // The three Console.WriteLine diagnostics (:2268, :2283, :2290) are dropped.
            //Check for the HighScore Table
            if (!Highscoretable.DoesTableExists(HighScoreFileName)) // frmSuitShoot.cs:2264
            {
                //Create Table
                Highscoretable.WriteNewBlankTable(HighScoreFileName, HighScoreTable.NumberOfHighScoresInTable); // frmSuitShoot.cs:2267
                Highscoretable.ReadHighScoreTableToArrays(HighScoreNames, HighScoreScores, ValidationCodes
                                                                , HighScoreTable.NumberOfHighScoresInTable, HighScoreFileName); // frmSuitShoot.cs:2269-2270
            }
            else
            {
                //Load table
                Highscoretable.ReadHighScoreTableToArrays(HighScoreNames, HighScoreScores, ValidationCodes
                                                                , HighScoreTable.NumberOfHighScoresInTable, HighScoreFileName); // frmSuitShoot.cs:2275-2276

                //Validate the table
                if (!Highscoretable.ValidateTable(HighScoreNames, HighScoreScores, ValidationCodes, HighScoreTable.NumberOfHighScoresInTable)) // frmSuitShoot.cs:2279
                {
                    //Re-write high score table if someones been a fiddling
                    Highscoretable.WriteNewBlankTable(HighScoreFileName, HighScoreTable.NumberOfHighScoresInTable); // frmSuitShoot.cs:2282
                    //Read this back in
                    Highscoretable.ReadHighScoreTableToArrays(HighScoreNames, HighScoreScores, ValidationCodes
                                                                , HighScoreTable.NumberOfHighScoresInTable, HighScoreFileName); // frmSuitShoot.cs:2285-2286
                }
            }
            //Now high table information is stored in the arrays (Names, Scores, Val codes etc)
        }



        //Stuff to do each frame

        //Get the dust all sorted
        effects.ProcessDustBitsForMenus(time); // frmSuitShoot.cs:2301
        // 2009's reorder loop (:3210-3217) wrote the shared boolTemp and left it true whenever it ran (numDustBits > 0),
        // which is what the menu-item judder loops below then see (as TitleScreen).
        if (effects.DustBits.Count > 0) boolTemp = true; // frmSuitShoot.cs:3212-3217

        // Port deviation (decision db94dbce, see Enter remarks): finish the title's border slide, the title's rule
        // (frmSuitShoot.cs:2798-2805), on whichever page is showing.
        if (menuBorderY > 0)
        {
            menuBorderY -= menuBorderSpeed; // frmSuitShoot.cs:2800

            if (menuBorderY <= 0) // frmSuitShoot.cs:2802
            {
                menuBorderY = 0; // frmSuitShoot.cs:2804
                boolBorderDone = true; // frmSuitShoot.cs:2805
            }
        }

        // The judder loops' condition reads maxMenuJudderMovement + intTemp (:2335, :2374, :2412), not
        // MenuJudderMovement + intTemp: a 2009 typo, kept.
        //Now we must do stuff depending on our Menu
        switch (numCurrentMenu) // frmSuitShoot.cs:2304
        {
            case menuMAIN:
                //Now make sure that we dont need to do the options comming in animation
                if (boolMainMenuNeedsOptionsAnimation) // frmSuitShoot.cs:2308
                {
                    //Bring in the options in white
                    switch (menuItemMoveComplete) // frmSuitShoot.cs:2311
                    {
                        case 0: //START
                            //None are finished
                            if (StartX < (GAMEWIDTH / 2)) // frmSuitShoot.cs:2315
                            {
                                //Move him in!
                                StartX += menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2318
                                if (StartX >= (GAMEWIDTH / 2)) // frmSuitShoot.cs:2319
                                {
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2321
                                    StartX = GAMEWIDTH / 2; // frmSuitShoot.cs:2322

                                    //Get ready for judder
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2325
                                }
                            }
                            else
                            {
                                menuItemShakeCount += timeamount; // frmSuitShoot.cs:2330

                                do
                                {
                                    intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep); // frmSuitShoot.cs:2334
                                    if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true; // frmSuitShoot.cs:2335
                                } while (!boolTemp); // frmSuitShoot.cs:2336
                                MenuJudderMovement += intTemp; // frmSuitShoot.cs:2337
                                StartX += intTemp; // frmSuitShoot.cs:2338

                                if (menuItemShakeCount > menuItemShakeTime) // frmSuitShoot.cs:2340
                                {
                                    //Finish shake
                                    StartX = GAMEWIDTH / 2; // frmSuitShoot.cs:2343
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2344
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2345
                                    menuItemMoveComplete = 1; // frmSuitShoot.cs:2346

                                }
                            }
                            break;

                        case 1: //HIGHSCORE
                            //None are finished
                            if (HighScoreX < (GAMEWIDTH / 2)) // frmSuitShoot.cs:2354
                            {
                                //Move him in!
                                HighScoreX += menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2357
                                if (HighScoreX >= (GAMEWIDTH / 2)) // frmSuitShoot.cs:2358
                                {
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2360
                                    HighScoreX = GAMEWIDTH / 2; // frmSuitShoot.cs:2361

                                    //Get ready for judder
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2364
                                }
                            }
                            else
                            {
                                menuItemShakeCount += timeamount; // frmSuitShoot.cs:2369

                                do
                                {
                                    intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep); // frmSuitShoot.cs:2373
                                    if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true; // frmSuitShoot.cs:2374
                                } while (!boolTemp); // frmSuitShoot.cs:2375
                                MenuJudderMovement += intTemp; // frmSuitShoot.cs:2376
                                HighScoreX += intTemp; // frmSuitShoot.cs:2377

                                if (menuItemShakeCount > menuItemShakeTime) // frmSuitShoot.cs:2379
                                {
                                    //Finish shake
                                    HighScoreX = GAMEWIDTH / 2; // frmSuitShoot.cs:2382
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2383
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2384
                                    menuItemMoveComplete = 2; // frmSuitShoot.cs:2385

                                }
                            }
                            break;
                        case 2: //EXIT
                            //None are finished
                            if (ExitX < (GAMEWIDTH / 2)) // frmSuitShoot.cs:2392
                            {
                                //Move him in!
                                ExitX += menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2395
                                if (ExitX >= (GAMEWIDTH / 2)) // frmSuitShoot.cs:2396
                                {
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2398
                                    ExitX = GAMEWIDTH / 2; // frmSuitShoot.cs:2399

                                    //Get ready for judder
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2402
                                }
                            }
                            else
                            {
                                menuItemShakeCount += timeamount; // frmSuitShoot.cs:2407

                                do
                                {
                                    intTemp = rnd.Next(2 * maxMenuJudderStep + 1) - (maxMenuJudderStep); // frmSuitShoot.cs:2411
                                    if (((maxMenuJudderMovement + intTemp) <= maxMenuJudderMovement) && ((maxMenuJudderMovement + intTemp) >= -maxMenuJudderMovement)) boolTemp = true; // frmSuitShoot.cs:2412
                                } while (!boolTemp); // frmSuitShoot.cs:2413
                                MenuJudderMovement += intTemp; // frmSuitShoot.cs:2414
                                ExitX += intTemp; // frmSuitShoot.cs:2415

                                if (menuItemShakeCount > menuItemShakeTime) // frmSuitShoot.cs:2417
                                {
                                    //Finish shake
                                    ExitX = GAMEWIDTH / 2; // frmSuitShoot.cs:2420
                                    MenuJudderMovement = 0; // frmSuitShoot.cs:2421
                                    menuItemShakeCount = 0; // frmSuitShoot.cs:2422
                                    menuItemMoveComplete = 3; // frmSuitShoot.cs:2423

                                }
                            }
                            break;

                        case 3:
                            boolMainMenuNeedsOptionsAnimation = false; // frmSuitShoot.cs:2430
                            break;
                    }
                }


                //Check for if we are moving on to the start
                if ((boolMovingToStart) && (boolFadeComplete)) // frmSuitShoot.cs:2437
                {
                    numCurrentMenu = menuGAME; // frmSuitShoot.cs:2439
                    //reuse transistion stuff
                    boolTransistionComplete = false; //just so we know if we are fading in the next scren (reused variable) // frmSuitShoot.cs:2441
                    boolJustGotToStartScreen = true; // frmSuitShoot.cs:2442
                }
                break;
            case menuGAME:

                if (boolJustGotToStartScreen) // frmSuitShoot.cs:2447
                {
                    boolJustGotToStartScreen = false; // frmSuitShoot.cs:2449
                    boolFadingToBlack = true; // frmSuitShoot.cs:2450
                    fadeDirection = IN; // frmSuitShoot.cs:2451
                    fadeAlphaCount = 0; // frmSuitShoot.cs:2452
                    doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:2453
                    boolFadeComplete = false; // frmSuitShoot.cs:2454
                    boolLeavingScreen = false; // frmSuitShoot.cs:2455
                }


                if ((fadeDirection == OUT) && (boolFadeComplete) && (boolLeavingScreen) && !_leaving) // frmSuitShoot.cs:2459
                {
                    _leaving = true;
                    //Stop Sound. 2009 cut hard (HP.Stop(), frmSuitShoot.cs:2466); the port fades happy out and stops it
                    // when the fade ends (decision 3bd9959d).
                    music?.FadeOutAndStop(SoundTable.Happy, SoundTable.MusicFadeOutMs); // frmSuitShoot.cs:2466
                    //Move onto the game. GAME_JustStarted = true; PROGRAM_State = PROGRAM_STATE.GAME (:2463-2464): the
                    // game screen starts itself on Enter. Deferred: this step still draws the menu.
                    changeTo(toGame()); // frmSuitShoot.cs:2463-2464
                }
                //The below must be checked after the above to stop a loop!
                if ((!boolJustGotToStartScreen) && (boolFadeComplete) && (boolLeavingScreen)) // frmSuitShoot.cs:2469
                {
                    //So once key has been pressed, but only after fade in complete, set up fade out
                    fadeDirection = OUT; // frmSuitShoot.cs:2472
                    fadeAlphaCount = 0; // frmSuitShoot.cs:2473
                    doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:2474
                    boolFadeComplete = false; // frmSuitShoot.cs:2475
                }


                break;
            case menuHIGHSCORES:
                if ((!boolTransistionComplete) && (!boolLeavingScreen)) // frmSuitShoot.cs:2481
                {
                    //Still removing the main menu letters
                    StartX -= menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2484
                    HighScoreX -= menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2485
                    ExitX -= menuItemMoveSpeed * timeamount; // frmSuitShoot.cs:2486

                    if ((StartX < -500) && (HighScoreX < -500) && (ExitX < -300)) // frmSuitShoot.cs:2488
                    {
                        boolTransistionComplete = true; // frmSuitShoot.cs:2490
                    }

                }

                if ((boolTransistionComplete) && (!boolTableInComplete)) // frmSuitShoot.cs:2495
                {
                    HighScoreTableX += HighScoreTableSpeed * timeamount; // frmSuitShoot.cs:2497
                    if (HighScoreTableX > GAMEWIDTH / 2) // frmSuitShoot.cs:2498
                    {
                        HighScoreTableX = GAMEWIDTH / 2; // frmSuitShoot.cs:2500
                        boolTableInComplete = true; // frmSuitShoot.cs:2501
                    }
                }

                if (boolLeavingScreen) // frmSuitShoot.cs:2505
                {
                    HighScoreTableX -= HighScoreTableSpeed * timeamount; // frmSuitShoot.cs:2507

                    if (HighScoreTableX < -500) // frmSuitShoot.cs:2509
                    {
                        numCurrentMenu = menuMAIN; //Back to main menu // frmSuitShoot.cs:2511
                        boolMainMenuNeedsOptionsAnimation = true; //This ensure when we go back our options come back in // frmSuitShoot.cs:2512
                        //Need to start with the top option on menu so set
                        menuItemMoveComplete = 0; // frmSuitShoot.cs:2514
                    }
                }

                break;
            case menuEXIT:
                break; // frmSuitShoot.cs:2519-2520
        }
    }

    /// <summary>AnimateAndDraw's MENU case (frmSuitShoot.cs:5039-5118) in its call order.</summary>
    internal void Draw(ISpriteDraw g, int timeamount)
    {
        //Draw in the stars/dust in background. DrawRectangle(Pens.WhiteSmoke, x, y, 1, 1) with a 1-px pen covers 2×2
        // pixels (DustBit.Size + 1), as the title's and the game's dust.
        if (boolDoingStars) // frmSuitShoot.cs:5043
        {
            var whiteSmoke = GameScreen.ToArgb(DustBit.Colour);
            for (int i = 0; i < effects.DustBits.Count; i++) // frmSuitShoot.cs:5045
            {
                var d = effects.DustBits[i]!;
                g.FillRectangle(whiteSmoke, (int)d.XPosition, (int)d.YPosition, DustBit.Size + 1, DustBit.Size + 1); // frmSuitShoot.cs:5047
            }
        }

        //Border (not for game instructions)
        if (numCurrentMenu != menuGAME) g.DrawImage(ShootSuitBorder, 0, menuBorderY, FullWidth, FullHeight); // frmSuitShoot.cs:5052

        switch (numCurrentMenu) // frmSuitShoot.cs:5054
        {
            case menuMAIN:

                //Title Words "SuitShoot"
                g.DrawImage(ShootSuit, 0, 0, FullWidth, FullHeight); // frmSuitShoot.cs:5059

                //If bring menu items in keep 0 selected
                if (boolMainMenuNeedsOptionsAnimation) numOptionSelected = 0; // frmSuitShoot.cs:5062

                //Draw the Menu Items
                if (numOptionSelected != 0) g.DrawImage(StartWhite, StartX - (StartWidth / 2), menuStartY, StartWidth, StartHeight); // frmSuitShoot.cs:5065
                if (numOptionSelected != 1) g.DrawImage(HighScoresWhite, HighScoreX - (HighScoresWidth / 2), menuHighScoreY, HighScoresWidth, HighScoresHeight); // frmSuitShoot.cs:5066
                if (numOptionSelected != 2) g.DrawImage(ExitWhite, ExitX - (ExitWidth / 2), menuExitY, ExitWidth, ExitHeight); // frmSuitShoot.cs:5067

                //Now over draw the one in red
                switch (numOptionSelected) // frmSuitShoot.cs:5070
                {
                    case 0:
                        g.DrawImage(StartRed, StartX - (StartWidth / 2), menuStartY, StartWidth, StartHeight); // frmSuitShoot.cs:5073
                        break;
                    case 1:
                        g.DrawImage(HighScoresRed, HighScoreX - (HighScoresWidth / 2), menuHighScoreY, HighScoresWidth, HighScoresHeight); // frmSuitShoot.cs:5076
                        break;
                    case 2:
                        g.DrawImage(ExitRed, ExitX - (ExitWidth / 2), menuExitY, ExitWidth, ExitHeight); // frmSuitShoot.cs:5079
                        break;
                }

                break;
            case menuGAME:
                g.DrawImage(tempInstructionScreen, 0, 0, FullWidth, FullHeight); // frmSuitShoot.cs:5085

                break;
            case menuHIGHSCORES:

                //Title Words "SuitShoot"
                g.DrawImage(ShootSuit, 0, 0, FullWidth, FullHeight); // frmSuitShoot.cs:5091

                if (!boolTransistionComplete) // frmSuitShoot.cs:5093
                {
                    //Draw the Menu Items
                    g.DrawImage(StartWhite, StartX - (StartWidth / 2), menuStartY, StartWidth, StartHeight); // frmSuitShoot.cs:5096
                    g.DrawImage(HighScoresRed, HighScoreX - (HighScoresWidth / 2), menuHighScoreY, HighScoresWidth, HighScoresHeight); // frmSuitShoot.cs:5097
                    g.DrawImage(ExitWhite, ExitX - (ExitWidth / 2), menuExitY, ExitWidth, ExitHeight); // frmSuitShoot.cs:5098
                }
                else
                {
                    //Draw table
                    DrawHighScoreTable(g, timeamount, false, false); // frmSuitShoot.cs:5103
                }

                break;
            case menuEXIT:
                break; // frmSuitShoot.cs:5107-5108
        }


        //Draw in the fade to black
        if (boolFadingToBlack) // frmSuitShoot.cs:5113
        {
            g.FillRectangle(Argb.FromArgb(fadeAlphaCount, 0, 0, 0), 0, 0, GAMEWIDTH, GAMEHEIGHT + BOTTOMBARHEIGHT); // frmSuitShoot.cs:5115-5116
        }
    }

    /// <summary>
    /// DrawHighScoreTable (frmSuitShoot.cs:6075-6195) for the paths the menu reaches (endgame = false,
    /// havescore = false). The endgame shade (:6077-6081) and the highlighted new score (:6130-6154, :6170-6181, which
    /// need highscorePosition) are drawn by <see cref="GameScreen"/>'s copy (game over and name entry), not here.
    /// </summary>
    private void DrawHighScoreTable(ISpriteDraw g, int timeamount, bool endgame, bool havescore)
    {
        _ = endgame; // GameScreen.DrawHighScoreTable (:6077-6081, :6130-6154)
        _ = havescore; // GameScreen.DrawHighScoreTable (:6170-6181)

        int left = HighScoreTableX - (HighScoreFrameWidth / 2); // (HighScoreTableX - (bmpHighScoreFrame.Width / 2)), :6090
        int top = hsYAdjust + HighScoreTableY - (HighScoreFrameHeight / 2); // hsYAdjust + HighScoreTableY - (bmpHighScoreFrame.Height / 2), :6090

        //Draw the high score table on the screen (the Width - 3 is 2009's)
        g.DrawImage(HighScoreFrame, HighScoreTableX - (HighScoreFrameWidth / 2)
            , HighScoreTableY - (HighScoreFrameHeight / 2), HighScoreFrameWidth - 3, HighScoreFrameHeight); // frmSuitShoot.cs:6083-6084

        //Write the High scores to the table

        //Rank
        g.DrawString(GameFont.HighScoreTable, "#", Cyan, left + hsRankx, top + (2 * hsLineSpacing)); // frmSuitShoot.cs:6089-6090
        //Name
        g.DrawString(GameFont.HighScoreTable, "Name", Cyan, left + hsNamex, top + (2 * hsLineSpacing)); // frmSuitShoot.cs:6092-6093
        //Score
        g.DrawString(GameFont.HighScoreTable, "Score", Cyan, left + hsScorex, top + (2 * hsLineSpacing)); // frmSuitShoot.cs:6095-6096
        //A Line
        g.DrawString(GameFont.HighScoreTable, "------------------------------------", Cyan, left + hsRankx, top + ((int)(2.5 * hsLineSpacing))); // frmSuitShoot.cs:6098-6099



        //Top Score gets funky colours
        if (TopScoreColourDirection == 1) // frmSuitShoot.cs:6104
        {
            TopScoreColourCount += timeamount * TopScoreColourRate; // frmSuitShoot.cs:6106
            if (TopScoreColourCount > 255.0) // frmSuitShoot.cs:6107
            {
                TopScoreColourCount = 255.0; // frmSuitShoot.cs:6109
                TopScoreColourDirection = -1; // frmSuitShoot.cs:6110
            }
        }
        else
        {
            TopScoreColourCount -= timeamount * TopScoreColourRate; // frmSuitShoot.cs:6115
            if (TopScoreColourCount < 0.0) // frmSuitShoot.cs:6116
            {
                TopScoreColourCount = 0.0; // frmSuitShoot.cs:6118
                TopScoreColourDirection = +1; // frmSuitShoot.cs:6119
            }
        }

        myTopScoreBrush = Argb.FromArgb(255, (int)TopScoreColourCount, (int)(255.0 - TopScoreColourCount), 0); // frmSuitShoot.cs:6123

        //Now write the scores to screen. ToString("#,###") in the invariant culture: the same comma grouping as 2009's
        // en-GB, and 0 formats as "" as it did.
        for (int i = 0; i < HighScoreTable.NumberOfHighScoresInTable; i++) // frmSuitShoot.cs:6126
        {
            // Row 0 in the ramp (:6157-6164, the !endgame branch); rows 1..9 in DarkCyan (:6184-6191, !havescore).
            var brush = i == 0 ? myTopScoreBrush : DarkCyan; // frmSuitShoot.cs:6128
            int y = top + ((3 + i) * hsLineSpacing);
            g.DrawString(GameFont.HighScoreTable, (i + 1).ToString(CultureInfo.InvariantCulture), brush, left + hsRankx, y); // frmSuitShoot.cs:6157-6158, :6184-6185
            //Name
            g.DrawString(GameFont.HighScoreTable, HighScoreNames[i], brush, left + hsNamex, y); // frmSuitShoot.cs:6160-6161, :6187-6188
            //Score
            g.DrawString(GameFont.HighScoreTable, HighScoreScores[i].ToString("#,###", CultureInfo.InvariantCulture), brush, left + hsScorex, y); // frmSuitShoot.cs:6163-6164, :6190-6191
        }
    }
}
