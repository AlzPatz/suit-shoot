using SuitShoot.Engine;
using SuitShoot.Graphics;

namespace SuitShoot.Tests;

/// <summary>
/// The shield's PathGradientBrush (frmSuitShoot.cs:5566-5568, :5602) as a triangle fan: one centre vertex in the
/// centre colour, N rim vertices on the ellipse in the surround colour, every triangle starting at the centre.
/// </summary>
public class GradientEllipseTests
{
    [Fact]
    public void Fan_HasOneCentreVertex_AndNRimVerticesOnTheEllipse()
    {
        var centre = Argb.FromArgb(60, 0, 255, 0);
        var surround = Argb.FromArgb(0, 0, 255, 0);
        var batch = new SpriteBatch(AssetPathTests.LoadTable());
        batch.FillGradientEllipse(centre, surround, new Rect(90, 195, 60, 60));

        var fan = Assert.IsType<ColouredShape>(Assert.Single(batch.Flush()));
        const int n = SpriteBatch.RimVertices;

        Assert.Equal(1 + n, fan.Positions.Length);
        Assert.Equal(1 + n, fan.Colours.Length);

        Assert.Equal(CoordinateHelper.GameToScreen(120, 225), fan.Positions[0]);
        Assert.Equal(centre.ToTint(), fan.Colours[0]);

        var c = CoordinateHelper.GameToScreen(120, 225);
        for (var i = 1; i <= n; i++)
        {
            Assert.Equal(surround.ToTint(), fan.Colours[i]);
            // On the ellipse (rx = ry = 30): ((x−cx)/rx)² + ((y−cy)/ry)² = 1.
            var dx = (fan.Positions[i].X - c.X) / 30f;
            var dy = (fan.Positions[i].Y - c.Y) / 30f;
            Assert.Equal(1f, (dx * dx) + (dy * dy), 1e-3f);
        }

        // Exactly one vertex has the centre colour.
        Assert.Single(fan.Colours, t => t == centre.ToTint());

        Assert.Equal(3 * n, fan.Indices.Length);
        for (var i = 0; i < n; i++)
        {
            Assert.Equal(0, fan.Indices[3 * i]);
            Assert.Equal(1 + i, fan.Indices[(3 * i) + 1]);
            Assert.Equal(1 + ((i + 1) % n), fan.Indices[(3 * i) + 2]);
        }
    }

    [Fact]
    public void Fan_OfAWideRect_FollowsBothRadii()
    {
        var batch = new SpriteBatch(AssetPathTests.LoadTable());
        batch.FillGradientEllipse(Argb.FromArgb(255, 0, 0), Argb.FromArgb(0, 0, 0, 0), new Rect(0, 0, 100, 40));

        var fan = Assert.IsType<ColouredShape>(Assert.Single(batch.Flush()));
        var c = CoordinateHelper.GameToScreen(50, 20);

        Assert.Equal(c, fan.Positions[0]);
        // Rim vertex 1 is angle 0: (cx + rx, cy).
        Assert.Equal(CoordinateHelper.GameToScreen(100, 20), fan.Positions[1]);
        for (var i = 1; i < fan.Positions.Length; i++)
        {
            var dx = (fan.Positions[i].X - c.X) / 50f;
            var dy = (fan.Positions[i].Y - c.Y) / 20f;
            Assert.Equal(1f, (dx * dx) + (dy * dy), 1e-3f);
        }
    }
}
