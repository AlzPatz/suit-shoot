namespace SuitShoot.Game;

/// <summary>
/// The background dust (frmSuitShoot.cs:7431-7477), verbatim. Movement lives in <see cref="EffectsModel"/> (in game
/// :3030-3034, on the menus :3245-3249), as in 2009.
/// </summary>
/// <remarks>
/// View for the drawing stage: <c>graphics.DrawRectangle(Pens.WhiteSmoke, (int)XPosition, (int)YPosition, 1, 1)</c>
/// (frmSuitShoot.cs:5179, and the title/menu draws :5005, :5047): <see cref="Colour"/>, <see cref="Size"/> at
/// ((int)<see cref="XPosition"/>, (int)<see cref="YPosition"/>). In the game a bit is drawn only while
/// <c>YPosition &lt; GAMEHEIGHT</c> (frmSuitShoot.cs:5178).
/// </remarks>
public class DustBit // frmSuitShoot.cs:7431
{
    /// <summary>Pens.WhiteSmoke (frmSuitShoot.cs:5179).</summary>
    public static readonly ArgbColour Colour = ArgbColour.WhiteSmoke;

    /// <summary>The 1×1 rectangle of frmSuitShoot.cs:5179.</summary>
    public const int Size = 1;

    private double x; // frmSuitShoot.cs:7434
    private double y; // frmSuitShoot.cs:7435
    private double xspeed; // frmSuitShoot.cs:7436
    private double yspeed; // frmSuitShoot.cs:7437
    private bool isalive; // frmSuitShoot.cs:7438

    public DustBit(double X, double Y, double Xspeed, double Yspeed) // frmSuitShoot.cs:7440
    {
        isalive = true; // frmSuitShoot.cs:7442
        x = X; // frmSuitShoot.cs:7443
        y = Y; // frmSuitShoot.cs:7444
        xspeed = Xspeed; // frmSuitShoot.cs:7445
        yspeed = Yspeed; // frmSuitShoot.cs:7446
    }

    public bool Alive // frmSuitShoot.cs:7450
    {
        get { return isalive; }
        set { isalive = value; }
    }

    public double XPosition // frmSuitShoot.cs:7456
    {
        get { return x; }
        set { x = value; }
    }
    public double YPosition // frmSuitShoot.cs:7461
    {
        get { return y; }
        set { y = value; }
    }
    public double XSpeed // frmSuitShoot.cs:7466
    {
        get { return xspeed; }
        set { xspeed = value; }
    }
    public double YSpeed // frmSuitShoot.cs:7471
    {
        get { return yspeed; }
        set { yspeed = value; }
    }
}
