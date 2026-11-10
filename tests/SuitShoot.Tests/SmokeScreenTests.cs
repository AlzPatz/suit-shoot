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

                // One line per font file, after the primitives.
                var strings = list.Requests.OfType<StringRequest>().ToList();
                Assert.Equal(8, strings.Count);
                Assert.Equal(
                    GameFonts.All.Select(f => f.Name).Order(StringComparer.Ordinal),
                    strings.Select(s => GameFonts.FileFor(s.Font)).Order(StringComparer.Ordinal));
                Assert.All(list.Requests.Skip(list.Requests.Count - 8), r => Assert.IsType<StringRequest>(r));
            }
        }

        Assert.Equal(table.Images.Select(i => TextureTable.YakName(i.Png)), shown);
        Assert.Equal(0, smoke.CardIndex);

        // Every recorded request replays through the batch (all names resolve): one item per primitive, one quad per
        // character of each string.
        var batch = new SpriteBatch(table, GameFonts.Load(AppContext.BaseDirectory));
        list.ReplayInto(batch);
        var expected = list.Requests.Count(r => r is not StringRequest)
            + list.Requests.OfType<StringRequest>().Sum(s => s.Text.Length);
        Assert.Equal(expected, batch.Flush().Count);
    }
}
