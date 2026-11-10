using SuitShoot.Engine;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>
/// Explosion debris (frmSuitShoot.cs:7536-7649): suit kills spawn MinNumParticlesFromEnemy..MaxNumParticlesFromEnemy − 1
/// (:3354-3364, :3455-3466), the ship numParticlesWhenDie (:2181-2188). The 2009 UpdateAndDraw (:7584-7620) is split
/// into <see cref="Update"/> and a read-only view.
/// </summary>
/// <remarks>
/// <para>Changes from 2009: the static unseeded <c>rnd</c> (frmSuitShoot.cs:7538) is the seeded game generator passed
/// to the constructor; the <c>ref double[] sintable/costable</c> arguments are <see cref="TrigTables"/>; GAMEWIDTH and
/// GAMEHEIGHT come from GameConstants; <c>timeamount</c> is <see cref="StepTime.Ms"/>.</para>
/// <para>View: <c>g.FillRectangle(new SolidBrush(Color.FromArgb(255,(int)redcolour,(int)yellowcolour,0)), (float)x,
/// (float)y, 3.0f, 3.0f)</c> (frmSuitShoot.cs:7614-7615). In 2009 the draw is the final else of the update, so a
/// particle is drawn this step exactly when <see cref="Alive"/> is still true after <see cref="Update"/>.</para>
/// </remarks>
public class Particle // frmSuitShoot.cs:7536
{
    private const double MaxRed = 255; // frmSuitShoot.cs:7539
    private const double MaxYellow = 95; // frmSuitShoot.cs:7540
    private const double MinRed = 120; // frmSuitShoot.cs:7541
    private const double MinYellow = 0; // frmSuitShoot.cs:7542

    private const double MinSpeed = 0.07; // frmSuitShoot.cs:7544
    private const double MaxSpeed = 0.14; // frmSuitShoot.cs:7545

    private const double MinDecayRate = 0.24; // frmSuitShoot.cs:7547
    private const double MaxDecayRate = 0.80; // frmSuitShoot.cs:7548

    /// <summary>The 3×3 rectangle of frmSuitShoot.cs:7615.</summary>
    public const float Size = 3.0f; // frmSuitShoot.cs:7615

    private double x; // frmSuitShoot.cs:7552
    private double y; // frmSuitShoot.cs:7553
    private double speed; // frmSuitShoot.cs:7554
    private double xspeed; // frmSuitShoot.cs:7555
    private double yspeed; // frmSuitShoot.cs:7556
    private bool isalive; // frmSuitShoot.cs:7557
    private double decayspeed; // frmSuitShoot.cs:7558

    private int angle; // frmSuitShoot.cs:7560

    public double redcolour; // frmSuitShoot.cs:7562
    public double yellowcolour; // frmSuitShoot.cs:7563

    public Particle(double X, double Y, double suitx, double suity, FastRandom rnd) // frmSuitShoot.cs:7566
    {
        double[] sintable = TrigTables.SinTable; // frmSuitShoot.cs:7566 (ref double[] sintable)
        double[] costable = TrigTables.CosTable; // frmSuitShoot.cs:7566 (ref double[] costable)

        isalive = true; // frmSuitShoot.cs:7568
        x = X; // frmSuitShoot.cs:7569
        y = Y; // frmSuitShoot.cs:7570

        //Set colour
        redcolour = (int)((rnd.NextDouble() * (MaxRed - MinRed)) + MinRed); // frmSuitShoot.cs:7573
        yellowcolour = (int)((rnd.NextDouble() * (MaxYellow - MinYellow)) + MinYellow); // frmSuitShoot.cs:7574

        angle = rnd.Next(360); // frmSuitShoot.cs:7576
        speed = (rnd.NextDouble() * (MaxSpeed - MinSpeed)) + MinSpeed; // frmSuitShoot.cs:7577
        xspeed = (suitx / 1000.0) + (sintable[angle] * speed); // frmSuitShoot.cs:7578
        yspeed = (suity / 1000.0) + (costable[angle] * speed); // frmSuitShoot.cs:7579

        decayspeed = (rnd.NextDouble() * (MaxDecayRate - MinDecayRate)) + MinDecayRate; // frmSuitShoot.cs:7581
    }

    /// <summary>The update half of UpdateAndDraw (frmSuitShoot.cs:7584-7620); the draw (:7614-7615) is the view.</summary>
    public void Update(StepTime time, double ShipRest, double ShipSpeed) // frmSuitShoot.cs:7584
    {
        int timeamount = time.Ms; // frmSuitShoot.cs:7584 (ref int timeamount → Ms)

        //Update Colour
        redcolour -= decayspeed * timeamount; // frmSuitShoot.cs:7587
        yellowcolour -= decayspeed * timeamount; // frmSuitShoot.cs:7588
        if (redcolour < 0.0) redcolour = 0.0; // frmSuitShoot.cs:7589
        if (yellowcolour < 0.0) yellowcolour = 0.0; // frmSuitShoot.cs:7590

        if ((redcolour == 0.0) && (yellowcolour == 0.0)) // frmSuitShoot.cs:7594
        {
            Alive = false; // frmSuitShoot.cs:7596
        }
        else
        {
            //Update position
            x += xspeed * timeamount; // frmSuitShoot.cs:7601
            y += (yspeed * ((ShipRest + ShipSpeed) / (ShipRest))) * (1.0 * timeamount); // frmSuitShoot.cs:7603

            if ((x < 10) || (x > GAMEWIDTH + 10) || (y < -10) || (y > GAMEHEIGHT + 10)) // frmSuitShoot.cs:7607
            {
                Alive = false; // frmSuitShoot.cs:7609
            }
            // else: the draw (frmSuitShoot.cs:7613-7615), see Colour and Size.
        }
    }

    /// <summary><c>Color.FromArgb(255,(int)redcolour,(int)yellowcolour,0)</c> (frmSuitShoot.cs:7614).</summary>
    public ArgbColour Colour => ArgbColour.FromArgb(255, (int)redcolour, (int)yellowcolour, 0); // frmSuitShoot.cs:7614

    public bool Alive // frmSuitShoot.cs:7622
    {
        get { return isalive; }
        set { isalive = value; }
    }

    public double XPosition // frmSuitShoot.cs:7628
    {
        get { return x; }
        set { x = value; }
    }
    public double YPosition // frmSuitShoot.cs:7633
    {
        get { return y; }
        set { y = value; }
    }
    public double XSpeed // frmSuitShoot.cs:7638
    {
        get { return xspeed; }
        set { xspeed = value; }
    }
    public double YSpeed // frmSuitShoot.cs:7643
    {
        get { return yspeed; }
        set { yspeed = value; }
    }
}
