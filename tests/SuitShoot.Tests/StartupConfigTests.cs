using SuitShoot.Engine;
using Yak2D;

namespace SuitShoot.Tests;

public class StartupConfigTests
{
    [Fact]
    public void UpdatePeriod_IsFixedSixtyHertz_AndTicksTheClockOncePerUpdate()
    {
        var config = SuitShootApp.CreateStartupConfig();

        Assert.Equal(UpdatePeriod.Fixed, config.UpdatePeriodType);
        Assert.True(
            Math.Abs(config.FixedOrSmallestUpdateTimeStepInSeconds - 1.0 / 60.0) <= 1e-6,
            $"FixedOrSmallestUpdateTimeStepInSeconds = {config.FixedOrSmallestUpdateTimeStepInSeconds}");
        Assert.False(config.ProcessFractionalUpdatesBeforeDraw);
        Assert.False(config.RequireAtleastOneUpdatePerDraw);
        Assert.True(config.SyncToVerticalBlank);
        Assert.Equal(1f, (float)config.FpsCalculationUpdatePeriod);

        // The dt yak2d passes to Update is this step; each one must be exactly one logic tick.
        var dt = (float)config.FixedOrSmallestUpdateTimeStepInSeconds;
        var clock = new FixedStepClock();
        var total = 0;
        for (var i = 0; i < 600; i++)
        {
            var steps = clock.Advance(dt);
            Assert.Equal(1, steps);
            total += steps;
        }

        Assert.Equal(600, total);
    }

    [Fact]
    public void Window_IsTitledSuitShoot_StartsAt300x510_AndIsResizable()
    {
        var config = SuitShootApp.CreateStartupConfig();

        Assert.Equal("Suit Shoot", config.WindowTitle);
        Assert.Equal("Suit Shoot", SuitShootApp.WindowTitle);
        // The start size is 1x (300x510); outside check runs CreateResources grows it to the default size.
        Assert.Equal(300, (int)config.WindowWidth);
        Assert.Equal(510, (int)config.WindowHeight);
        Assert.True(config.WindowIsResizable);
    }
}
