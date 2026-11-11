using SuitShoot.Flow;
using SuitShoot.Game;
using SuitShoot.Graphics;
using SuitShoot.Tools;

namespace SuitShoot.Screens;

/// <summary>
/// The app's screen stack, the 2009 PROGRAM_State flow (frmSuitShoot.cs:701, :1681-1731): the title
/// (<see cref="TitleScreen"/>), whose q or finished sequence goes to a new <see cref="MenuScreen"/> (:1722, :6618-6622);
/// the menu's Start goes to a new <see cref="GameScreen"/> (:2463-2464); game over goes back to a new
/// <see cref="TitleScreen"/> on quit, or to a new <see cref="GameScreen"/> on retry (:1700-1710).
/// </summary>
/// <remarks>
/// Every change goes through <see cref="ScreenManager{TStep}.ChangeTo"/> (deferred to the end of the step). Each round
/// and each return to the title makes a fresh screen, as 2009 reset its variables (ResetGameVariables :1702, :1742;
/// ResetTitleScreenVariables :1708). The title and the menu share one <see cref="EffectsModel"/>, so the dust carries
/// over as the form's one dustBits array did (:467-470); each game has its own (ResetGameVariables cleared the pools,
/// :1562-1588). The title hands the menu the form fields they shared (the menu items, border and dust flag) as a
/// <see cref="TitleMenuState"/>, so the menu carries on from where the title left them, as 2009's did (natural end
/// :1721-1723, q :6618-6623). Game over → title → menu takes the same path.
/// </remarks>
public static class AppScreens
{
    /// <param name="rnd">The one seeded generator (the form's rnd, frmSuitShoot.cs:452) for every screen and model.</param>
    /// <param name="fonts">The baked fonts (<see cref="GameFonts.Load"/>).</param>
    /// <param name="music">The music player; null runs without music.</param>
    /// <param name="debug">SUITSHOOT_DEBUG.</param>
    /// <param name="app">The menu's Exit quits through this (frmSuitShoot.cs:6332-6334).</param>
    /// <param name="highScoreFileName">The table file; null is <see cref="HighScoreTable.DefaultFileName"/>
    /// (frmSuitShoot.cs:40).</param>
    /// <returns>The manager, not started; its start list holds one title screen.</returns>
    public static ScreenManager<GameStep> Create(
        FastRandom rnd,
        IReadOnlyDictionary<string, BitmapFont> fonts,
        MusicPlayer? music,
        DebugSettings debug,
        IAppControl app,
        string? highScoreFileName = null)
    {
        var effects = new EffectsModel(rnd); // dustBits (frmSuitShoot.cs:467-470), shared by the title and the menu
        ScreenManager<GameStep>? manager = null;

        void ChangeTo(IScreen<GameStep> s) => manager!.ChangeTo(s);

        IScreen<GameStep> MakeTitle() => new TitleScreen(rnd, effects, music, MakeMenu, ChangeTo);

        IScreen<GameStep> MakeMenu(TitleMenuState titleState) =>
            new MenuScreen(rnd, effects, music, MakeGame, ChangeTo, app, highScoreFileName, titleState);

        IScreen<GameStep> MakeGame() => new GameScreen(
            new GameModel(rnd), new EffectsModel(rnd), fonts, music, debug, MakeTitle, MakeGame, ChangeTo, highScoreFileName);

        manager = new ScreenManager<GameStep>([MakeTitle()]);
        return manager;
    }
}
