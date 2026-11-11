using SuitShoot.Engine;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>
/// The engine trail (frmSuitShoot.cs:7653-7798), spawned by UpdateGame (:2962-2977, here <see cref="EffectsModel.Step"/>).
/// The 2009 UpdateAndDraw (:7733-7774) is split into <see cref="Update"/> and a read-only view.
/// </summary>
/// <remarks>
/// <para>Changes from 2009: the static unseeded <c>rnd</c> (frmSuitShoot.cs:7659) is the seeded game generator passed
/// to the constructor; GAMEHEIGHT comes from GameConstants; <c>timeamount</c> is <see cref="StepTime.Ms"/>.</para>
/// <para>View: <c>g.FillRectangle(new SolidBrush(Color.FromArgb(255,(int)redcolour,(int)greencolour,(int)bluecolour)),
/// (float)(x - 0.5), (float)y, 2.0f, 2.0f)</c> (frmSuitShoot.cs:7768-7769). The draw is the final else of the update,
/// so a particle is drawn this step exactly when <see cref="Alive"/> is still true after <see cref="Update"/>; and the
/// update loop itself only runs while the player is alive (frmSuitShoot.cs:5337, :5532), so a dead ship's trail is
/// neither moved nor drawn.</para>
/// </remarks>
public class ExhaustParticle // frmSuitShoot.cs:7653
{
    public static bool EXHAUSTFOLLOWSSHIP = true; // frmSuitShoot.cs:7656

    private double minSecondColour = 0.0; // frmSuitShoot.cs:7661
    private double highestcolourrange = 230.0; // frmSuitShoot.cs:7662

    private const double MinSpeed = 0.02; // frmSuitShoot.cs:7664
    private const double MaxSpeed = 0.14; // frmSuitShoot.cs:7665

    private const double MinDecayRate = 1.8; // frmSuitShoot.cs:7667
    private const double MaxDecayRate = 3.6; // frmSuitShoot.cs:7668

    private const double lightcolourdecayfactor = 1.7; // frmSuitShoot.cs:7670

    // Deviation from 2009 (decision 3bd9959d): 2009 had 0.00055 (frmSuitShoot.cs:7677), which made a centre particle
    // travel about 41 px at MaxYSpeed 270 versus about 20 px idle; play-tested, the longer thrust tail was not noticeable.
    // 0.0015 gives about 77 px at 270 (about 3.9x idle). Idle (shipYspeed 0) is unchanged; colours are still 2009's.
    // See README "Porting notes".
    private const double tailextensionscalefactor = 0.0015; // frmSuitShoot.cs:7677 (2009: 0.00055)

    // Static as in 2009: every constructor overwrites it with its maxd (frmSuitShoot.cs:7702).
    private static double MaxDistance; // frmSuitShoot.cs:7679

    /// <summary>The 2×2 rectangle of frmSuitShoot.cs:7769.</summary>
    public const float Size = 2.0f; // frmSuitShoot.cs:7769

    private double x; // frmSuitShoot.cs:7683
    private double y; // frmSuitShoot.cs:7684

    private double yspeed; // frmSuitShoot.cs:7686
    private bool isalive; // frmSuitShoot.cs:7687
    private double decayspeed; // frmSuitShoot.cs:7688

    public double redcolour; // frmSuitShoot.cs:7692
    public double greencolour; // frmSuitShoot.cs:7693
    public double bluecolour; // frmSuitShoot.cs:7694

    private double DIS; // frmSuitShoot.cs:7696
    private int DIR; // frmSuitShoot.cs:7697

    public ExhaustParticle(int shipX, double shipY, int dir, int distance, double shipYspeed, double shipRestspeed, bool thrust, int maxd, FastRandom rnd) // frmSuitShoot.cs:7700
    {
        MaxDistance = maxd; //Set max width // frmSuitShoot.cs:7702

        //Storing so can use later
        DIS = distance; // frmSuitShoot.cs:7705
        DIR = dir; // frmSuitShoot.cs:7706

        isalive = true; // frmSuitShoot.cs:7708
        x = shipX + ((1.0 * distance) * dir); // frmSuitShoot.cs:7709
        y = shipY + 20; // frmSuitShoot.cs:7710

        minSecondColour = highestcolourrange - ((1.0 * distance) * (230.0 / MaxDistance)); // frmSuitShoot.cs:7712
        if (minSecondColour < 0.0) minSecondColour = 0.0; // frmSuitShoot.cs:7713

        if (!thrust) //No Thrust // frmSuitShoot.cs:7715
        {
            //Colour is between Red and Green
            bluecolour = 0.0; // frmSuitShoot.cs:7718
            redcolour = 255.0; // frmSuitShoot.cs:7719
            greencolour = (rnd.NextDouble() * (255.0 - minSecondColour)) + minSecondColour; // frmSuitShoot.cs:7720
        }
        else //Thrust
        {
            //Colour is between Green and Blue
            redcolour = 0.0; // frmSuitShoot.cs:7725
            bluecolour = 255.0; // frmSuitShoot.cs:7726
            greencolour = (rnd.NextDouble() * (255.0 - minSecondColour)) + minSecondColour; // frmSuitShoot.cs:7727
        }

        yspeed = (MaxSpeed - ((1.0 * distance) * ((MaxSpeed - MinSpeed) / MaxDistance))) + (shipYspeed * tailextensionscalefactor); //Linear speed decay, coupled with linear decayspeed decay will give nonlinear curve // frmSuitShoot.cs:7730
        decayspeed = MinDecayRate + ((1.0 * distance) * ((MaxDecayRate - MinDecayRate) / MaxDistance)); // frmSuitShoot.cs:7731
    }

    /// <summary>The 2009 minSecondColour (frmSuitShoot.cs:7712-7713), the low end of the green range; read-only, for tests.</summary>
    public double MinSecondColour => minSecondColour;

    /// <summary>The update half of UpdateAndDraw (frmSuitShoot.cs:7733-7774); the draw (:7768-7769) is the view.</summary>
    public void Update(StepTime time, double shipX) // frmSuitShoot.cs:7733
    {
        int timeamount = time.Ms; // frmSuitShoot.cs:7733 (ref int timeamount → Ms)

        //Move if set the tail to follow
        if (EXHAUSTFOLLOWSSHIP) // frmSuitShoot.cs:7736
        {
            x = (int)(shipX) + ((1.0 * DIS) * DIR); // frmSuitShoot.cs:7738
        }
        //Update Colour
        redcolour -= decayspeed * timeamount; // frmSuitShoot.cs:7742
        greencolour -= decayspeed * timeamount * lightcolourdecayfactor; // frmSuitShoot.cs:7743
        bluecolour -= decayspeed * timeamount; // frmSuitShoot.cs:7744

        if (redcolour < 0.0) redcolour = 0.0; // frmSuitShoot.cs:7746
        if (greencolour < 0.0) greencolour = 0.0; // frmSuitShoot.cs:7747
        if (bluecolour < 0.0) bluecolour = 0.0; // frmSuitShoot.cs:7748

        if ((redcolour == 0.0) && (greencolour == 0.0) && (bluecolour == 0.0)) // frmSuitShoot.cs:7750
        {
            Alive = false; // frmSuitShoot.cs:7752
        }
        else
        {
            y += yspeed * timeamount; //Will need to look at this during deceleration // frmSuitShoot.cs:7756

            if (y > GAMEHEIGHT + 10) // frmSuitShoot.cs:7761
            {
                Alive = false; // frmSuitShoot.cs:7763
            }
            // else: the draw (frmSuitShoot.cs:7766-7769), see Colour, DrawX and Size.
        }
    }

    /// <summary><c>Color.FromArgb(255,(int)redcolour,(int)greencolour,(int)bluecolour)</c> (frmSuitShoot.cs:7768).</summary>
    public ArgbColour Colour => ArgbColour.FromArgb(255, (int)redcolour, (int)greencolour, (int)bluecolour); // frmSuitShoot.cs:7768

    /// <summary>The draw's left edge <c>(float)(x - 0.5)</c> (frmSuitShoot.cs:7769); the top is <see cref="YPosition"/>.</summary>
    public double DrawX => x - 0.5; // frmSuitShoot.cs:7769

    public bool Alive // frmSuitShoot.cs:7776
    {
        get { return isalive; }
        set { isalive = value; }
    }

    public double XPosition // frmSuitShoot.cs:7782
    {
        get { return x; }
        set { x = value; }
    }
    public double YPosition // frmSuitShoot.cs:7787
    {
        get { return y; }
        set { y = value; }
    }
    public double YSpeed // frmSuitShoot.cs:7792
    {
        get { return yspeed; }
        set { yspeed = value; }
    }
}
