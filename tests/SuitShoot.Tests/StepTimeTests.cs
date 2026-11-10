using SuitShoot.Engine;

namespace SuitShoot.Tests;

/// <summary><see cref="StepTime"/>: Ms = ⌊(n+1)·1000/60⌋ − ⌊n·1000/60⌋, 16 or 17, 60 steps = 1000 ms; Seconds = 1/60.</summary>
public class StepTimeTests
{
    [Fact]
    public void Ms_OverSteps0To59_SumsTo1000()
    {
        Assert.Equal(1000, Enumerable.Range(0, 60).Sum(n => new StepTime(n).Ms));
    }

    [Fact]
    public void Ms_IsAlways16Or17()
    {
        for (var n = 0; n < 600; n++)
        {
            var ms = new StepTime(n).Ms;
            Assert.True(ms == 16 || ms == 17, $"step {n}: {ms} ms");
        }
    }

    [Theory]
    [InlineData(7)]
    [InlineData(59)]
    [InlineData(123)]
    [InlineData(100_000)]
    public void Ms_AnySixtyConsecutiveSteps_SumTo1000(int first)
    {
        Assert.Equal(1000, Enumerable.Range(first, 60).Sum(n => new StepTime(n).Ms));
    }

    [Fact]
    public void Ms_MatchesTheFloorFormula()
    {
        // The first steps by hand: ⌊1000/60⌋ = 16, ⌊2000/60⌋ = 33, ⌊3000/60⌋ = 50.
        Assert.Equal(16, new StepTime(0).Ms);
        Assert.Equal(17, new StepTime(1).Ms);
        Assert.Equal(17, new StepTime(2).Ms);
        for (var n = 0; n < 600; n++)
        {
            var expected = (int)(Math.Floor((n + 1) * 1000.0 / 60.0) - Math.Floor(n * 1000.0 / 60.0));
            Assert.Equal(expected, new StepTime(n).Ms);
        }
    }

    [Fact]
    public void Seconds_IsOneSixtieth()
    {
        Assert.Equal(1.0 / 60, StepTime.Seconds);
    }
}
