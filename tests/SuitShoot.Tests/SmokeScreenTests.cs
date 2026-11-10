using SuitShoot.Graphics;
using SuitShoot.Tools;

namespace SuitShoot.Tests;

/// <summary>The SUITSHOOT_DEBUG=1 smoke screen shows every non-extra texture, one card per 120 steps.</summary>
public class SmokeScreenTests
{
    [Fact]
    public void Cards_CycleThroughEveryNonExtraTexture_AndDrawTheOtherPrimitives()
    {
        var table = AssetPathTests.LoadTable();
        var smoke = new SmokeScreen(table);
        var list = new StepDrawList();
        var shown = new List<string>();

        for (var step = 0; step < SmokeScreen.StepsPerCard * table.Images.Count; step++)
        {
            list.Clear();
            smoke.Step(list);
            if (step % SmokeScreen.StepsPerCard == 0)
            {
                shown.Add(Assert.IsType<ImageRequest>(list.Requests[1]).Tex);
                Assert.IsType<FillRectangleRequest>(list.Requests[0]);
                Assert.Equal(4, list.Requests.OfType<FrameRequest>().Count());
                Assert.Single(list.Requests.OfType<LineRequest>());
                Assert.Single(list.Requests.OfType<GradientEllipseRequest>());
            }
        }

        Assert.Equal(table.Images.Select(i => TextureTable.YakName(i.Png)), shown);
        Assert.Equal(0, smoke.CardIndex);

        // Every recorded request replays through the batch (all names resolve).
        var batch = new SpriteBatch(table);
        list.ReplayInto(batch);
        Assert.Equal(list.Requests.Count, batch.Flush().Count);
    }
}
