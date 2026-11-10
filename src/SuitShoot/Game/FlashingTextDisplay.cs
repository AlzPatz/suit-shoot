using SuitShoot.Engine;

namespace SuitShoot.Game;

/// <summary>
/// The five "message already showing" latches (FlashingTextDisplay.cs:16-20). In 2009 they were public static fields,
/// reset at the start of every game (frmSuitShoot.cs:1634-1638); here they are one instance per game, owned by
/// <see cref="EffectsModel.Latches"/>, which behaves the same and keeps parallel games (and tests) apart. This is not
/// the form's own <see cref="PlayerModel.boolIsSuperGun"/> (frmSuitShoot.cs:662).
/// </summary>
public sealed class FlashingTextLatches
{
    public bool boolIsLowHealthOrShield = false; // FlashingTextDisplay.cs:16
    public bool boolIsLowWeapon = false; // FlashingTextDisplay.cs:17
    public bool boolIsPowerUp = false; // FlashingTextDisplay.cs:18
    public bool boolIsTimeLeft = false; // FlashingTextDisplay.cs:19
    public bool boolIsSuperGun = false; // FlashingTextDisplay.cs:20
}

/// <summary>
/// A timed on-screen message (FlashingTextDisplay.cs:9-149). The 2009 UpdateAndDraw (:70-142) is split into
/// <see cref="Update"/> and a read-only view. There is no alpha and no fade: a flashing message only toggles
/// <see cref="Visible"/>.
/// </summary>
/// <remarks>
/// <para>Timing: <c>timeamount</c> → <see cref="StepTime.Ms"/>. Both counters compare with a strict &gt; and the flash
/// counter resets to 0 (no interval subtraction), so <see cref="End"/> is set on the step the Ms sum first exceeds the
/// lifetime, and the message dies (<see cref="Alive"/> false) at the first flash rollover at or after that step.</para>
/// <para>Changes from 2009: the GDI+ Font is its 2009 field name (e.g. "fontLevelChange", frmSuitShoot.cs:193-198),
/// mapped to a font by the drawing stage; the SolidBrush is an <see cref="ArgbColour"/>; the static latches are the
/// game's <see cref="FlashingTextLatches"/>. The MeasureString centring (:129-130, :137-138) is the drawing stage's: it
/// draws at <c>CentreX − (int)(width / 2)</c>, <c>CentreY − (int)(height / 2)</c> while <see cref="ShouldDraw"/>.</para>
/// </remarks>
public class FlashingTextDisplay // FlashingTextDisplay.cs:9
{
    //Variables
    private string fontText; // FlashingTextDisplay.cs:23 (Font → its 2009 field name)
    private string stringText; // FlashingTextDisplay.cs:24

    private int lengthOfMessage; // FlashingTextDisplay.cs:26
    private int countlengthOfMessage; // FlashingTextDisplay.cs:27

    private double countOfFlash; // FlashingTextDisplay.cs:29
    private double speedOfFlash; // FlashingTextDisplay.cs:30
    private bool visible; //Can we currently see the message? (flashing) // FlashingTextDisplay.cs:31

    private ArgbColour brush; // FlashingTextDisplay.cs:34 (SolidBrush → its colour)

    private int centreX; //Used when created // FlashingTextDisplay.cs:36
    private int centreY; // FlashingTextDisplay.cs:37

    private bool alive; // FlashingTextDisplay.cs:42
    private bool end; // FlashingTextDisplay.cs:43

    private bool flash; // FlashingTextDisplay.cs:45

    private int type; // FlashingTextDisplay.cs:47 (Type)

    private readonly FlashingTextLatches latches; // FlashingTextDisplay.cs:16-20 (the static flags)

    public FlashingTextDisplay(int x, int y, string s, double speed, int l, string f, ArgbColour b, bool fl, int type, FlashingTextLatches latches) // FlashingTextDisplay.cs:49
    {
        this.latches = latches;
        fontText = f; // FlashingTextDisplay.cs:51
        stringText = s; // FlashingTextDisplay.cs:52
        speedOfFlash = speed; // FlashingTextDisplay.cs:53
        brush = b; // FlashingTextDisplay.cs:54
        centreX = x; // FlashingTextDisplay.cs:55
        centreY = y; // FlashingTextDisplay.cs:56
        lengthOfMessage = l; // FlashingTextDisplay.cs:57
        countlengthOfMessage = 0; // FlashingTextDisplay.cs:58
        visible = true; // FlashingTextDisplay.cs:59
        flash = fl; // FlashingTextDisplay.cs:60

        this.type = type; // FlashingTextDisplay.cs:62

        end = false; //tells the code to end (dont want to stop half way through a flash would look bad) // FlashingTextDisplay.cs:64

        alive = true; // FlashingTextDisplay.cs:66
    }

    /// <summary>The update half of UpdateAndDraw (FlashingTextDisplay.cs:70-123); the draw (:125-140) is the view.</summary>
    public void Update(StepTime time) // FlashingTextDisplay.cs:70
    {
        int timeamount = time.Ms; // FlashingTextDisplay.cs:70 (ref int timeamount → Ms)

        //Update count
        countlengthOfMessage += timeamount; // FlashingTextDisplay.cs:75
        if (countlengthOfMessage > lengthOfMessage) // FlashingTextDisplay.cs:76
        {
            end = true; //End game for this! // FlashingTextDisplay.cs:78
        }

        //Update flash
        countOfFlash += speedOfFlash * timeamount; // FlashingTextDisplay.cs:84
        if (countOfFlash > 1.0) // FlashingTextDisplay.cs:85
        {
            //reset
            countOfFlash = 0.0; // FlashingTextDisplay.cs:88

            if (!end) // FlashingTextDisplay.cs:90
            {
                //Switch if view text or not
                if (visible) visible = false; // FlashingTextDisplay.cs:93
                else visible = true; // FlashingTextDisplay.cs:94
            }
            else
            {
                alive = false; // FlashingTextDisplay.cs:98
                visible = false; // FlashingTextDisplay.cs:99
                switch (type) // FlashingTextDisplay.cs:100
                {
                    case 0: // FlashingTextDisplay.cs:102
                        break;
                    case 1: // FlashingTextDisplay.cs:104
                        latches.boolIsPowerUp = false; // FlashingTextDisplay.cs:105
                        break;
                    case 2: // FlashingTextDisplay.cs:107
                        latches.boolIsLowHealthOrShield = false; // FlashingTextDisplay.cs:108
                        break;
                    case 3: // FlashingTextDisplay.cs:110
                        latches.boolIsTimeLeft = false; // FlashingTextDisplay.cs:111
                        break;
                    case 4: // FlashingTextDisplay.cs:113
                        latches.boolIsLowWeapon = false; // FlashingTextDisplay.cs:114
                        break;
                    case 5: // FlashingTextDisplay.cs:116
                        latches.boolIsSuperGun = false; // FlashingTextDisplay.cs:117
                        break;
                }
            }
        }
    }

    /// <summary>The two draw conditions (FlashingTextDisplay.cs:126 for flash, :134 for not flash).</summary>
    public bool ShouldDraw => ((flash && visible) || !flash) && (!end) && (alive); // FlashingTextDisplay.cs:126, :134

    /// <summary>The message (FlashingTextDisplay.cs:24).</summary>
    public string Text => stringText;

    /// <summary>The 2009 Font field name, e.g. "fontLevelChange" (FlashingTextDisplay.cs:23, frmSuitShoot.cs:193-198).</summary>
    public string Font => fontText;

    /// <summary>The brush colour (FlashingTextDisplay.cs:34).</summary>
    public ArgbColour Colour => brush;

    /// <summary>The centre the text is placed around (FlashingTextDisplay.cs:36, :129).</summary>
    public int CentreX => centreX;

    /// <summary>The centre the text is placed around (FlashingTextDisplay.cs:37, :130).</summary>
    public int CentreY => centreY;

    public bool Flash => flash; // FlashingTextDisplay.cs:45
    public int Type => type; // FlashingTextDisplay.cs:47
    public bool Visible => visible; // FlashingTextDisplay.cs:31
    public bool End => end; // FlashingTextDisplay.cs:43
    public bool Alive => alive; // FlashingTextDisplay.cs:42

    public bool ALIVE // FlashingTextDisplay.cs:144
    {
        get { return alive; }
    }
}
