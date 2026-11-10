using SuitShoot.Engine;
using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="FlashingTextDisplay"/> against FlashingTextDisplay.cs:49-147, with timeamount → Ms. The operator's comment
/// on the ticket wins over its acceptance list: there is no alpha or fade, only a visible toggle; <c>end</c> is set on
/// the strict &gt; of the summed Ms, and the message dies at the first flash rollover at or after that step (the flash
/// counter resets to 0). Every expectation comes from a mirror of :75-121 run with the same expressions.
/// </summary>
public class FlashingTextDisplayTests
{
    /// <summary>A same-expression mirror of FlashingTextDisplay.cs:75-121 (the latch clear is checked separately).</summary>
    private sealed class Mirror(int lengthOfMessage, double speedOfFlash)
    {
        public int countlengthOfMessage;
        public double countOfFlash;
        public bool visible = true;
        public bool end;
        public bool alive = true;
        public bool rolledOver;

        public void Update(int timeamount)
        {
            rolledOver = false;
            countlengthOfMessage += timeamount; // :75
            if (countlengthOfMessage > lengthOfMessage) end = true; // :76-79
            countOfFlash += speedOfFlash * timeamount; // :84
            if (countOfFlash > 1.0) // :85
            {
                rolledOver = true;
                countOfFlash = 0.0; // :88
                if (!end)
                {
                    if (visible) visible = false; // :93
                    else visible = true; // :94
                }
                else
                {
                    alive = false; // :98
                    visible = false; // :99
                }
            }
        }
    }

    private static bool DrawnIn2009(bool flash, bool visible, bool end, bool alive) =>
        ((flash) && (visible) && (!end) && (alive)) // FlashingTextDisplay.cs:126
        || ((!flash) && (!end) && (alive)); // FlashingTextDisplay.cs:134

    [Fact]
    public void Lifetime1500_Flashing_EndOnStep91_DiesOnTheFirstRolloverAtOrAfterEnd_ClearsItsLatchThen()
    {
        Assert.Equal(1500, timePowerUpCollected);
        var latches = new FlashingTextLatches { boolIsPowerUp = true };
        var msg = new FlashingTextDisplay(PowerUpCollectedx, PowerUpCollectedy, "Super Weapon Upgrade Collected",
            speedPowerUpCollected, timePowerUpCollected, EffectsModel.fontPowerUpCollected, EffectsModel.brushPowerUpCollected,
            true, 1, latches);

        Assert.True(msg.Visible);
        Assert.False(msg.End);
        Assert.True(msg.Alive);
        Assert.True(msg.ALIVE);
        Assert.True(msg.ShouldDraw);

        var mirror = new Mirror(timePowerUpCollected, speedPowerUpCollected);
        int msSum = 0;
        int? endStep = null;
        int? deathStep = null;
        bool sawToggle = false;

        for (int n = 0; mirror.alive && n < 400; n++)
        {
            var t = new StepTime(n);
            msSum += t.Ms;
            bool visibleBefore = mirror.visible;
            mirror.Update(t.Ms);
            msg.Update(t);

            Assert.Equal(mirror.visible, msg.Visible);
            Assert.Equal(mirror.end, msg.End);
            Assert.Equal(mirror.alive, msg.Alive);
            Assert.Equal(mirror.alive, msg.ALIVE);
            Assert.Equal(DrawnIn2009(true, mirror.visible, mirror.end, mirror.alive), msg.ShouldDraw);
            // The type-1 latch is cleared on the death step and not before (FlashingTextDisplay.cs:104-106).
            Assert.Equal(mirror.alive, latches.boolIsPowerUp);
            if (!mirror.end && mirror.visible != visibleBefore) sawToggle = true;

            if (n == 89)
            {
                Assert.Equal(1500, msSum); // 90 steps of Ms sum to exactly 1500, which is not > 1500
                Assert.False(msg.End);
            }

            if (mirror.end && endStep == null)
            {
                endStep = n;
                // Alive is still true on the End step unless the flash counter rolls over on that same step.
                Assert.Equal(!mirror.rolledOver, msg.Alive);
            }

            if (!mirror.alive)
            {
                deathStep = n;
                Assert.True(mirror.rolledOver);
                Assert.False(msg.Visible);
            }
        }

        Assert.True(sawToggle);
        Assert.Equal(90, endStep); // the 91st step
        Assert.NotNull(deathStep);
        Assert.True(deathStep >= endStep);
        // ALIVE outlives lengthOfMessage: death waits for the flash counter.
        Assert.False(msg.ALIVE);
        Assert.False(msg.ShouldDraw);
        Assert.False(latches.boolIsPowerUp);
    }

    [Fact]
    public void NotFlashing_StaysVisibleUntilDeath_DrawnWhileNotEnded()
    {
        var latches = new FlashingTextLatches();
        var msg = new FlashingTextDisplay(LevelChangex, LevelChangey, "Wave Two", speedLevelChange, timeLevelChange,
            EffectsModel.fontLevelChange, EffectsModel.brushLevelChange, false, 0, latches);
        var mirror = new Mirror(timeLevelChange, speedLevelChange);

        bool drewAfterEnd = false;
        bool sawHiddenToggle = false;
        int n = 0;
        for (; mirror.alive && n < 1000; n++)
        {
            var t = new StepTime(n);
            mirror.Update(t.Ms);
            msg.Update(t);

            Assert.Equal(mirror.end, msg.End);
            Assert.Equal(mirror.alive, msg.Alive);
            // FlashingTextDisplay.cs:90-95 toggles visible whatever flash is, so the field flips for flash = false too;
            // only the draw (:134) ignores it.
            Assert.Equal(mirror.visible, msg.Visible);
            if (!mirror.end && !mirror.visible) sawHiddenToggle = true;
            Assert.Equal(DrawnIn2009(false, mirror.visible, mirror.end, mirror.alive), msg.ShouldDraw);
            // Not flashing: drawn on every step until End, with no flicker from the toggle (:134).
            Assert.Equal(!mirror.end && mirror.alive, msg.ShouldDraw);
            if (msg.End && msg.ShouldDraw) drewAfterEnd = true;
        }

        Assert.True(sawHiddenToggle); // the toggle did happen before End and the message was still drawn
        Assert.False(msg.Alive);
        Assert.False(msg.Visible);
        Assert.False(drewAfterEnd);
        Assert.False(msg.Flash);
        Assert.Equal(0, msg.Type);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Death_ClearsOnlyTheLatchOfItsType(int type)
    {
        var latches = new FlashingTextLatches
        {
            boolIsPowerUp = true,
            boolIsLowHealthOrShield = true,
            boolIsTimeLeft = true,
            boolIsLowWeapon = true,
            boolIsSuperGun = true,
        };
        var msg = new FlashingTextDisplay(150, 100, "x", 0.1, 0, EffectsModel.fontTimeLeft, ArgbColour.Cyan, true, type, latches);

        for (int n = 0; msg.ALIVE && n < 100; n++) msg.Update(new StepTime(n));

        Assert.False(msg.ALIVE);
        // FlashingTextDisplay.cs:100-119: 1 PowerUp, 2 LowHealthOrShield, 3 TimeLeft, 4 LowWeapon, 5 SuperGun, 0 none.
        Assert.Equal(type != 1, latches.boolIsPowerUp);
        Assert.Equal(type != 2, latches.boolIsLowHealthOrShield);
        Assert.Equal(type != 3, latches.boolIsTimeLeft);
        Assert.Equal(type != 4, latches.boolIsLowWeapon);
        Assert.Equal(type != 5, latches.boolIsSuperGun);
    }

    [Fact]
    public void View_ExposesTheCtorArguments()
    {
        var msg = new FlashingTextDisplay(30, 443, "LOW POWER", speedLowWeapon, timeLowWeapon, EffectsModel.fontLowWeapon,
            EffectsModel.brushLowWeapon, true, 4, new FlashingTextLatches());

        Assert.Equal("LOW POWER", msg.Text);
        Assert.Equal("fontLowWeapon", msg.Font);
        Assert.Equal(ArgbColour.Red, msg.Colour);
        Assert.Equal(30, msg.CentreX);
        Assert.Equal(443, msg.CentreY);
        Assert.True(msg.Flash);
        Assert.Equal(4, msg.Type);
    }
}
