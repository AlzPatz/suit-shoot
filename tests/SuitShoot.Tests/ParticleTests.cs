using SuitShoot.Engine;
using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="TrigTables"/> (frmSuitShoot.cs:955-961), <see cref="Particle"/> (:7536-7649),
/// <see cref="ExhaustParticle"/> (:7653-7798) and <see cref="DustBit"/> (:7431-7477). Expected values are recomputed with
/// the same expressions as the 2009 code, and the seeded constructors are replayed on a second FastRandom with the
/// same seed. StepTime(n) is fed with consecutive n.
/// </summary>
public class ParticleTests
{
    // ---- Trig tables (frmSuitShoot.cs:957-958) ----------------------------------------------------------------------

    [Fact]
    public void TrigTables_Have360Entries_BuiltAsThe2009Formula()
    {
        Assert.Equal(360, TrigTables.SinTable.Length);
        Assert.Equal(360, TrigTables.CosTable.Length);

        Assert.Equal(Math.Sin(((2.0 * Math.PI) / 360.0) * (1.0 * 30)), TrigTables.SinTable[30]); // :957
        Assert.Equal(Math.Cos(((2.0 * Math.PI) / 360.0) * (1.0 * 90)), TrigTables.CosTable[90]); // :958

        for (int i = 0; i < 360; i++)
        {
            Assert.Equal(Math.Sin(((2.0 * Math.PI) / 360.0) * (1.0 * i)), TrigTables.SinTable[i]);
            Assert.Equal(Math.Cos(((2.0 * Math.PI) / 360.0) * (1.0 * i)), TrigTables.CosTable[i]);
        }
    }

    // ---- Particle (frmSuitShoot.cs:7536-7649) -----------------------------------------------------------------------

    [Theory]
    [InlineData(5, 0.0)]
    [InlineData(17, 100.0)]
    [InlineData(23, 270.0)]
    public void Particle_SeededCtor_ThenEveryStepMatchesTheMirror_DeadWithin70Steps(int seed, double shipSpeed)
    {
        const double suitx = 30.0;
        const double suity = -40.0;
        var p = new Particle(150, 225, suitx, suity, new FastRandom(seed));

        // Replay of the constructor (:7573-7581) with the 2009 tuning (:7539-7548).
        var r = new FastRandom(seed);
        double redcolour = (int)((r.NextDouble() * (255.0 - 120.0)) + 120.0); // :7573 (MaxRed 255, MinRed 120)
        double yellowcolour = (int)((r.NextDouble() * (95.0 - 0.0)) + 0.0); // :7574 (MaxYellow 95, MinYellow 0)
        int angle = r.Next(360); // :7576
        double speed = (r.NextDouble() * (0.14 - 0.07)) + 0.07; // :7577 (MaxSpeed 0.14, MinSpeed 0.07)
        double xspeed = (suitx / 1000.0) + (TrigTables.SinTable[angle] * speed); // :7578
        double yspeed = (suity / 1000.0) + (TrigTables.CosTable[angle] * speed); // :7579
        double decayspeed = (r.NextDouble() * (0.80 - 0.24)) + 0.24; // :7581 (MaxDecayRate 0.80, MinDecayRate 0.24)

        Assert.True(p.Alive);
        Assert.Equal(150.0, p.XPosition);
        Assert.Equal(225.0, p.YPosition);
        Assert.Equal(redcolour, p.redcolour);
        Assert.Equal(yellowcolour, p.yellowcolour);
        Assert.Equal(xspeed, p.XSpeed);
        Assert.Equal(yspeed, p.YSpeed);
        Assert.Equal(3.0f, Particle.Size); // :7615
        Assert.Equal(ArgbColour.FromArgb(255, (int)p.redcolour, (int)p.yellowcolour, 0), p.Colour); // :7614

        double x = 150;
        double y = 225;
        bool alive = true;
        bool diedOnScreen = false;
        int n = 0;
        for (; n < 70 && alive; n++)
        {
            var t = new StepTime(n);
            int timeamount = t.Ms;

            // Mirror of :7587-7610.
            redcolour -= decayspeed * timeamount;
            yellowcolour -= decayspeed * timeamount;
            if (redcolour < 0.0) redcolour = 0.0;
            if (yellowcolour < 0.0) yellowcolour = 0.0;
            if ((redcolour == 0.0) && (yellowcolour == 0.0))
            {
                alive = false;
                diedOnScreen = true;
            }
            else
            {
                x += xspeed * timeamount;
                y += (yspeed * ((ShipRestSpeed + shipSpeed) / (ShipRestSpeed))) * (1.0 * timeamount);
                if ((x < 10) || (x > GAMEWIDTH + 10) || (y < -10) || (y > GAMEHEIGHT + 10)) alive = false;
            }

            p.Update(t, ShipRestSpeed, shipSpeed);

            Assert.Equal(redcolour, p.redcolour);
            Assert.Equal(yellowcolour, p.yellowcolour);
            Assert.True(p.redcolour >= 0.0 && p.yellowcolour >= 0.0);
            Assert.Equal(x, p.XPosition);
            Assert.Equal(y, p.YPosition);
            Assert.Equal(alive, p.Alive);
            Assert.Equal(ArgbColour.FromArgb(255, (int)p.redcolour, (int)p.yellowcolour, 0), p.Colour);
        }

        // Red starts at most 255 and falls by at least 0.24 per ms: 255 / 0.24 is about 1063 ms, about 64 steps.
        Assert.False(p.Alive);
        Assert.True(n <= 70, $"died after {n} steps");
        if (diedOnScreen)
        {
            Assert.True(x >= 10 && x <= GAMEWIDTH + 10 && y >= -10 && y <= GAMEHEIGHT + 10);
        }
    }

    // ---- ExhaustParticle (frmSuitShoot.cs:7653-7798) ----------------------------------------------------------------

    [Theory]
    [InlineData(9, false, 3, -1, 0.0)]
    [InlineData(10, true, 6, 1, 270.0)]
    [InlineData(11, false, 0, 1, 120.0)]
    public void ExhaustParticle_SeededCtor_ThenEveryStepMatchesTheMirror(int seed, bool thrust, int distance, int dir, double shipYspeed)
    {
        Assert.True(ExhaustParticle.EXHAUSTFOLLOWSSHIP); // :7656 (static; never flipped by the tests)

        var e = new ExhaustParticle(150, 405.0, dir, distance, shipYspeed, ShipRestSpeed, thrust, exhaustwidth, new FastRandom(seed));

        // Replay of :7702-7731 with the 2009 tuning (:7661-7677); MaxDistance is maxd (:7702).
        var r = new FastRandom(seed);
        double MaxDistance = exhaustwidth;
        double minSecondColour = 230.0 - ((1.0 * distance) * (230.0 / MaxDistance)); // :7712
        if (minSecondColour < 0.0) minSecondColour = 0.0; // :7713
        double redcolour, greencolour, bluecolour;
        if (!thrust)
        {
            bluecolour = 0.0; // :7718
            redcolour = 255.0; // :7719
            greencolour = (r.NextDouble() * (255.0 - minSecondColour)) + minSecondColour; // :7720
        }
        else
        {
            redcolour = 0.0; // :7725
            bluecolour = 255.0; // :7726
            greencolour = (r.NextDouble() * (255.0 - minSecondColour)) + minSecondColour; // :7727
        }
        double yspeed = (0.14 - ((1.0 * distance) * ((0.14 - 0.02) / MaxDistance))) + (shipYspeed * 0.00055); // :7730
        double decayspeed = 1.8 + ((1.0 * distance) * ((3.6 - 1.8) / MaxDistance)); // :7731

        Assert.True(e.Alive);
        Assert.Equal(minSecondColour, e.MinSecondColour);
        Assert.Equal(thrust ? 0.0 : 255.0, e.redcolour);
        Assert.Equal(thrust ? 255.0 : 0.0, e.bluecolour);
        Assert.Equal(greencolour, e.greencolour);
        Assert.InRange(e.greencolour, e.MinSecondColour, 255.0);
        Assert.Equal(150 + ((1.0 * distance) * dir), e.XPosition); // :7709
        Assert.Equal(405.0 + 20, e.YPosition); // :7710
        Assert.Equal(yspeed, e.YSpeed);
        Assert.Equal(2.0f, ExhaustParticle.Size); // :7769
        Assert.Equal(e.XPosition - 0.5, e.DrawX); // :7769
        Assert.Equal(ArgbColour.FromArgb(255, (int)e.redcolour, (int)e.greencolour, (int)e.bluecolour), e.Colour); // :7768

        double y = 405.0 + 20;
        bool alive = true;
        double shipX = 150.0;
        for (int n = 0; n < 40 && alive; n++)
        {
            var t = new StepTime(n);
            int timeamount = t.Ms;
            shipX += 3.7; // the ship moves; the tail follows it (:7736-7739)

            // Mirror of :7736-7764.
            double x = (int)(shipX) + ((1.0 * distance) * dir);
            redcolour -= decayspeed * timeamount;
            greencolour -= decayspeed * timeamount * 1.7; // lightcolourdecayfactor (:7670)
            bluecolour -= decayspeed * timeamount;
            if (redcolour < 0.0) redcolour = 0.0;
            if (greencolour < 0.0) greencolour = 0.0;
            if (bluecolour < 0.0) bluecolour = 0.0;
            if ((redcolour == 0.0) && (greencolour == 0.0) && (bluecolour == 0.0)) alive = false;
            else
            {
                y += yspeed * timeamount;
                if (y > GAMEHEIGHT + 10) alive = false;
            }

            e.Update(t, shipX);

            Assert.Equal(x, e.XPosition);
            Assert.Equal(y, e.YPosition);
            Assert.Equal(redcolour, e.redcolour);
            Assert.Equal(greencolour, e.greencolour);
            Assert.Equal(bluecolour, e.bluecolour);
            Assert.Equal(alive, e.Alive);
            Assert.Equal(e.XPosition - 0.5, e.DrawX);
            Assert.Equal(ArgbColour.FromArgb(255, (int)e.redcolour, (int)e.greencolour, (int)e.bluecolour), e.Colour);
        }

        Assert.False(e.Alive);
    }

    // ---- DustBit (frmSuitShoot.cs:7431-7477) ------------------------------------------------------------------------

    [Fact]
    public void DustBit_Ctor_AndView()
    {
        var d = new DustBit(12, -50, 0, 321);
        Assert.True(d.Alive); // :7442
        Assert.Equal(12.0, d.XPosition);
        Assert.Equal(-50.0, d.YPosition);
        Assert.Equal(0.0, d.XSpeed);
        Assert.Equal(321.0, d.YSpeed);

        Assert.Equal(ArgbColour.WhiteSmoke, DustBit.Colour); // Pens.WhiteSmoke (:5179)
        Assert.Equal(ArgbColour.FromArgb(255, 245, 245, 245), DustBit.Colour);
        Assert.Equal(1, DustBit.Size); // the 1x1 DrawRectangle (:5179)
    }

    [Fact]
    public void ArgbColour_NamedColours_AreTheGdiKnownColours()
    {
        Assert.Equal(new ArgbColour(255, 245, 245, 245), ArgbColour.WhiteSmoke);
        Assert.Equal(new ArgbColour(255, 255, 255, 0), ArgbColour.Yellow);
        Assert.Equal(new ArgbColour(255, 255, 0, 0), ArgbColour.Red);
        Assert.Equal(new ArgbColour(255, 0, 255, 255), ArgbColour.Cyan);
        Assert.Equal(new ArgbColour(60, 1, 2, 3), ArgbColour.FromArgb(60, 1, 2, 3));
    }
}
