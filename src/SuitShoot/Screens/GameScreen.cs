using System.Globalization;
using System.Numerics;
using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Game;
using SuitShoot.Graphics;
using SuitShoot.Tools;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Screens;

/// <summary>
/// The game in play: the GAME branch of GameLoop (frmSuitShoot.cs:1731-2058) over <see cref="GameModel"/> and
/// <see cref="EffectsModel"/>, and the GAME branch of AnimateAndDraw (frmSuitShoot.cs:5122-6056) recorded onto the
/// step's <see cref="ISpriteDraw"/> in the 2009 call order. Pure: no yak2d types; input arrives as the latched
/// <see cref="StepInputState"/>.
/// </summary>
/// <remarks>
/// <para>Time mapping (Q1): <c>frameTIME</c> → <see cref="StepTime.Seconds"/>; <c>timeamount</c> and
/// <c>frameTimer.ElapsedMilliseconds − frameFPSlasttime</c> → <see cref="StepTime.Ms"/>.</para>
/// <para>Game over (frmSuitShoot.cs:1781-1910, draw :5972-6049, DrawHighScoreTable :6075-6195): the pause after death,
/// the table check (the table is read from <c>HighScoreFileName</c> as the menu reads it, :2264-2287), the Grating
/// opening, name entry (KeyPress :6637-6653, KeyUp :6379-6402), the insert and write (:1873-1876), the table with the
/// new row, then Enter to retry or Esc/Q to quit (:6215-6234), the fade, and a new game or the title (:1681-1713)
/// through the <c>changeTo</c> seam.</para>
/// <para>Debug keys (KeyPress :6604-6759, decision O1): every one acts only with SUITSHOOT_DEBUG=1 and reads the step's
/// typed characters (<see cref="KeyboardState.Typed"/>); i and n before the name-entry test, the TEST KEYS
/// (:6658-6756) only outside name entry. Without the flag p only pauses.</para>
/// </remarks>
public sealed class GameScreen : IScreen<GameStep>
{
    // GDI+ named brushes used by the GAME draw. The values are the standard KnownColor values; they are not written in
    // the 2009 files.
    private static readonly Argb Green = Argb.FromArgb(0, 128, 0); // Brushes.Green
    private static readonly Argb DarkRed = Argb.FromArgb(139, 0, 0); // Brushes.DarkRed
    private static readonly Argb Red = Argb.FromArgb(255, 0, 0); // Brushes.Red
    private static readonly Argb Black = Argb.FromArgb(0, 0, 0); // Brushes.Black
    private static readonly Argb Cyan = Argb.FromArgb(0, 255, 255); // Brushes.Cyan (:5992, :6089)
    private static readonly Argb Yellow = Argb.FromArgb(255, 255, 0); // Brushes.Yellow (:5995)
    private static readonly Argb Orange = Argb.FromArgb(255, 165, 0); // Brushes.Orange (:6037)
    private static readonly Argb DarkGray = Argb.FromArgb(169, 169, 169); // Pens.DarkGray (:6007)
    private static readonly Argb DarkCyan = Argb.FromArgb(0, 139, 139); // Brushes.DarkCyan (:6145)

    // bmpGrating (frmSuitShoot.cs:1037), images/Grating.png 180×100 (assets/manifest.json; white keyed, :1127).
    private const string Grating = "Grating";
    private const int GratingWidth = 180;
    private const int GratingHeight = 100;
    // bmpHighScoreFrame (frmSuitShoot.cs:1036), images/HighScoreFrame.png 239×321 (assets/manifest.json).
    private const string HighScoreFrame = "HighScoreFrame";
    private const int HighScoreFrameWidth = 239;
    private const int HighScoreFrameHeight = 321;

    // bmpStars = StarsMine3 (frmSuitShoot.cs:1020-1021); bmpStars.Height is the png's 1200 (assets/manifest.json).
    private const string Stars = "StarsMine3";
    private const int StarsHeight = 1200;

    private const string BulletsStrip = "Bullets_3x7x7"; // frame = BLUE 0 / RED 1 / YELLOW 2 (manifest resources)
    private const string SuitsStrip = "Suits_4x19x22"; // frame = suitTYPE: SPADES 0, HEARTS 1, CLUBS 2, DIAMONDS 3
    private const string SuitExplosionStrip = "SuitExplosion_10x30x30"; // bmpExplosion1..10 = frames 0..9
    private const string ShipStrip = "ShipNewSmallest_2x41x45"; // bmpShip = frame 0, bmpShipHit = frame 1
    private const string ShipExplosionStrip = "ShipExplosion_10x100x100"; // bmpShipExplosion1..10 = frames 0..9

    // bmpBulletRed/Blue are 7×7 (int halves 3), bmpExplosion1 30×30 (15), bmpShipExplosion1 100×100 (50).
    private const int BulletSize = 7;
    private const int SuitExplosionSize = 30;

    private readonly GameModel game;
    private readonly EffectsModel effects;
    private readonly IReadOnlyDictionary<string, BitmapFont> fonts;
    private readonly MusicPlayer? music;
    private readonly DebugSettings debug;
    private readonly Func<IScreen<GameStep>> toTitle;
    private readonly Func<IScreen<GameStep>> toGame;
    private readonly Action<IScreen<GameStep>> changeTo;

    // Set once this screen has asked for the next one (retry or the title); 2009 left the game state at once, here the
    // asking step still runs, and later steps (without a manager) must not ask again.
    private bool _leaving;

    // High score table (frmSuitShoot.cs:40-46)
    private readonly string HighScoreFileName; // frmSuitShoot.cs:40
    private readonly HighScoreTable Highscoretable = new HighScoreTable(); // frmSuitShoot.cs:42
    private readonly string[] HighScoreNames = new string[HighScoreTable.NumberOfHighScoresInTable]; // frmSuitShoot.cs:44
    private readonly int[] HighScoreScores = new int[HighScoreTable.NumberOfHighScoresInTable]; // frmSuitShoot.cs:45
    private readonly int[] ValidationCodes = new int[HighScoreTable.NumberOfHighScoresInTable]; // frmSuitShoot.cs:46

    private bool GAME_End = false; //end of after game, to title screen // frmSuitShoot.cs:517

    // High score table draw (frmSuitShoot.cs:807-822)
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

    //End Game Screen Variables
    private bool boolHaveHighScore = false; // frmSuitShoot.cs:828
    private int highscorePosition = 0; // frmSuitShoot.cs:829
    private bool boolAtEnd = false; // frmSuitShoot.cs:832
    private bool boolJustReachedPoint = false; // frmSuitShoot.cs:834
    private bool boolNameComplete = false; // frmSuitShoot.cs:835
    private string highscoreNAME = ""; // frmSuitShoot.cs:837
    private const int maxNumberCharactersInName = 9; // frmSuitShoot.cs:838
    private bool boolLastPressWorked = false; // frmSuitShoot.cs:841
    private bool boolFinishedGratingOpenAnitmation = false; // frmSuitShoot.cs:848
    private double countGratingOpen = 0.0; // frmSuitShoot.cs:849
    private const double gratingOpenSpeed = 0.005; // frmSuitShoot.cs:850
    private const int gratingX = GAMEWIDTH / 2; // frmSuitShoot.cs:852
    private const int gratingY = GAMEHEIGHT / 2; // frmSuitShoot.cs:853

    //End game stuff
    private int countTimeUntilExit = 0; // frmSuitShoot.cs:856
    private const int totalTImeUntilExit = 30000; // frmSuitShoot.cs:857
    private int secondsLeftUntilExit = 0; // frmSuitShoot.cs:858
    private bool boolretry = false; // frmSuitShoot.cs:859

    //Retry Text
    private double textRetryFlashCount = 0; // frmSuitShoot.cs:862
    private const double textRetryFlashSpeed = 0.004; // frmSuitShoot.cs:863
    private bool textRetryDisplay = false; // frmSuitShoot.cs:864

    //Controlling Fade
    private bool boolJustHitGameFinalEnd = false; // frmSuitShoot.cs:867
    private bool boolEntryMade = false; //Ensures cant reelect retry or quit when chosen and fading // frmSuitShoot.cs:868

    //Pause after death
    private bool boolPausingAfterDeath = false; // frmSuitShoot.cs:871
    private int countWaitAfterDeath = 0; // frmSuitShoot.cs:872
    internal const int timeToWaitAfterDeath = 3000; // frmSuitShoot.cs:873

    // This step's buttons and mouse, kept for the draw's THRUST (frmSuitShoot.cs:5457).
    private InputState _input;
    // The previous step's mouse position (null before the first step), for MouseMove (frmSuitShoot.cs:6761).
    private Vector2? _lastMouse;

    private bool GAME_JustStarted = true; // frmSuitShoot.cs:707 (set by the menu when a game starts, :1703)

    // Debug-key state (KeyPress, frmSuitShoot.cs:6625-6635, :6756).
    private bool boolAA = false; // frmSuitShoot.cs:35 (the port has no AA setting; only the n toggle is kept)
    private bool boolMoveLevel = false; // frmSuitShoot.cs:711 ("Temporay"; set at :6756, never read in 2009)

    // Fade (frmSuitShoot.cs:139-147, :523)
    private bool boolFadingToBlack = false; // frmSuitShoot.cs:139
    private bool boolFadeComplete = false; // frmSuitShoot.cs:140
    private int fadeDirection = IN; // frmSuitShoot.cs:143
    private double doublefadeAlphaCount; // frmSuitShoot.cs:146
    private int fadeAlphaCount = 0; // frmSuitShoot.cs:147
    private bool boolInitialFadeInComplete = false; // frmSuitShoot.cs:523

    // Pause text (frmSuitShoot.cs:877-880)
    private double textPauseFlashCount = 0; // frmSuitShoot.cs:877
    private const double textPauseFlashSpeed = 0.006; // frmSuitShoot.cs:878
    private bool textPauseDisplay = false; // frmSuitShoot.cs:880

    // Scrolling background (frmSuitShoot.cs:882-884). Internal: draw tests place the scroll.
    internal double dstarBackGroundPos = 0.0; // frmSuitShoot.cs:882
    private const double dstarBackGroundSpeed = 0.00015; // frmSuitShoot.cs:883
    private int istarBackGroundPos = 0; // frmSuitShoot.cs:884

    // GAMEOVER text fade (frmSuitShoot.cs:891-893)
    private const double gameoverFadeSpeed = 0.22; // frmSuitShoot.cs:891
    private double countgameoverFade = 0; // frmSuitShoot.cs:892
    private int goFadeDirection = +1; // frmSuitShoot.cs:893

    // Colour pulses (frmSuitShoot.cs:667-695; the speeds are GameConstants)
    private int PowerGunColorComponent = 0; // frmSuitShoot.cs:667
    private double doublePowerGunColorComponent = 0.0; // frmSuitShoot.cs:668
    private int PowerGunColorDirection = 1; // frmSuitShoot.cs:670
    private int WeaponPulseColourComponent = 0; // frmSuitShoot.cs:680
    private double doubleWeaponPulseColourComponent = 0.0; // frmSuitShoot.cs:681
    private int WeaponPulseColorDirection = 1; // frmSuitShoot.cs:683
    private int EnginePulseCount = 0; // frmSuitShoot.cs:687
    private double doubleEnginePulseCount = 0; // frmSuitShoot.cs:688
    private int EnginePulseColorDirection = 1; // frmSuitShoot.cs:690
    private double WeaponMarkFlashCount = 0; // frmSuitShoot.cs:693
    private bool WeaponMarkOn = false; // frmSuitShoot.cs:694

    // Shield (frmSuitShoot.cs:900-929)
    private const int ShieldSize = 60; // frmSuitShoot.cs:900
    private double shieldAlphaFactor = 1.0; // frmSuitShoot.cs:916
    private double shieldRed = 0.0; // frmSuitShoot.cs:918
    private double shieldGreen = 0.0; // frmSuitShoot.cs:919
    private double shieldAlphaSpeed; // frmSuitShoot.cs:920
    private const double shieldAlphaDefaultSpeed = 1.0; // frmSuitShoot.cs:921
    private double shieldAlphaDir = +1; // frmSuitShoot.cs:922
    private const double shieldminAlpha = 0.5; // frmSuitShoot.cs:923
    private double shieldangle = 0.0; // frmSuitShoot.cs:925
    private const double shieldanglespeed = 200.0; // frmSuitShoot.cs:926
    private const double shieldangleextraspeed = 800.0; // frmSuitShoot.cs:927
    private const double maxshielddistance = 6.0; // frmSuitShoot.cs:928
    private double shielddistance = 0.0; // frmSuitShoot.cs:929

    // Gauges (frmSuitShoot.cs:605-646, set at :1173-1175)
    private static readonly Gauge Gun = new(10, GAMEHEIGHT + 14, 46, 39); // frmSuitShoot.cs:1173
    private static readonly Gauge Health = new(GAMEWIDTH - 37, GAMEHEIGHT + 10, 30, 45); // frmSuitShoot.cs:1174
    private static readonly Gauge Shield = new(GAMEWIDTH - 44, GAMEHEIGHT + 28, 13, 30); // frmSuitShoot.cs:1175

    // FPS counter (frmSuitShoot.cs:370-373); only kept under SUITSHOOT_DEBUG=1.
    private int frameFPSmillisecondssum = 0; // frmSuitShoot.cs:370
    private int frameFPScount = 0; // frmSuitShoot.cs:371
    private double FPS = 0; // frmSuitShoot.cs:373

    /// <param name="game">A fresh game (ResetGameVariables and stage 0, frmSuitShoot.cs:1740-1742).</param>
    /// <param name="effects">That game's effects and messages.</param>
    /// <param name="fonts">The baked fonts (<see cref="GameFonts.Load"/>), for measuring text.</param>
    /// <param name="music">The music player; null runs without music.</param>
    /// <param name="debug">SUITSHOOT_DEBUG: on, the 2009 FPS counter is drawn (frmSuitShoot.cs:5879).</param>
    /// <param name="toTitle">Gives the title screen to go back to on quit (frmSuitShoot.cs:1706-1710).</param>
    /// <param name="toGame">Gives the new game screen for a retry (frmSuitShoot.cs:1700-1705).</param>
    /// <param name="changeTo">The seam to <see cref="ScreenManager{TStep}.ChangeTo"/>.</param>
    /// <param name="highScoreFileName">The table file; null is <see cref="HighScoreTable.DefaultFileName"/>
    /// (frmSuitShoot.cs:40).</param>
    public GameScreen(
        GameModel game,
        EffectsModel effects,
        IReadOnlyDictionary<string, BitmapFont> fonts,
        MusicPlayer? music,
        DebugSettings debug,
        Func<IScreen<GameStep>> toTitle,
        Func<IScreen<GameStep>> toGame,
        Action<IScreen<GameStep>> changeTo,
        string? highScoreFileName = null)
    {
        this.game = game;
        this.effects = effects;
        this.fonts = fonts;
        this.music = music;
        this.debug = debug;
        this.toTitle = toTitle;
        this.toGame = toGame;
        this.changeTo = changeTo;
        HighScoreFileName = highScoreFileName ?? HighScoreTable.DefaultFileName; // frmSuitShoot.cs:40
        for (int i = 0; i < HighScoreNames.Length; i++) HighScoreNames[i] = ""; // filled when the game ends (:1807)
    }

    public string Name => "Game";

    public GameModel Game => game;

    public EffectsModel Effects => effects;

    internal string HighscoreNAME => highscoreNAME;

    internal bool BoolLastPressWorked => boolLastPressWorked;

    internal bool BoolNameComplete => boolNameComplete;

    internal bool BoolHaveHighScore => boolHaveHighScore;

    internal bool BoolAtEnd => boolAtEnd;

    internal int HighscorePosition => highscorePosition;

    internal bool BoolFinishedGratingOpenAnitmation => boolFinishedGratingOpenAnitmation;

    internal bool Boolretry => boolretry;

    internal bool BoolPausingAfterDeath => boolPausingAfterDeath;

    internal bool BoolFadingToBlack => boolFadingToBlack;

    internal bool BoolFadeComplete => boolFadeComplete;

    internal int FadeDirection => fadeDirection;

    /// <summary>boolAA (frmSuitShoot.cs:35), toggled by debug key n (:6625-6635); nothing reads it.</summary>
    internal bool BoolAA => boolAA;

    /// <summary>boolMoveLevel (frmSuitShoot.cs:711), set by debug key p (:6756); 2009 never read it.</summary>
    internal bool BoolMoveLevel => boolMoveLevel;

    internal string HighScoreFile => HighScoreFileName;

    internal bool BoolTableInComplete => boolTableInComplete;

    internal IReadOnlyList<string> HighScoreNamesList => HighScoreNames;

    internal IReadOnlyList<int> HighScoreScoresList => HighScoreScores;

    /// <summary>shielddistance (frmSuitShoot.cs:5563): the 2009 ring offset, kept for the citation (see the shield draw).</summary>
    internal double ShieldDistance => shielddistance;

    public void Enter()
    {
    }

    public void Exit()
    {
    }

    /// <summary>
    /// A step's latched input as the 2009 button booleans: arrows, Space and A (frmSuitShoot.cs:6244-6245,
    /// :6354-6355); THRUST from Left Ctrl, not Up (2009's Up, :6246-6248; decision 2026-11-11); the left button fires and the right thrusts while held (:6784-6787); a MouseMove (:6761-6763)
    /// is a change of the over-window position since the last step (<paramref name="previousMouse"/>, null before the
    /// first step).
    /// </summary>
    public static InputState ToInputState(StepInputState s, Vector2? previousMouse) => new(
        Left: s.Keys.Left,
        Right: s.Keys.Right,
        Thrust: s.Keys.Thrust,
        Fire: s.Keys.Space,
        SuperGun: s.Keys.A,
        MouseLeft: s.LeftHeld || s.LeftPressed,
        MouseRight: s.RightHeld || s.RightPressed,
        MouseMoved: s.MouseOverWindow && previousMouse is { } p && s.MousePosition != p,
        MouseX: RightEdgeToWall(s.MousePosition.X));

    /// <summary>
    /// Deviation (decision 2026-11-11, README "Porting notes"): the letterbox maps window pixel columns to game x
    /// (px − X)·300/W, so the viewport's last column maps to 300 − 300/W, in [299, 300) for every W ≥ 300 (the smallest
    /// window is 1×), and x 300 itself is never over the game. That last column is the right wall
    /// (<see cref="PlayerXMaximum"/>), so the mouse moves the ship's centre as far as the keys can. The left column
    /// already maps to 0 exactly. Other x pass through unchanged.
    /// </summary>
    internal static double RightEdgeToWall(double x) => x >= GAMEWIDTH - 1 ? PlayerXMaximum : x;

    /// <summary>One pass of GameLoop's GAME branch (frmSuitShoot.cs:1731-2069), in the 2009 order.</summary>
    public void Update(GameStep step)
    {
        var time = step.Time;
        int timeamount = time.Ms; // frmSuitShoot.cs:1678 (timeamount → Ms)
        const double frameTIME = StepTime.Seconds; // frmSuitShoot.cs:1677 (frameTIME → Seconds)

        _input = ToInputState(step.Input, _lastMouse);
        _lastMouse = step.Input.MousePosition;

        // The KeyDown / KeyPress / KeyUp handlers ran in the previous pass's DoEvents (:2076), so before this pass.
        GameOverKeys(step.Input.Keys);

        //Check for end of Game (will reset title variables here aswell!!)
        if (GAME_End) // frmSuitShoot.cs:1681
        {
            if (boolJustHitGameFinalEnd) // frmSuitShoot.cs:1683
            {
                //Set up fade
                fadeAlphaCount = 0; // frmSuitShoot.cs:1686
                doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:1687
                fadeDirection = OUT; // frmSuitShoot.cs:1688
                boolFadeComplete = false; // frmSuitShoot.cs:1689
                boolFadingToBlack = true; // frmSuitShoot.cs:1690

                boolJustHitGameFinalEnd = false; // frmSuitShoot.cs:1692

            }
            //Fade out then do this ****

            if (boolFadeComplete && !_leaving) // frmSuitShoot.cs:1697
            {
                _leaving = true;
                // Retry: ResetGameVariables and GAME_JustStarted (:1702-1703) are the new screen's fresh GameModel and
                // its first Update; the title: ResetTitleScreenVariables (:1708) is TitleScreen.Enter. Deferred: this
                // step still draws the game.
                changeTo(boolretry ? toGame() : toTitle()); // frmSuitShoot.cs:1700-1710
                GAME_End = false; // frmSuitShoot.cs:1711
            }
        }

        if (GAME_JustStarted) // frmSuitShoot.cs:1733
        {
            //Start Song
            // GP.PlayLooping() (frmSuitShoot.cs:1736), faded in from 0 to git's levelled-down target (decision 3bd9959d).
            music?.FadeInLooping(SoundTable.Git, SoundTable.GitTargetVolume, SoundTable.MusicFadeInMs); // frmSuitShoot.cs:1736

            GAME_JustStarted = false; // frmSuitShoot.cs:1738
            // Stage 0 properties (:1740) and ResetGameVariables (:1742) are the freshly built GameModel; the clock
            // reset (:1744-1747) has no equivalent under the fixed step.

            //Start the first fade in
            boolFadeComplete = false; // frmSuitShoot.cs:1750
            boolFadingToBlack = true; // frmSuitShoot.cs:1751
            fadeDirection = IN; // frmSuitShoot.cs:1752
            fadeAlphaCount = 0; // frmSuitShoot.cs:1753
            doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:1754
            boolInitialFadeInComplete = false; // frmSuitShoot.cs:1755
        }

        //Just ensure all is reset after the first fade
        if ((!boolInitialFadeInComplete) && (boolFadeComplete)) // frmSuitShoot.cs:1760
        {
            boolFadingToBlack = false; // frmSuitShoot.cs:1762
            boolInitialFadeInComplete = true; // frmSuitShoot.cs:1763
            //Give first level message
            effects.AddStageMessages(game.Spawn.GAME_CurrentStageProperties.stageDescription,
                game.Spawn.GAME_CurrentStageProperties.stageMessage); // frmSuitShoot.cs:1766-1776
        }

        //What to do if on the game over screen
        if (game.GAME_Over) // frmSuitShoot.cs:1781
        {
            if (game.boolJustGameOver) // frmSuitShoot.cs:1783
            {
                //This is used jsut to give a pause between the player dying and the end of the game
                countWaitAfterDeath = 0; //reset timer // frmSuitShoot.cs:1786
                //Have just reached game over point
                game.boolJustGameOver = false; // frmSuitShoot.cs:1788
                boolPausingAfterDeath = true; // frmSuitShoot.cs:1789
            }

            if (boolPausingAfterDeath) // frmSuitShoot.cs:1792
            {
                countWaitAfterDeath += timeamount; // frmSuitShoot.cs:1794
                if (countWaitAfterDeath > timeToWaitAfterDeath) // frmSuitShoot.cs:1795
                {
                    //Reset Variables
                    boolJustReachedPoint = false; // frmSuitShoot.cs:1798
                    boolNameComplete = false; // frmSuitShoot.cs:1799

                    // PlayerALIVE = false; //Destroy the ship! (:1801): PlayerModel already did it (:2140, :3073).

                    boolPausingAfterDeath = false; // frmSuitShoot.cs:1803

                    // 2009 read the table into the form's arrays in the menu (:2264-2287) and the game used them here;
                    // this screen holds its own arrays, so it reads the table here with the menu's block.
                    LoadHighScoreTable(); // frmSuitShoot.cs:2264-2287

                    //Check position and table etc
                    highscorePosition = Highscoretable.CalculatePositionInTable(game.PlayerScore, HighScoreScores, HighScoreTable.NumberOfHighScoresInTable); // frmSuitShoot.cs:1807
                    if (highscorePosition < HighScoreTable.NumberOfHighScoresInTable) // frmSuitShoot.cs:1808
                    {
                        boolHaveHighScore = true; // frmSuitShoot.cs:1810
                    }
                    else
                    {
                        boolHaveHighScore = false; // frmSuitShoot.cs:1814
                    }

                    if (!boolHaveHighScore) // frmSuitShoot.cs:1817
                    {
                        boolAtEnd = true; // frmSuitShoot.cs:1819
                        countGratingOpen = 0.0; // frmSuitShoot.cs:1820
                        boolFinishedGratingOpenAnitmation = false; // frmSuitShoot.cs:1821
                    }

                    boolJustReachedPoint = true; //Will set the next stage in motion // frmSuitShoot.cs:1824
                }
            }

            if ((boolHaveHighScore) && (!boolAtEnd)) // frmSuitShoot.cs:1828
            {
                //Enter in name (Done from key press form events)
                if (boolNameComplete) // frmSuitShoot.cs:1831
                {
                    boolFinishedGratingOpenAnitmation = false; // frmSuitShoot.cs:1833

                    //Let's close the grating
                    countGratingOpen -= gratingOpenSpeed * timeamount; // frmSuitShoot.cs:1836
                    if (countGratingOpen < 0.0) // frmSuitShoot.cs:1837
                    {
                        countGratingOpen = 0.0; // frmSuitShoot.cs:1839
                        boolAtEnd = true; // frmSuitShoot.cs:1840
                        boolJustReachedPoint = true; // frmSuitShoot.cs:1841

                    }

                }

                //Open Grating
                if ((!boolFinishedGratingOpenAnitmation) && (!boolNameComplete)) // frmSuitShoot.cs:1848
                {
                    countGratingOpen += gratingOpenSpeed * timeamount; // frmSuitShoot.cs:1850
                    if (countGratingOpen > 1.0) // frmSuitShoot.cs:1851
                    {
                        boolFinishedGratingOpenAnitmation = true; // frmSuitShoot.cs:1853
                        countGratingOpen = 1.0; // frmSuitShoot.cs:1854
                    }
                }
            }

            if (boolAtEnd) // frmSuitShoot.cs:1859
            {
                if (boolJustReachedPoint) // frmSuitShoot.cs:1861
                {
                    boolJustReachedPoint = false; // frmSuitShoot.cs:1863

                    //End of Game count down reset
                    countTimeUntilExit = 0; // frmSuitShoot.cs:1866


                    if (boolHaveHighScore) // frmSuitShoot.cs:1869
                    {
                        //Write High Score to file

                        Highscoretable.AddScoreAndReSortArray(HighScoreTable.NumberOfHighScoresInTable, HighScoreScores
                                                    , HighScoreNames, ValidationCodes, game.PlayerScore, highscoreNAME, highscorePosition); // frmSuitShoot.cs:1873-1874
                        //Write the table
                        Highscoretable.WriteToTable(HighScoreFileName, HighScoreTable.NumberOfHighScoresInTable, HighScoreNames, HighScoreScores); // frmSuitShoot.cs:1876
                    }

                    //Reset HighScoreTabelPosition
                    HighScoreTableX = -500; // frmSuitShoot.cs:1882
                    HighScoreTableY = (GAMEHEIGHT / 2) + 30; // frmSuitShoot.cs:1883
                }

                //Update countdown time
                countTimeUntilExit += timeamount; // frmSuitShoot.cs:1887
                secondsLeftUntilExit = (totalTImeUntilExit - countTimeUntilExit) / 1000; // frmSuitShoot.cs:1888

                HighScoreTableX += HighScoreTableSpeed * timeamount; // frmSuitShoot.cs:1890
                if (HighScoreTableX > GAMEWIDTH / 2) // frmSuitShoot.cs:1891
                {
                    HighScoreTableX = GAMEWIDTH / 2; // frmSuitShoot.cs:1893
                    boolTableInComplete = true; // frmSuitShoot.cs:1894
                }

                //If time runs out we simply restart the whole program
                //Do final countdown
                if ((secondsLeftUntilExit < 0) && (!boolFadingToBlack)) // frmSuitShoot.cs:1899
                {
                    boolJustHitGameFinalEnd = true; // frmSuitShoot.cs:1901
                    GAME_End = true; // frmSuitShoot.cs:1902
                    boolretry = false; // frmSuitShoot.cs:1903
                }

                //To ensure no negative count on screen
                if (secondsLeftUntilExit < 0) secondsLeftUntilExit = 0; // frmSuitShoot.cs:1907

            }
        }

        // The p KeyPress (frmSuitShoot.cs:6604-6615) ran in the DoEvents before this pass: the pause toggle, whatever
        // SUITSHOOT_DEBUG says. The same key's boolMoveLevel (:6756) is set in KeyPress, only with the flag (O1).
        if (step.Input.Keys.PausePressed && !game.GAME_Over && !boolFadingToBlack) // frmSuitShoot.cs:6608-6612
        {
            game.GAME_Paused = !game.GAME_Paused; // frmSuitShoot.cs:6613-6614
        }

        //THE STUFF THAT CANNOT BE DONE PAUSED!
        if (!game.GAME_Paused) // frmSuitShoot.cs:1913
        {
            if (!game.Player.PlayerALIVE) // frmSuitShoot.cs:1917
            {
                PowerGunColorComponent = 0; // frmSuitShoot.cs:1920
            }
            else
            {
                // The super-gun timer (:1926-1949) is PlayerModel's and the message EffectsModel's.

                //Update PowerGun Colour Pulse Timer
                doublePowerGunColorComponent += (PowerGunIndicationPulseSpeed * (1.0 * PowerGunColorDirection) * (frameTIME * 1000.0)); // frmSuitShoot.cs:1952
                PowerGunColorComponent = (int)doublePowerGunColorComponent; // frmSuitShoot.cs:1953
                //Update PowerGun Colour Pulse Timer
                doubleWeaponPulseColourComponent += (WeaponPulseSpeed * (1.0 * WeaponPulseColorDirection) * (frameTIME * 1000.0)); // frmSuitShoot.cs:1955
                WeaponPulseColourComponent = (int)doubleWeaponPulseColourComponent; // frmSuitShoot.cs:1956
                //Update PowerGun Colour Pulse Timer
                doubleEnginePulseCount += (EnginePulseSpeed * (1.0 * EnginePulseColorDirection) * (frameTIME * 1000.0)); // frmSuitShoot.cs:1958
                EnginePulseCount = (int)doubleEnginePulseCount; // frmSuitShoot.cs:1959

                //Check if too high or low
                if (PowerGunColorComponent > 255) { doublePowerGunColorComponent = 255.0; PowerGunColorComponent = 255; PowerGunColorDirection = PowerGunColorDirection * -1; } // frmSuitShoot.cs:1963
                if (PowerGunColorComponent < 0) { doublePowerGunColorComponent = 0.0; PowerGunColorComponent = 0; PowerGunColorDirection = PowerGunColorDirection * -1; } // frmSuitShoot.cs:1964
                //Check if too high or low
                if (WeaponPulseColourComponent > 255) { doubleWeaponPulseColourComponent = 255.0; WeaponPulseColourComponent = 255; WeaponPulseColorDirection = WeaponPulseColorDirection * -1; } // frmSuitShoot.cs:1966
                if (WeaponPulseColourComponent < 0) { doubleWeaponPulseColourComponent = 0.0; WeaponPulseColourComponent = 0; WeaponPulseColorDirection = WeaponPulseColorDirection * -1; } // frmSuitShoot.cs:1967
                // The live engine reset (the clamp version above it, :1970-1973, is commented out in 2009).
                if (EnginePulseCount > 30) { doubleEnginePulseCount = 0.0; EnginePulseCount = 0; EnginePulseColorDirection = EnginePulseColorDirection * -1; } // frmSuitShoot.cs:1974

                //Update the Weapon Lights flashing thing
                WeaponMarkFlashCount += (WeaponMarkFlashSpeed * (frameTIME * 1000.0)); // frmSuitShoot.cs:1977
                if (WeaponMarkFlashCount > 1.0) // frmSuitShoot.cs:1978
                {
                    WeaponMarkFlashCount = 0.0; // frmSuitShoot.cs:1980
                    if (WeaponMarkOn) WeaponMarkOn = false; // frmSuitShoot.cs:1981
                    else WeaponMarkOn = true; // frmSuitShoot.cs:1982
                }
            }
        }

        // The rest of the not-paused block (frmSuitShoot.cs:1916-2020) and AnimateAndDraw's updates (:5308, :5532,
        // :5665, :5883); both models guard GAME_Paused themselves.
        game.Step(time, _input); // frmSuitShoot.cs:1916-2016
        effects.Step(game, time, _input); // frmSuitShoot.cs:1942-2017, :5308-5892

        //Process fading
        if (boolFadingToBlack) // frmSuitShoot.cs:2029
        {
            if (!boolFadeComplete) // frmSuitShoot.cs:2031
            {
                doublefadeAlphaCount += fadeSpeed * 1.0 * timeamount; // frmSuitShoot.cs:2033 (elapsed ms → Ms)
                if (doublefadeAlphaCount > 255.0) // frmSuitShoot.cs:2034
                {
                    doublefadeAlphaCount = 255.0; // frmSuitShoot.cs:2036
                    boolFadeComplete = true; // frmSuitShoot.cs:2037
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

        //FPS Calculation (only drawn, so only kept, under SUITSHOOT_DEBUG=1)
        if (debug.Enabled)
        {
            frameFPScount++; // frmSuitShoot.cs:2058
            frameFPSmillisecondssum += timeamount; // frmSuitShoot.cs:2059 (elapsed ms → Ms)

            if (frameFPSmillisecondssum > 1000) // frmSuitShoot.cs:2062
            {
                FPS = 1000.0 * (1.0 * frameFPScount / frameFPSmillisecondssum); // frmSuitShoot.cs:2064
                //Reset Count
                frameFPSmillisecondssum = 0; // frmSuitShoot.cs:2067
                frameFPScount = 0; // frmSuitShoot.cs:2068
            }
        }
    }

    /// <summary>
    /// The game-over parts of frmSuitShoot_KeyDown (:6215-6234; the Esc test key :6356-6364 only under O1's flag), then KeyPress (name entry :6637-6653 and
    /// the debug keys, <see cref="KeyPress"/>) and KeyUp (:6379-6402), on the step's latched keys. Typed characters come from key-down mapping (README "Porting notes"),
    /// so no control character is ever typed: 2009's removal of the '\b', '\r' and ' ' its KeyPress had appended
    /// (:6385, :6393, :6400) has nothing to remove here, and Backspace removes one character.
    /// </summary>
    private void GameOverKeys(KeyboardState keys)
    {
        // ---- KeyDown ----
        //On End Game
        //Sets whether we retry or not!
        if (boolAtEnd) // frmSuitShoot.cs:6215
        {
            if (!boolEntryMade) // frmSuitShoot.cs:6217
            {
                if (keys.EscapePressed || keys.QPressed) // frmSuitShoot.cs:6219
                {
                    boolJustHitGameFinalEnd = true; // frmSuitShoot.cs:6221
                    GAME_End = true; // frmSuitShoot.cs:6222
                    boolretry = false; // frmSuitShoot.cs:6223
                    boolEntryMade = true; //ensures cannot reselect! // frmSuitShoot.cs:6224
                }

                if (keys.EnterPressed) // frmSuitShoot.cs:6227
                {
                    boolJustHitGameFinalEnd = true; // frmSuitShoot.cs:6229
                    GAME_End = true; // frmSuitShoot.cs:6230
                    boolretry = true; // frmSuitShoot.cs:6231
                    boolEntryMade = true; //ensures cannot reselect! // frmSuitShoot.cs:6232
                }
            }
        }

        //Test (Esc kills every suit, in play too, as 2009); O1: only with SUITSHOOT_DEBUG=1 (frmSuitShoot.cs:6356-6364)
        if (keys.EscapePressed && debug.Enabled) // frmSuitShoot.cs:6358
        {
            for (int i = 0; i < game.Pools.Enemies.Count; i++) // frmSuitShoot.cs:6360
            {
                game.Pools.Enemies[i]!.JUSTDIE = true; // frmSuitShoot.cs:6362
                game.Pools.Enemies[i]!.ISALIVE = false; // frmSuitShoot.cs:6363
            }
        }

        // ---- KeyPress ----
        KeyPress(keys); // frmSuitShoot.cs:6604-6759

        // ---- KeyUp (the port acts on the key-down edge) ----
        //Checking for deletion or completion in name entering
        if ((boolHaveHighScore) && (!boolNameComplete)) // frmSuitShoot.cs:6379
        {
            if (keys.BackspacePressed && highscoreNAME.Length > 0) // frmSuitShoot.cs:6381-6383
            {
                highscoreNAME = highscoreNAME.Remove(highscoreNAME.Length - 1, 1); // frmSuitShoot.cs:6385 (one character: no '\b' was typed)
            }

            if ((keys.EnterPressed) && (highscoreNAME.Length > 0)) // frmSuitShoot.cs:6390
            {
                boolNameComplete = true; //we are done entering names // frmSuitShoot.cs:6392
                // :6393 removed the '\r' that 2009's KeyPress had appended; none is typed here.
            }

            // Ensure no spaces (:6397-6401): Space types no character here (SuitShootApp.TypedCharacters).
        }
    }

    /// <summary>
    /// frmSuitShoot_KeyPress (frmSuitShoot.cs:6604-6759) in play, once per typed character (one KeyPress per character,
    /// :6604). The characters are <see cref="KeyboardState.Typed"/>, the same key-down mapping as name entry (README
    /// "Porting notes"), so a debug key is its lower-case character. Decision O1: every debug key acts only with
    /// SUITSHOOT_DEBUG=1 (<see cref="DebugSettings.Enabled"/>); i and n sit before the name-entry test as in 2009, the
    /// TEST KEYS (:6658-6756) only in its else. The p pause toggle (:6608-6615) is in <see cref="Update"/> on
    /// PausePressed, whatever the flag; the q title skip (:6617-6623) is <see cref="TitleScreen"/>'s.
    /// </summary>
    private void KeyPress(KeyboardState keys)
    {
        if (keys.Typed is not { } typed) return;

        foreach (char c in typed) // one KeyPress per character (:6604)
        {
            if (c == 'i' && debug.Enabled) music?.Play(SoundTable.Test); // frmSuitShoot.cs:6606 (O1: SP.Play(), Test.wav)

            // :6608-6615 (p toggles GAME_Paused) runs in Update on PausePressed; :6617-6623 (q on the title) is TitleScreen's.

            if (c == 'n' && debug.Enabled) // frmSuitShoot.cs:6625 (O1)
            {
                if (boolAA) // frmSuitShoot.cs:6627
                {
                    boolAA = false; // frmSuitShoot.cs:6629
                }
                else
                {
                    boolAA = true; // frmSuitShoot.cs:6633
                }
            }

            //We are entering in a name, character by character, yay!
            if ((boolHaveHighScore) && (!boolNameComplete) && (boolFinishedGratingOpenAnitmation)) // frmSuitShoot.cs:6638
            {
                //Ensure not too many letters
                if (highscoreNAME.Length < maxNumberCharactersInName) // frmSuitShoot.cs:6641
                {
                    boolLastPressWorked = true; // frmSuitShoot.cs:6643
                    highscoreNAME += c; // frmSuitShoot.cs:6644
                }
                else
                {
                    boolLastPressWorked = false; // frmSuitShoot.cs:6650
                }
            }
            else if (debug.Enabled) // frmSuitShoot.cs:6654; O1: the TEST KEYS only with SUITSHOOT_DEBUG=1
            {
                //TEST KEYS!!!

                if (c == 't') // frmSuitShoot.cs:6660
                {
                    // The `graphics != null` guard (:6662) is dropped: the GDI+ Graphics always existed once the game
                    // was drawn. The two Console.WriteLine diagnostics (:6670-6674) are dropped too.
                    if (effects.ScreenMessages.Count < MaxNumFlashingScreenMessages) // frmSuitShoot.cs:6664
                    {
                        effects.ScreenMessages.Add(new FlashingTextDisplay(GAMEWIDTH / 2, GAMEHEIGHT / 2, "**** the ****", 0.01, 1500,
                            EffectsModel.fontBottomBorder, ArgbColour.FromArgb(255, 120, 120, 120), false, 0, effects.Latches)); // frmSuitShoot.cs:6666-6667
                        // numScreenMessages++ (frmSuitShoot.cs:6668) is the Add.
                    }
                }

                if (c == 'k') // frmSuitShoot.cs:6679
                {
                    if (ExhaustParticle.EXHAUSTFOLLOWSSHIP) ExhaustParticle.EXHAUSTFOLLOWSSHIP = false; // frmSuitShoot.cs:6681
                    else ExhaustParticle.EXHAUSTFOLLOWSSHIP = true; // frmSuitShoot.cs:6682
                }

                if (c == 'o') // frmSuitShoot.cs:6685
                {
                    if (game.Pools.PowerUps.Count < MaxNumPowerUps) // frmSuitShoot.cs:6687
                    {
                        game.Pools.PowerUps.Add(new PowerUp(GAMEWIDTH / 2, -100, PowerUp.PowerUpType.SUPERWEAPON, 200)); // frmSuitShoot.cs:6689
                        // GAME_numPowerups++ (frmSuitShoot.cs:6690) is the Add.
                    }
                }

                if (c == 'f') // frmSuitShoot.cs:6695
                {
                    boolFadingToBlack = true; // frmSuitShoot.cs:6697

                    if (fadeDirection == OUT) // frmSuitShoot.cs:6699
                    {
                        fadeDirection = IN; // frmSuitShoot.cs:6701
                        boolFadingToBlack = true; // frmSuitShoot.cs:6702
                        doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:6703
                        boolFadeComplete = false; // frmSuitShoot.cs:6704
                    }
                    else
                    {
                        fadeDirection = OUT; // frmSuitShoot.cs:6708
                        boolFadingToBlack = true; // frmSuitShoot.cs:6709
                        doublefadeAlphaCount = 0.0; // frmSuitShoot.cs:6710
                        boolFadeComplete = false; // frmSuitShoot.cs:6711
                    }
                }

                if (c == 'd') game.Player.PlayerALIVE = false; // frmSuitShoot.cs:6715
                // PROGRAM_State = TITLESCREEN (:6716), through the seam and deferred: this step still runs the game.
                // TitleScreen.Enter runs ResetTitleScreenVariables and GP.Stop, which 2009's j did not, but its title loop
                // then did (:1708, :2547).
                if (c == 'j' && !_leaving) // frmSuitShoot.cs:6716
                {
                    _leaving = true; // the seam's once-only guard (no 2009 line)
                    changeTo(toTitle()); // frmSuitShoot.cs:6716
                }
                if (c == 'w') game.Player.PlayerHealth = 0; // frmSuitShoot.cs:6717 (this step's UpdateEnergies then kills the player, :2138-2143)
                if (c == 'r') // frmSuitShoot.cs:6718
                {
                    game.Player.PlayerALIVE = true; // frmSuitShoot.cs:6720
                    game.playerExplosionFrame = 0; // frmSuitShoot.cs:6721
                }

                if (c == '+') // frmSuitShoot.cs:6724
                {
                    game.Player.playerPowerLevel++; // frmSuitShoot.cs:6726
                    if (game.Player.playerPowerLevel > 2) game.Player.playerPowerLevel = 2; // frmSuitShoot.cs:6727
                }

                if (c == '-') // frmSuitShoot.cs:6731
                {
                    game.Player.playerPowerLevel--; // frmSuitShoot.cs:6733
                    if (game.Player.playerPowerLevel < 0) game.Player.playerPowerLevel = 0; // frmSuitShoot.cs:6734
                }

                if (c == 'q') // frmSuitShoot.cs:6738
                {
                    switch (game.Player.playerGunType) // frmSuitShoot.cs:6740
                    {
                        case GunType.SINGLE: // frmSuitShoot.cs:6742
                            game.Player.playerGunType = GunType.DOUBLE; // frmSuitShoot.cs:6743
                            break;
                        case GunType.DOUBLE: // frmSuitShoot.cs:6745
                            game.Player.playerGunType = GunType.TRIPLE; // frmSuitShoot.cs:6746
                            break;
                        case GunType.TRIPLE: // frmSuitShoot.cs:6748
                            game.Player.playerGunType = GunType.SINGLE; // frmSuitShoot.cs:6749
                            break;
                    }
                }

                // 2009 never read boolMoveLevel, so p sets the flag and nothing else (no stage change).
                if (c == 'p') boolMoveLevel = true; // frmSuitShoot.cs:6756
            }
        }
    }

    /// <summary>
    /// The menu's table check (frmSuitShoot.cs:2264-2287): read the table; a missing or tampered one is replaced by a
    /// blank table, which is then read.
    /// </summary>
    private void LoadHighScoreTable()
    {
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
    }

    /// <summary>
    /// AnimateAndDraw's GAME case (frmSuitShoot.cs:5122-6056) in its call order. Its state updates (background scroll,
    /// shield pulse, pause and GAMEOVER flashes) run here as in 2009; the effect updates of the same pass ran in
    /// <see cref="EffectsModel.Step"/>. Every half below is the 2009 int division.
    /// </summary>
    internal void Draw(ISpriteDraw g, StepTime time)
    {
        int timeamount = time.Ms; // frmSuitShoot.cs:1678 (timeamount → Ms)
        const double frameTIME = StepTime.Seconds; // frmSuitShoot.cs:1677 (frameTIME → Seconds)
        var p = game.Player;
        double PlayerX = p.PlayerX;
        double PlayerY = p.PlayerY;

        // ---- Background (STARBACKGROUND and SCROLLINGBACKGROUND are const true, frmSuitShoot.cs:263-264) ----------
        if (!game.GAME_Paused) // frmSuitShoot.cs:5131
        {
            //Update Scroll
            dstarBackGroundPos -= ((ShipRestSpeed + p.PlayerYSpeed) * dstarBackGroundSpeed) * timeamount; // frmSuitShoot.cs:5134
            if (dstarBackGroundPos < 0) dstarBackGroundPos = StarsHeight; // frmSuitShoot.cs:5135
        }

        //Chop it down to ints for the pixel positions
        istarBackGroundPos = (int)dstarBackGroundPos; // frmSuitShoot.cs:5139

        if (istarBackGroundPos > (StarsHeight / 2.0)) // frmSuitShoot.cs:5141
        {
            // A blit whose height is 0 or less is skipped: GDI+ paints nothing for an empty rect. That happens for the
            // TOP blit at istar = 1200 (right after the wrap) and the BOTTOM blit for 600 < istar <= 750, where the TOP
            // blit alone covers the playfield (its rows past 450 are painted over by the HUD's black bar, :5678).
            int topHeight = StarsHeight - istarBackGroundPos;
            //TOP
            if (topHeight > 0)
            {
                g.DrawImage(Stars, new Rect(0, 0, GAMEWIDTH, topHeight),
                    new Rect(0, istarBackGroundPos, GAMEWIDTH, topHeight)); // frmSuitShoot.cs:5145-5147
            }

            //BOTTOM
            int bottomHeight = GAMEHEIGHT - topHeight;
            if (bottomHeight > 0)
            {
                g.DrawImage(Stars, new Rect(0, topHeight, GAMEWIDTH, bottomHeight),
                    new Rect(0, 0, GAMEWIDTH, bottomHeight)); // frmSuitShoot.cs:5151-5153
            }
        }
        else
        {
            //Simple,can do it one go
            g.DrawImage(Stars, new Rect(0, 0, GAMEWIDTH, GAMEHEIGHT),
                new Rect(0, istarBackGroundPos, GAMEWIDTH, GAMEHEIGHT)); // frmSuitShoot.cs:5159
        }

        // ---- Dust ----------------------------------------------------------------------------------------------------
        // DrawRectangle(Pens.WhiteSmoke, x, y, 1, 1) with a 1-px pen outlines a 1×1 rect, which covers 2×2 pixels
        // (DustBit.Size + 1). Assumption from GDI+ pen behaviour, not checked against a 2009 frame.
        var whiteSmoke = ToArgb(DustBit.Colour);
        for (int i = 0; i < effects.DustBits.Count; i++) // frmSuitShoot.cs:5176
        {
            var d = effects.DustBits[i]!;
            if (d.YPosition < GAMEHEIGHT) // frmSuitShoot.cs:5178
                g.FillRectangle(whiteSmoke, (int)d.XPosition, (int)d.YPosition, DustBit.Size + 1, DustBit.Size + 1); // frmSuitShoot.cs:5179
        }

        // ---- Bullets -------------------------------------------------------------------------------------------------
        for (int i = 0; i < game.Pools.EnemyBullets.Count; i++) // frmSuitShoot.cs:5186
        {
            var b = game.Pools.EnemyBullets[i]!;
            if (b.YPosition < GAMEHEIGHT) // frmSuitShoot.cs:5188
                g.DrawFrame(BulletsStrip, RED, (int)(b.XPosition - (BulletSize / 2)), (int)(b.YPosition - (BulletSize / 2))); // frmSuitShoot.cs:5189-5190
        }

        for (int i = 0; i < game.Pools.PlayerBullets.Count; i++) // frmSuitShoot.cs:5194
        {
            //Depends on power level (bmpBulletBlue/Red/Yellow = frames BLUE/RED/YELLOW)
            var b = game.Pools.PlayerBullets[i]!;
            g.DrawFrame(BulletsStrip, b.ColourType, (int)(b.XPosition - (BulletSize / 2)), (int)(b.YPosition - (BulletSize / 2))); // frmSuitShoot.cs:5197-5212
        }

        // ---- Enemies -------------------------------------------------------------------------------------------------
        int intTemp2 = EnemyHeight / 2; // frmSuitShoot.cs:5215

        for (int i = 0; i < game.Pools.Enemies.Count; i++) // frmSuitShoot.cs:5219
        {
            var s = game.Pools.Enemies[i]!;
            //if on screen
            if (s.YPosition < (GAMEHEIGHT + intTemp2)) // frmSuitShoot.cs:5222
            {
                //if not dead
                if (s.FrameNumber == 0) // frmSuitShoot.cs:5225
                {
                    //If alive and fine just draw the suit (bmpSpades/Hearts/Clubs/Diamonds = frame suitTYPE)
                    if (s.ISALIVE) g.DrawFrame(SuitsStrip, s.SuitType, (int)(s.XPosition - (EnemyWidth / 2)),
                        (int)(s.YPosition - (EnemyHeight / 2))); // frmSuitShoot.cs:5228-5250
                }
                else if (s.FrameNumber >= 1 && s.FrameNumber <= 10) // frmSuitShoot.cs:5255-5297 (cases 1..10)
                {
                    g.DrawFrame(SuitExplosionStrip, s.FrameNumber - 1, (int)(s.XPosition - (SuitExplosionSize / 2)),
                        (int)(s.YPosition - (SuitExplosionSize / 2))); // frmSuitShoot.cs:5258-5296
                }
            }
        }

        // ---- Particles (their update ran in EffectsModel.Step; this is the draw of :7614-7615) ---------------------
        for (int i = 0; i < effects.Particles.Count; i++) // frmSuitShoot.cs:5308
        {
            var pa = effects.Particles[i]!;
            if (pa.Alive)
                g.FillRectangle(ToArgb(pa.Colour), (float)pa.XPosition, (float)pa.YPosition, Particle.Size, Particle.Size); // frmSuitShoot.cs:5310, :7614-7615
        }

        // ---- Power-ups -----------------------------------------------------------------------------------------------
        for (int i = 0; i < game.Pools.PowerUps.Count; i++) // frmSuitShoot.cs:5317
        {
            var pu = game.Pools.PowerUps[i]!;
            if (pu.Alive) // frmSuitShoot.cs:5319
            {
                switch (pu.Type) // frmSuitShoot.cs:5321
                {
                    case PowerUp.PowerUpType.SUPERWEAPON: // frmSuitShoot.cs:5323
                        g.DrawImage("Star", (int)(pu.XPos - (StarWidth / 2)), (int)(pu.YPos - (StarHeight / 2)), StarWidth, StarHeight); // frmSuitShoot.cs:5325-5326
                        break;
                }
            }
        }

        // ---- The ship ------------------------------------------------------------------------------------------------
        if (p.PlayerALIVE) // frmSuitShoot.cs:5337
        {
            //Do dem colours
            Argb WeaponPulseBrush = default; // frmSuitShoot.cs:679
            switch (p.playerPowerLevel) // frmSuitShoot.cs:5343
            {
                case BLUE:
                    WeaponPulseBrush = Argb.FromArgb(255, 0, 0, WeaponPulseColourComponent); // frmSuitShoot.cs:5346
                    break;
                case RED:
                    WeaponPulseBrush = Argb.FromArgb(255, WeaponPulseColourComponent, 0, 0); // frmSuitShoot.cs:5349
                    break;
                case YELLOW:
                    WeaponPulseBrush = Argb.FromArgb(255, 255, PowerGunColorComponent, 0); // frmSuitShoot.cs:5352
                    break;
            }

            if (!p.boolShipHit) // frmSuitShoot.cs:5356
            {
                switch (p.playerGunType) // frmSuitShoot.cs:5358
                {
                    case GunType.SINGLE:
                        g.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12); // frmSuitShoot.cs:5362

                        if (WeaponMarkOn) // frmSuitShoot.cs:5364
                        {
                            g.FillRectangle(Green, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5366
                            g.FillRectangle(Green, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5367
                        }
                        else
                        {
                            g.FillRectangle(Black, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5371
                            g.FillRectangle(Black, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5372
                        }

                        g.FillRectangle(DarkRed, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5); // frmSuitShoot.cs:5375
                        g.FillRectangle(DarkRed, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5); // frmSuitShoot.cs:5376

                        g.FillRectangle(Red, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5378
                        g.FillRectangle(Red, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5379
                        break;
                    case GunType.DOUBLE:
                        g.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12); // frmSuitShoot.cs:5383
                        g.FillRectangle(DarkRed, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5384
                        g.FillRectangle(DarkRed, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5385

                        g.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5); // frmSuitShoot.cs:5387
                        g.FillRectangle(WeaponPulseBrush, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5); // frmSuitShoot.cs:5388
                        if (WeaponMarkOn) // frmSuitShoot.cs:5389
                        {
                            g.FillRectangle(Green, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5391
                            g.FillRectangle(Green, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5392
                        }
                        else
                        {
                            g.FillRectangle(Black, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5396
                            g.FillRectangle(Black, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5397
                        }
                        break;
                    case GunType.TRIPLE:
                        g.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12); // frmSuitShoot.cs:5402

                        g.FillRectangle(WeaponPulseBrush, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5); // frmSuitShoot.cs:5404
                        g.FillRectangle(WeaponPulseBrush, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5); // frmSuitShoot.cs:5405

                        if (WeaponMarkOn) // frmSuitShoot.cs:5407
                        {
                            g.FillRectangle(Green, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5409
                            g.FillRectangle(Green, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5410

                            g.FillRectangle(Green, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5412
                            g.FillRectangle(Green, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5413
                        }
                        else
                        {
                            g.FillRectangle(Black, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5418
                            g.FillRectangle(Black, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5419

                            g.FillRectangle(Black, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5421
                            g.FillRectangle(Black, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5422
                        }
                        break;
                }
            }
            else
            {
                //If ship hit then no colours
                g.FillRectangle(DarkRed, (int)(PlayerX - 1), (int)(PlayerY - 20), 4, 12); // frmSuitShoot.cs:5432
                g.FillRectangle(DarkRed, (int)(PlayerX - 5), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5433
                g.FillRectangle(DarkRed, (int)(PlayerX + 2), (int)(PlayerY - 15), 3, 4); // frmSuitShoot.cs:5434

                g.FillRectangle(DarkRed, (int)(PlayerX - 12), (int)(PlayerY + 8), 5, 5); // frmSuitShoot.cs:5436
                g.FillRectangle(DarkRed, (int)(PlayerX + 9), (int)(PlayerY + 8), 5, 5); // frmSuitShoot.cs:5437

                g.FillRectangle(DarkRed, (int)(PlayerX - 19), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5439
                g.FillRectangle(DarkRed, (int)(PlayerX + 16), (int)(PlayerY + 9), 4, 5); // frmSuitShoot.cs:5440
            }

            //Engine. Deviation: 2009's LinearGradientBrush ran from (0, EnginePulseCount) to (0, EnginePulseCount + 5)
            // with thrust, + 32 without, and tiled that blend down the rect (:5459, :5465); the port draws one plain
            // top → bottom blend of the brush's two colours over the 15×8 rect, so EnginePulseCount (:1958-1974) is kept
            // but not drawn.
            bool THRUST = _input.Thrusting; // frmSuitShoot.cs:382 (this step's THRUST)
            if (THRUST) // frmSuitShoot.cs:5457
            {
                g.FillGradientRectangle(Argb.FromArgb(255, 0, 0, 255), Argb.FromArgb(0, 255, 0),
                    new Rect((int)(PlayerX - 7), (int)(PlayerY + 11), 15, 8)); // frmSuitShoot.cs:5459-5460
            }
            else
            {
                g.FillGradientRectangle(Argb.FromArgb(255, 255, 0, 0), Argb.FromArgb(255, 255, 0),
                    new Rect((int)(PlayerX - 7), (int)(PlayerY + 11), 15, 8)); // frmSuitShoot.cs:5465-5466
            }

            // The playerFrame 0/1/2 thrust animation (:5475-5528) collapses: bmpShip1/bmpShip2 and bmpShipHit1/2 load
            // the same bitmaps as bmpShip/bmpShipHit (frmSuitShoot.cs:1065-1070), so only the hit flash picks the frame.
            g.DrawFrame(ShipStrip, p.boolShipHit ? 1 : 0, (int)(PlayerX - (ShipWidth / 2)), (int)(PlayerY - (ShipHeight / 2))); // frmSuitShoot.cs:5501, :5505

            //DRAWING THE EXHAUST PARTICLES (update in EffectsModel.Step; this is the draw of :7768-7769)
            for (int i = 0; i < effects.ExParticles.Count; i++) // frmSuitShoot.cs:5532
            {
                var e = effects.ExParticles[i]!;
                if (e.Alive)
                    g.FillRectangle(ToArgb(e.Colour), (float)e.DrawX, (float)e.YPosition, ExhaustParticle.Size, ExhaustParticle.Size); // frmSuitShoot.cs:5534, :7768-7769
            }

            //SHIELD::::
            //Transparency
            shieldAlphaSpeed = shieldAlphaDefaultSpeed * (1.0 / (p.PlayerShield / PlayerMaxShield)); // frmSuitShoot.cs:5544

            shieldAlphaFactor += shieldAlphaSpeed * frameTIME * shieldAlphaDir; // frmSuitShoot.cs:5546
            if (shieldAlphaFactor > 1.0) // frmSuitShoot.cs:5547
            {
                shieldAlphaFactor = 1.0; // frmSuitShoot.cs:5549
                shieldAlphaDir = -1.0; // frmSuitShoot.cs:5550
            }
            if (shieldAlphaFactor < shieldminAlpha) // frmSuitShoot.cs:5552
            {
                shieldAlphaFactor = shieldminAlpha; // frmSuitShoot.cs:5554
                shieldAlphaDir = +1.0; // frmSuitShoot.cs:5555
            }

            //Inner Ring Movement
            shieldangle += ((shieldanglespeed + (shieldangleextraspeed * (1.0 - (p.PlayerShield / PlayerMaxShield)))) * frameTIME); // frmSuitShoot.cs:5560
            if (shieldangle >= 360.0) shieldangle -= 360.0; // frmSuitShoot.cs:5561

            shielddistance = maxshielddistance * TrigTables.CosTable[(int)shieldangle]; // frmSuitShoot.cs:5563

            //Set up the Colours
            double tempDouble = p.PlayerShield / PlayerMaxShield; // frmSuitShoot.cs:5574
            if (tempDouble >= 0.5) // frmSuitShoot.cs:5575
            {
                tempDouble = 2.0 * (tempDouble - 0.5); // frmSuitShoot.cs:5577
                shieldGreen = 255.0; // frmSuitShoot.cs:5578
                shieldRed = (1.0 - tempDouble) * 255.0; // frmSuitShoot.cs:5579
            }
            else
            {
                tempDouble = 2.0 * tempDouble; // frmSuitShoot.cs:5583
                shieldRed = 255.0; // frmSuitShoot.cs:5584
                shieldGreen = (tempDouble) * 255.0; // frmSuitShoot.cs:5585
            }

            // The PathGradientBrush over the ellipse (:5566-5568), filled at :5602. Deviation: 2009 set a 5-stop
            // ColorBlend (boundary transparent, colors[1] = 70·alpha at 0.2 + d, colors[2] = 20·alpha at 0.28 + d,
            // transparent from 0.6 to the centre; :902-914, :5588-5600) whose ring moved with shielddistance. The P0b
            // FillGradientEllipse is a two-colour fan, so this draws colors[1] (:5588) at the centre fading to a
            // transparent rim; the ring positions (:5593-5595) and colors[2] (:5589) have no equivalent, and
            // shielddistance is computed only to keep :5563.
            g.FillGradientEllipse(
                Argb.FromArgb((int)(70.0 * shieldAlphaFactor), (int)shieldRed, (int)shieldGreen, 0), // frmSuitShoot.cs:5588
                Argb.FromArgb(0, (int)shieldRed, (int)shieldGreen, 0),
                new Rect((int)(PlayerX + 0.5 - (ShieldSize / 2)), (int)(PlayerY + 2 - (ShieldSize / 2)), ShieldSize, ShieldSize)); // frmSuitShoot.cs:5567, :5602
        }
        else
        {
            //Show the right explosion frame (bmpShipExplosion1..10; default draws nothing)
            int frame = game.playerExplosionFrame; // frmSuitShoot.cs:5611
            if (frame >= 1 && frame <= 10)
            {
                g.DrawFrame(ShipExplosionStrip, frame - 1, (int)(PlayerX - (ShipExplosionWidth / 2)),
                    (int)(PlayerY - (ShipExplosionHeight / 2))); // frmSuitShoot.cs:5613-5653
            }
        }

        // ---- Screen messages (their update ran in EffectsModel.Step; FlashingTextDisplay.cs:125-140) ------------------
        for (int i = 0; i < effects.ScreenMessages.Count; i++) // frmSuitShoot.cs:5665
        {
            var m = effects.ScreenMessages[i]!;
            if (m.ALIVE && m.ShouldDraw) // frmSuitShoot.cs:5667; FlashingTextDisplay.cs:126, :134
            {
                var font = FontFor(m.Font);
                // The height is the baked font's size; GDI+ MeasureString's height differs by 1–3 px (kept quirk).
                int posX = m.CentreX - (int)(Measure(font, m.Text) / 2.0); // FlashingTextDisplay.cs:129, :137
                int posY = m.CentreY - (int)(Font(font).Size / 2.0); // FlashingTextDisplay.cs:130, :138
                g.DrawString(font, m.Text, ToArgb(m.Colour), posX, posY); // FlashingTextDisplay.cs:131, :139
            }
        }

        // ---- HUD -----------------------------------------------------------------------------------------------------
        //Ensure cover any artifacts from game
        g.FillRectangle(Black, 0, GAMEHEIGHT, GAMEWIDTH, BOTTOMBARHEIGHT); // frmSuitShoot.cs:5678

        double E = p.RealGunEnergy;
        Argb myBrush;

        //GUN
        if (E < (MaxRealEnergy / 2)) // frmSuitShoot.cs:5683
        {
            myBrush = Argb.FromArgb(255, 255, (int)(255.0 * ((2.0 * E) / MaxRealEnergy)), 0); // frmSuitShoot.cs:5685
        }
        else
        {
            myBrush = Argb.FromArgb(255, (int)(255.0 - (255.0 * ((E - (MaxRealEnergy / 2.0)) / (MaxRealEnergy / 2.0)))),
                (int)(255.0 - (255.0 * ((E - (MaxRealEnergy / 2.0)) / (MaxRealEnergy / 2.0)))),
                (int)(255.0 * ((E - (MaxRealEnergy / 2.0)) / (MaxRealEnergy / 2.0)))); // frmSuitShoot.cs:5691
        }
        //Supergun brush (so can use here if going super)
        var SuperGunBrush = Argb.FromArgb(255, 255, PowerGunColorComponent, 0); // frmSuitShoot.cs:5694

        g.FillRectangle(!p.boolIsSuperGun ? myBrush : SuperGunBrush, Gun.XPos,
            (Gun.YPos + Gun.Height - (int)(1.0 * Gun.Height * (1.0 * E / (1.0 * MaxRealEnergy)))), Gun.Width,
            (int)(Gun.Height * (1.0 * E / (1.0 * MaxRealEnergy)))); // frmSuitShoot.cs:5697-5704

        //HEALTH
        double H = p.PlayerHealth;
        if (H < (PlayerMaxHealth / 2)) // frmSuitShoot.cs:5710
        {
            myBrush = Argb.FromArgb(255, 255, (int)(255.0 * ((2.0 * H) / PlayerMaxHealth)), 0); // frmSuitShoot.cs:5712
        }
        else
        {
            myBrush = Argb.FromArgb(255, (int)(255.0 - (255.0 * ((H - (PlayerMaxHealth / 2.0)) / (PlayerMaxHealth / 2.0)))), 255, 0); // frmSuitShoot.cs:5717
        }

        g.FillRectangle(myBrush, Health.XPos, Health.YPos + Health.Height - (int)(1.0 * Health.Height * (1.0 * H / (1.0 * PlayerMaxHealth))),
            Health.Width, (int)(Health.Height * (1.0 * H / (1.0 * PlayerMaxHealth)))); // frmSuitShoot.cs:5722

        //SHIELD
        double S = p.PlayerShield;
        myBrush = Argb.FromArgb(255, 255, (int)(255.0 * ((S) / PlayerMaxShield)), 0); // frmSuitShoot.cs:5728

        g.FillRectangle(Black, Shield.XPos, Shield.YPos + 1, Shield.Width, Shield.Height); // frmSuitShoot.cs:5730
        g.FillRectangle(myBrush, Shield.XPos, Shield.YPos + Shield.Height - (int)(1.0 * Shield.Height * (1.0 * S / (1.0 * PlayerMaxShield))),
            Shield.Width, (int)(Shield.Height * (1.0 * S / (1.0 * PlayerMaxShield)))); // frmSuitShoot.cs:5731

        //Drawing the super gun icons
        g.FillRectangle(Black, 37, 464, 20, 20); // frmSuitShoot.cs:5753
        for (int w = 0; w < 4; w++) // frmSuitShoot.cs:5757
        {
            if (p.PlayerNumberSuperBoost > w) // frmSuitShoot.cs:5759
            {
                switch (w)
                {
                    case 0:
                        g.FillRectangle(SuperGunBrush, 37, 464, 10, 10); // frmSuitShoot.cs:5764
                        break;
                    case 1:
                        g.FillRectangle(SuperGunBrush, 46, 464, 10, 10); // frmSuitShoot.cs:5767
                        break;
                    case 2:
                        g.FillRectangle(SuperGunBrush, 37, 473, 10, 10); // frmSuitShoot.cs:5770
                        break;
                    case 3:
                        g.FillRectangle(SuperGunBrush, 46, 473, 10, 10); // frmSuitShoot.cs:5773
                        break;
                }
            }
        }

        //Draw Bottom Bar
        g.DrawImage("BottomBar", 0, GAMEHEIGHT, GAMEWIDTH, BOTTOMBARHEIGHT); // frmSuitShoot.cs:5788
        g.DrawString(GameFont.BottomBorderSetText, "WEAPONS  +++", Black, 60, GAMEHEIGHT + BOTTOMBARHEIGHT - 30); // frmSuitShoot.cs:5790
        g.DrawString(GameFont.BottomBorderSetText, "HULL STRENGTH -----", Black, GAMEWIDTH - 110, GAMEHEIGHT + BOTTOMBARHEIGHT - 42); // frmSuitShoot.cs:5791
        g.DrawString(GameFont.BottomBorderSetText, "SHIELD ENERGY --", Black, GAMEWIDTH - 110, GAMEHEIGHT + BOTTOMBARHEIGHT - 20); // frmSuitShoot.cs:5792

        g.DrawString(GameFont.BottomBorder, "S: " + (100.0 * S / PlayerMaxShield).ToString("0", CultureInfo.InvariantCulture) + "%",
            Green, GAMEWIDTH - 129, GAMEHEIGHT + BOTTOMBARHEIGHT - 33); // frmSuitShoot.cs:5794-5796

        g.DrawString(GameFont.BottomBorder, "| H: " + (100.0 * H / PlayerMaxHealth).ToString("0", CultureInfo.InvariantCulture) + "%",
            Green, GAMEWIDTH - 91, GAMEHEIGHT + BOTTOMBARHEIGHT - 33); // frmSuitShoot.cs:5798-5800

        //GUN TYPE MONITOR (x is 90 − MeasureString width / 2 as a float, :5810)
        if (p.PlayerALIVE) // frmSuitShoot.cs:5803
        {
            string gunText = p.playerGunType.ToString(); // frmSuitShoot.cs:5806-5823 (GunType.X.ToString())
            g.DrawString(GameFont.BottomBorder, gunText, Green, 90 - (Measure(GameFont.BottomBorder, gunText) / 2f),
                GAMEHEIGHT + BOTTOMBARHEIGHT - 21); // frmSuitShoot.cs:5809-5811
        }
        else
        {
            g.DrawString(GameFont.BottomBorder, "------------", Green, 90 - (Measure(GameFont.BottomBorder, "------------") / 2f),
                GAMEHEIGHT + BOTTOMBARHEIGHT - 22); // frmSuitShoot.cs:5827-5829
        }

        //GUN POWER MONITOR
        if (p.PlayerALIVE) // frmSuitShoot.cs:5833
        {
            string? powerText = p.playerPowerLevel switch // frmSuitShoot.cs:5836
            {
                BLUE => "LOWPOWER", // frmSuitShoot.cs:5839
                RED => "HIPOWER", // frmSuitShoot.cs:5844
                YELLOW => "SUPER:" + ((1.0 * (TimeOfSuperGunMS - p.TimeCountSuperGun)) / 1000.0).ToString("0", CultureInfo.InvariantCulture) + "s", // frmSuitShoot.cs:5849
                _ => null,
            };
            if (powerText is not null)
            {
                g.DrawString(GameFont.BottomBorder, powerText, Green, 90 - (Measure(GameFont.BottomBorder, powerText) / 2f),
                    GAMEHEIGHT + BOTTOMBARHEIGHT - 44); // frmSuitShoot.cs:5839-5852
            }
        }
        else
        {
            g.DrawString(GameFont.BottomBorder, "------------", Green, 90 - (Measure(GameFont.BottomBorder, "------------") / 2f),
                GAMEHEIGHT + BOTTOMBARHEIGHT - 45); // frmSuitShoot.cs:5858-5860
        }

        //Draw Top Bar (the png is see-through, decision O4)
        g.DrawImage("TopBar", 0, 0, GAMEWIDTH, TOPBARHEIGHT); // frmSuitShoot.cs:5868

        //WRITE IN THE TOP BAR TEXT
        if (!game.GAME_Over) // frmSuitShoot.cs:5875
        {
            string score = "SCORE: " + game.PlayerScore.ToString("#,###0", CultureInfo.InvariantCulture);
            g.DrawString(GameFont.TopBorder, score, Red, (int)(GAMEWIDTH - 15 - Measure(GameFont.TopBorder, score)), 14); // frmSuitShoot.cs:5878
            if (debug.Enabled) // O1: the FPS counter only under SUITSHOOT_DEBUG=1
            {
                string fps = FPS.ToString("#,###0", CultureInfo.InvariantCulture) + " fps";
                g.DrawString(GameFont.TopBorder, fps, Red, (int)(GAMEWIDTH - 16 - Measure(GameFont.TopBorder, "" + fps)), 27); // frmSuitShoot.cs:5879
            }

            g.DrawString(GameFont.TopBorder, "DISTANCE TO CORE: " + game.GAME_CurrentPSuedoDistanceLeft.ToString("#,###0", CultureInfo.InvariantCulture) + "mkm",
                Red, 14, 14); // frmSuitShoot.cs:5881

            intTemp2 = (GAME_TotalTime - game.GAME_CurrentTime) / 1000; // frmSuitShoot.cs:5883
            // The SHIP DESTRUCTION IMMINENT message (:5885-5894) is added by EffectsModel.Step.
            if (intTemp2 < 0) intTemp2 = 0; //Ensure no negative time! // frmSuitShoot.cs:5896
            g.DrawString(GameFont.TopBorder, "TIME TO DESTRUCT: " + intTemp2.ToString(CultureInfo.InvariantCulture) + "s", Red, 14, 27); // frmSuitShoot.cs:5897
        }
        else
        {//IF GAME OVER IS TRUE, DO THE FLASHING TEXT (GAMEOVERFLASH is const false, so the fade branch :5921-5937)
            countgameoverFade += goFadeDirection * gameoverFadeSpeed * timeamount; // frmSuitShoot.cs:5923
            if (countgameoverFade > 255.0) // frmSuitShoot.cs:5924
            {
                countgameoverFade = 255.0; // frmSuitShoot.cs:5926
                goFadeDirection = -1; // frmSuitShoot.cs:5927
            }
            if (countgameoverFade < 0.0) // frmSuitShoot.cs:5929
            {
                countgameoverFade = 0.0; // frmSuitShoot.cs:5931
                goFadeDirection = +1; // frmSuitShoot.cs:5932
            }

            var gameoverBrush = Argb.FromArgb(255, (int)countgameoverFade, 0, 0); // frmSuitShoot.cs:5935
            string text = "GAMEOVER - SCORE: " + game.PlayerScore.ToString("#,###0", CultureInfo.InvariantCulture);
            g.DrawString(GameFont.GameOver, text, gameoverBrush, (int)(GAMEWIDTH / 2 - (Measure(GameFont.GameOver, text) / 2f)), 19); // frmSuitShoot.cs:5936
        }

        if (game.GAME_Paused) // frmSuitShoot.cs:5942
        {
            g.FillRectangle(Argb.FromArgb(150, 0, 0, 0), 0, TOPBARHEIGHT, GAMEWIDTH, GAMEHEIGHT - BOTTOMBARHEIGHT); // frmSuitShoot.cs:5944-5945

            //Draw the Flashing Countdown Text
            textPauseFlashCount += textPauseFlashSpeed * timeamount; // frmSuitShoot.cs:5948
            if (textPauseFlashCount > 1.0) // frmSuitShoot.cs:5949
            {
                //reset
                textPauseFlashCount = 0.0; // frmSuitShoot.cs:5952
                //Switch if view text or not
                if (textPauseDisplay) textPauseDisplay = false; // frmSuitShoot.cs:5954
                else textPauseDisplay = true; // frmSuitShoot.cs:5955
            }

            if (textPauseDisplay) // frmSuitShoot.cs:5959
            {
                g.DrawString(GameFont.Pause, "GAME PAUSED", Red,
                    (GAMEWIDTH / 2) - (int)(Measure(GameFont.Pause, "GAME PAUSED") / 2f), GAMEHEIGHT / 2); // frmSuitShoot.cs:5961-5962
                g.DrawString(GameFont.Pause, "P TO CONTINUE", Red,
                    (GAMEWIDTH / 2) - (int)(Measure(GameFont.Pause, "P TO CONTINUE") / 2f), (GAMEHEIGHT / 2) + 25); // frmSuitShoot.cs:5963-5964
            }
        }

        //THE NAME ENTRY TABLE (SOME OF THIS SHOULD BE IN GAME UPDATE MAYBE< BUT IM TIRED RIGHT NOW)
        //If its the end of the game, need to draw on either the high score table or name entry page
        if (game.GAME_Over) // frmSuitShoot.cs:5972
        {
            if ((boolHaveHighScore) && (!boolAtEnd)) // frmSuitShoot.cs:5974
            {
                if (!boolFinishedGratingOpenAnitmation) // frmSuitShoot.cs:5976
                {
                    g.DrawImage(Grating, gratingX - (int)((GratingWidth * countGratingOpen) / 2)
                        , gratingY - (int)((GratingHeight * countGratingOpen) / 2), (int)(GratingWidth * countGratingOpen)
                        , (int)(GratingHeight * countGratingOpen)); // frmSuitShoot.cs:5978-5980
                }

                else
                {
                    //Save the multiply at 100% and draw normally
                    g.DrawImage(Grating, gratingX - (GratingWidth / 2)
                      , gratingY - (GratingHeight / 2), GratingWidth
                      , GratingHeight); // frmSuitShoot.cs:5986-5988


                    //WRITE TEXT (MeasureString's Height → the baked font size, as the messages do; kept quirk 1–3 px)
                    g.DrawString(GameFont.EnterName, "New High Score!", Cyan, (GAMEWIDTH / 2) -
                                    (int)(Measure(GameFont.EnterName, "New High Score!") / 2f), (GAMEHEIGHT / 2) - 37); // frmSuitShoot.cs:5992-5993

                    string positionText = Highscoretable.ChangeIntPositionToString(highscorePosition); // frmSuitShoot.cs:5995
                    g.DrawString(GameFont.EnterName, positionText, Yellow, (GAMEWIDTH / 2) -
                                    (int)(Measure(GameFont.EnterName, positionText) / 2f), (GAMEHEIGHT / 2) - 17); // frmSuitShoot.cs:5995-5996

                    g.DrawString(GameFont.EnterName, "Enter Name", Cyan, (GAMEWIDTH / 2) -
                                    (int)(Measure(GameFont.EnterName, "Enter Name") / 2f), (GAMEHEIGHT / 2) + 3); // frmSuitShoot.cs:5998-5999

                    //Draw a square for text
                    int boxX = (GAMEWIDTH / 2) - 2 - (int)(Measure(GameFont.EnterName, "XXXXXXXXX") / 2f);
                    int boxY = (GAMEHEIGHT / 2) + 23;
                    int boxW = (int)(Measure(GameFont.EnterName, "XXXXXXXXX") + 4);
                    int boxH = (int)(Font(GameFont.EnterName).Size + 2);
                    g.FillRectangle(Black, boxX, boxY, boxW, boxH); // frmSuitShoot.cs:6002-6005

                    // DrawRectangle(Pens.DarkGray, …) (:6007-6010): a 1-px outline from (x, y) to (x + w, y + h), as four lines.
                    g.DrawLine(DarkGray, boxX, boxY, boxX + boxW, boxY); // frmSuitShoot.cs:6007-6010
                    g.DrawLine(DarkGray, boxX + boxW, boxY, boxX + boxW, boxY + boxH); // frmSuitShoot.cs:6007-6010
                    g.DrawLine(DarkGray, boxX + boxW, boxY + boxH, boxX, boxY + boxH); // frmSuitShoot.cs:6007-6010
                    g.DrawLine(DarkGray, boxX, boxY + boxH, boxX, boxY); // frmSuitShoot.cs:6007-6010

                    g.DrawString(GameFont.EnterName, highscoreNAME, Red, (GAMEWIDTH / 2) -
                                    (int)(Measure(GameFont.EnterName, highscoreNAME) / 2f), (GAMEHEIGHT / 2) + 23); // frmSuitShoot.cs:6012-6013
                }
            }

            if (boolAtEnd) // frmSuitShoot.cs:6017
            {
                //High Score Table
                DrawHighScoreTable(g, timeamount, true, boolHaveHighScore); // frmSuitShoot.cs:6020

                //Draw the Flashing Countdown Text
                textRetryFlashCount += textRetryFlashSpeed * timeamount; // frmSuitShoot.cs:6023
                if (textRetryFlashCount > 1.0) // frmSuitShoot.cs:6024
                {
                    //reset
                    textRetryFlashCount = 0.0; // frmSuitShoot.cs:6027
                    //Switch if view text or not
                    if (textRetryDisplay) textRetryDisplay = false; // frmSuitShoot.cs:6029
                    else textRetryDisplay = true; // frmSuitShoot.cs:6030

                }

                if (textRetryDisplay) // frmSuitShoot.cs:6034
                {
                    g.DrawString(GameFont.Retry, "Enter : Retry", Orange, (GAMEWIDTH / 2) -
                        (int)(Measure(GameFont.Retry, "Enter : Retry") / 2f), GAMEHEIGHT - 33); // frmSuitShoot.cs:6036-6038
                    g.DrawString(GameFont.Retry, "Escape : Return To Title", Orange, (GAMEWIDTH / 2) -
                        (int)(Measure(GameFont.Retry, "Escape : Return To Title") / 2f), GAMEHEIGHT - 23); // frmSuitShoot.cs:6039-6041
                }
                string timeText = "Time Remaining: " + secondsLeftUntilExit.ToString("0", CultureInfo.InvariantCulture);
                g.DrawString(GameFont.Retry, timeText, Red, (GAMEWIDTH / 2) -
                    (int)(Measure(GameFont.Retry, timeText) / 2f), GAMEHEIGHT - 12); // frmSuitShoot.cs:6043-6045

            }

        }

        if (boolFadingToBlack) // frmSuitShoot.cs:6051
        {
            g.FillRectangle(Argb.FromArgb(fadeAlphaCount, 0, 0, 0), 0, 0, GAMEWIDTH, GAMEHEIGHT + BOTTOMBARHEIGHT); // frmSuitShoot.cs:6053-6054
        }
    }

    /// <summary>
    /// DrawHighScoreTable (frmSuitShoot.cs:6075-6195) in full: with <paramref name="endgame"/> the shade over the
    /// playfield (:6077-6081), and row i in the colour ramp only when <paramref name="havescore"/> and it is the new
    /// score's row (highscorePosition == i + 1, :6130-6154, :6170-6181), DarkCyan otherwise; without
    /// <paramref name="endgame"/> row 0 is in the ramp (:6157-6164).
    /// </summary>
    private void DrawHighScoreTable(ISpriteDraw g, int timeamount, bool endgame, bool havescore)
    {
        if (endgame) // frmSuitShoot.cs:6077
        {
            g.FillRectangle(Argb.FromArgb(190, 0, 0, 0), 0, TOPBARHEIGHT, GAMEWIDTH, GAMEHEIGHT - BOTTOMBARHEIGHT); // frmSuitShoot.cs:6079-6080
        }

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
            Argb brush;
            if (i == 0) // frmSuitShoot.cs:6128
            {
                if (endgame) // frmSuitShoot.cs:6130
                {
                    brush = ((havescore) && (highscorePosition == 1)) ? myTopScoreBrush : DarkCyan; // frmSuitShoot.cs:6132-6153
                }
                else
                {
                    brush = myTopScoreBrush; // frmSuitShoot.cs:6157-6164
                }
            }
            else
            {
                brush = ((havescore) && (highscorePosition == i + 1)) ? myTopScoreBrush : DarkCyan; // frmSuitShoot.cs:6170-6191
            }

            int y = top + ((3 + i) * hsLineSpacing);
            g.DrawString(GameFont.HighScoreTable, (i + 1).ToString(CultureInfo.InvariantCulture), brush, left + hsRankx, y); // frmSuitShoot.cs:6134-6135, :6145-6146, :6157-6158, :6173-6174, :6184-6185
            //Name
            g.DrawString(GameFont.HighScoreTable, HighScoreNames[i], brush, left + hsNamex, y); // frmSuitShoot.cs:6137-6138, :6148-6149, :6160-6161, :6176-6177, :6187-6188
            //Score
            g.DrawString(GameFont.HighScoreTable, HighScoreScores[i].ToString("#,###", CultureInfo.InvariantCulture), brush, left + hsScorex, y); // frmSuitShoot.cs:6140-6141, :6151-6152, :6163-6164, :6179-6180, :6190-6191
        }
    }

    /// <summary>A 2009 <c>Color.FromArgb</c> from the game side as the drawing layer's colour, field for field.</summary>
    internal static Argb ToArgb(ArgbColour c) => new(c.A, c.R, c.G, c.B);

    /// <summary>A message's 2009 Font field name (EffectsModel, frmSuitShoot.cs:193-198) as its <see cref="GameFont"/>.</summary>
    internal static GameFont FontFor(string fontField) => fontField switch
    {
        EffectsModel.fontBottomBorder => GameFont.BottomBorder, // frmSuitShoot.cs:186 (debug key t, :6667)
        EffectsModel.fontLevelChange => GameFont.LevelChange, // frmSuitShoot.cs:193
        EffectsModel.fontPowerUpCollected => GameFont.PowerUpCollected, // frmSuitShoot.cs:194
        EffectsModel.fontWeaponUpgrade => GameFont.WeaponUpgrade, // frmSuitShoot.cs:195
        EffectsModel.fontLowShieldsAndHull => GameFont.LowShieldsAndHull, // frmSuitShoot.cs:196
        EffectsModel.fontLowWeapon => GameFont.LowWeapon, // frmSuitShoot.cs:197
        EffectsModel.fontTimeLeft => GameFont.TimeLeft, // frmSuitShoot.cs:198
        _ => throw new ArgumentOutOfRangeException(nameof(fontField), fontField, "not a 2009 message font field"),
    };

    private BitmapFont Font(GameFont font) => fonts[GameFonts.FileFor(font)];

    // MeasureString's width: the plain xadvance sum, without GDI+'s pad (text may sit 1–3 px off 2009, kept quirk).
    private int Measure(GameFont font, string text) => Font(font).MeasureString(text);

    /// <summary>The 2009 <c>struct Gauge</c> (frmSuitShoot.cs:605-641): a gauge's rect.</summary>
    private readonly record struct Gauge(int XPos, int YPos, int Width, int Height);
}
