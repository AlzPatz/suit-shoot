namespace SuitShoot.Flow;

/// <summary>
/// The application seen from a screen: the one thing a screen may ask of it is to quit. The 2009 menu's Exit
/// (frmSuitShoot.cs:6329-6334) ended the loop and closed the form: <c>running = false; ALIVE = false;
/// this.Dispose();</c>. The flow library keeps no reference to the game; the game's app implements this.
/// </summary>
public interface IAppControl
{
    /// <summary>Ends the game loop and closes the window (frmSuitShoot.cs:6332-6334).</summary>
    void Quit();
}
