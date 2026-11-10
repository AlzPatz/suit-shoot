using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>
/// A player or enemy bullet: <c>class Bullet</c> (frmSuitShoot.cs:7351-7427) verbatim, plus the per-frame movement the
/// 2009 form did for each pool in UpdateGame (frmSuitShoot.cs:3016-3027). Callers pass <c>StepTime.Seconds</c> as
/// frameTIME. Colour BLUE/RED/YELLOW (frmSuitShoot.cs:7361-7363) come from GameConstants (same values).
/// </summary>
public class Bullet // frmSuitShoot.cs:7351
{
    private double x; // frmSuitShoot.cs:7353
    private double y; // frmSuitShoot.cs:7354
    private double xspeed; // frmSuitShoot.cs:7355
    private double yspeed; // frmSuitShoot.cs:7356
    private bool isalive; // frmSuitShoot.cs:7357
    private int colourtype; // frmSuitShoot.cs:7358
    private int hitsleft; // frmSuitShoot.cs:7359

    public Bullet(double X, double Y, double Xspeed, double Yspeed, int Colour) // frmSuitShoot.cs:7365
    {
        isalive = true; // frmSuitShoot.cs:7367
        x = X;
        y = Y;
        xspeed = Xspeed;
        yspeed = Yspeed;
        colourtype = Colour; // frmSuitShoot.cs:7372

        switch (Colour) // frmSuitShoot.cs:7374
        {
            case BLUE:
                hitsleft = 0; // frmSuitShoot.cs:7377
                break;
            case RED:
                hitsleft = 1; // frmSuitShoot.cs:7380
                break;
            case YELLOW:
                hitsleft = 10; //these never die from hits // frmSuitShoot.cs:7383
                break;
        }

    }

    public int ColourType // frmSuitShoot.cs:7389
    {
        get { return colourtype; }
        set { colourtype = value; }
    }

    public int HitsLeft // frmSuitShoot.cs:7395
    {
        get { return hitsleft; }
        set { hitsleft = value; }
    }

    public bool Alive // frmSuitShoot.cs:7401
    {
        get { return isalive; }
        set { isalive = value; }
    }
    public double XPosition // frmSuitShoot.cs:7406
    {
        get { return x; }
        set { x = value; }
    }
    public double YPosition // frmSuitShoot.cs:7411
    {
        get { return y; }
        set { y = value; }
    }
    public double XSpeed // frmSuitShoot.cs:7416
    {
        get { return xspeed; }
        set { xspeed = value; }
    }
    public double YSpeed // frmSuitShoot.cs:7421
    {
        get { return yspeed; }
        set { yspeed = value; }
    }

    /// <summary>One frame of a player bullet, frmSuitShoot.cs:3018-3019 (PlayerBullets[i] → this).</summary>
    public void UpdateAsPlayerBullet(double frameTIME, double PlayerYSpeed)
    {
        YPosition += ((YSpeed * frameTIME) + (PlayerYSpeed * frameTIME)); //Adjusted for Fake Player Y Speed (Add because bullet speed is -) // frmSuitShoot.cs:3018
        if (YPosition < -20) Alive = false;//If off screen // frmSuitShoot.cs:3019
    }

    /// <summary>One frame of an enemy bullet, frmSuitShoot.cs:3023-3026 (EnemyBullets[i] → this).</summary>
    public void UpdateAsEnemyBullet(double frameTIME, double PlayerYSpeed)
    {
        YPosition += ((YSpeed * frameTIME) + (PlayerYSpeed * frameTIME)); //Adjusted for Fake Player Y Speed (Add because bullet speed is -) // frmSuitShoot.cs:3023
        if (YPosition > (GAMEHEIGHT + 50)) Alive = false;//If off screen // frmSuitShoot.cs:3024
        XPosition += ((XSpeed * frameTIME)); // frmSuitShoot.cs:3025
        if ((XPosition < (-50)) || (XPosition > (GAMEWIDTH + 50))) Alive = false;//If off screen // frmSuitShoot.cs:3026
    }

}
