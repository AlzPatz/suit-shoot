using SuitShoot.Engine;
using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="Bullet"/> against frmSuitShoot.cs:7351-7427 and the UpdateGame movement (frmSuitShoot.cs:3018-3026),
/// mirrored with frameTIME = StepTime.Seconds.
/// </summary>
public class BulletTests
{
    [Theory]
    [InlineData(BLUE, 0)] // frmSuitShoot.cs:7377
    [InlineData(RED, 1)] // frmSuitShoot.cs:7380
    [InlineData(YELLOW, 10)] // frmSuitShoot.cs:7383
    public void Constructor_SetsTheHitsLeftByColour(int colour, int hitsLeft)
    {
        var b = new Bullet(1.5, 2.5, 3.5, 4.5, colour);
        Assert.Equal(hitsLeft, b.HitsLeft);
        Assert.Equal(colour, b.ColourType);
        Assert.True(b.Alive);
        Assert.Equal(1.5, b.XPosition);
        Assert.Equal(2.5, b.YPosition);
        Assert.Equal(3.5, b.XSpeed);
        Assert.Equal(4.5, b.YSpeed);
    }

    [Fact]
    public void PlayerBullet_MovesUpWithThePlayerSpeed_AndDiesAboveMinusTwenty()
    {
        const double playerYSpeed = 120;
        var b = new Bullet(150, 400, 0, speedBullet, BLUE);
        double y = 400;
        var alive = true;
        var killedAt = -1;

        for (var n = 0; n < 120; n++)
        {
            b.UpdateAsPlayerBullet(StepTime.Seconds, playerYSpeed);
            y += ((speedBullet * StepTime.Seconds) + (playerYSpeed * StepTime.Seconds)); // frmSuitShoot.cs:3018
            if (y < -20) alive = false; // frmSuitShoot.cs:3019
            if (!alive && killedAt < 0) killedAt = n;

            Assert.Equal(y, b.YPosition);
            Assert.Equal(150.0, b.XPosition);
            Assert.Equal(alive, b.Alive);
        }

        Assert.True(killedAt > 0, "the bullet never left the top");
    }

    public static TheoryData<double, double, double, double, string> EnemyKills => new()
    {
        { 150, 300, 0, 200, "bottom" }, // y > GAMEHEIGHT + 50 (frmSuitShoot.cs:3024)
        { 10, 100, -200, 0, "left" }, // x < -50 (frmSuitShoot.cs:3026)
        { 290, 100, 200, 0, "right" }, // x > GAMEWIDTH + 50 (frmSuitShoot.cs:3026)
    };

    [Theory]
    [MemberData(nameof(EnemyKills))]
    public void EnemyBullet_MovesWithThePlayerSpeed_AndDiesOffEachEdge(double x0, double y0, double xs, double ys, string edge)
    {
        const double playerYSpeed = 30;
        var b = new Bullet(x0, y0, xs, ys, RED);
        double x = x0, y = y0;
        var alive = true;

        for (var n = 0; n < 200; n++)
        {
            b.UpdateAsEnemyBullet(StepTime.Seconds, playerYSpeed);
            y += ((ys * StepTime.Seconds) + (playerYSpeed * StepTime.Seconds)); // frmSuitShoot.cs:3023
            if (y > (GAMEHEIGHT + 50)) alive = false; // frmSuitShoot.cs:3024
            x += ((xs * StepTime.Seconds)); // frmSuitShoot.cs:3025
            if ((x < (-50)) || (x > (GAMEWIDTH + 50))) alive = false; // frmSuitShoot.cs:3026

            Assert.Equal(x, b.XPosition);
            Assert.Equal(y, b.YPosition);
            Assert.Equal(alive, b.Alive);
        }

        Assert.False(b.Alive);
        switch (edge)
        {
            case "bottom": Assert.True(b.YPosition > GAMEHEIGHT + 50); break;
            case "left": Assert.True(b.XPosition < -50); break;
            case "right": Assert.True(b.XPosition > GAMEWIDTH + 50); break;
        }
    }
}
