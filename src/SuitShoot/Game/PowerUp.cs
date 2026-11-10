namespace SuitShoot.Game;

/// <summary>
/// A falling power-up, <c>class PowerUp</c> (frmSuitShoot.cs:7480-7533) verbatim. The only type is SUPERWEAPON; it is
/// dropped by the stage change (frmSuitShoot.cs:3087), moved by UpdateGame (:3037-3041) and picked up in
/// CollisionDetection (:3537-3595).
/// </summary>
public class PowerUp // frmSuitShoot.cs:7480
{
    //Power ups
    public enum PowerUpType // frmSuitShoot.cs:7483
    {
        SUPERWEAPON // frmSuitShoot.cs:7485
    }


    private double x; // frmSuitShoot.cs:7489
    private double y; // frmSuitShoot.cs:7490
    private PowerUpType type; // frmSuitShoot.cs:7491
    private int yspeed; // frmSuitShoot.cs:7492
    private bool alive; // frmSuitShoot.cs:7493

    public PowerUp(int X, int Y, PowerUpType T, int S) // frmSuitShoot.cs:7495
    {
        this.x = X; // frmSuitShoot.cs:7497
        this.y = Y; // frmSuitShoot.cs:7498
        this.Type = T; // frmSuitShoot.cs:7499
        this.yspeed = S; // frmSuitShoot.cs:7500
        this.alive = true; // frmSuitShoot.cs:7501
    }

    public double XPos // frmSuitShoot.cs:7504
    {
        get { return x; }
        set { x = value; }
    }

    public double YPos // frmSuitShoot.cs:7510
    {
        get { return y; }
        set { y = value; }
    }
    public PowerUpType Type // frmSuitShoot.cs:7515
    {
        get { return type; }
        set { type = value; }
    }
    public int YSpeed // frmSuitShoot.cs:7520
    {
        get { return yspeed; }
        set { yspeed = value; }
    }

    public bool Alive // frmSuitShoot.cs:7526
    {
        get { return alive; }
        set { alive = value; }
    }


}
