using SuitShoot.Game;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="FastRandom"/> (FastRandom.cs, the 2009 RNG) against an independent xorshift written here from the
/// algorithm: x = seed, y = 842502087, z = 3579807591, w = 273326509; t = x ^ (x &lt;&lt; 11); x = y; y = z; z = w;
/// w = (w ^ (w &gt;&gt; 19)) ^ (t ^ (t &gt;&gt; 8)).
/// </summary>
public class FastRandomTests
{
    /// <summary>A test-local xorshift128 producing the raw w stream.</summary>
    private sealed class Xorshift(int seed)
    {
        private uint _x = (uint)seed, _y = 842502087, _z = 3579807591, _w = 273326509;

        public uint NextW()
        {
            var t = _x ^ (_x << 11);
            _x = _y;
            _y = _z;
            _z = _w;
            _w = (_w ^ (_w >> 19)) ^ (t ^ (t >> 8));
            return _w;
        }
    }

    [Fact]
    public void Next_Seed42_FirstFiveMatchTheXorshift()
    {
        var reference = new Xorshift(42);
        var expected = new List<int>();
        while (expected.Count < 5)
        {
            var v = reference.NextW() & 0x7FFFFFFF;
            if (v == 0x7FFFFFFF) continue; // Next() draws again on int.MaxValue
            expected.Add((int)v);
        }

        var rng = new FastRandom(42);
        var actual = Enumerable.Range(0, 5).Select(_ => rng.Next()).ToList();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void NextDouble_Seed42_FirstThreeMatchTheXorshift()
    {
        var reference = new Xorshift(42);
        var unit = 1.0 / ((double)int.MaxValue + 1.0);
        var expected = Enumerable.Range(0, 3).Select(_ => unit * (int)(0x7FFFFFFF & reference.NextW())).ToList();

        var rng = new FastRandom(42);
        var actual = Enumerable.Range(0, 3).Select(_ => rng.NextDouble()).ToList();

        Assert.Equal(expected, actual);
        Assert.All(actual, d => Assert.True(d >= 0.0 && d < 1.0, $"{d}"));
    }

    [Theory]
    [InlineData(-5, 7)]
    [InlineData(3, 4)]
    [InlineData(0, 300)]
    public void NextLowerUpper_StaysInRange(int lowerBound, int upperBound)
    {
        var rng = new FastRandom(42);
        for (var i = 0; i < 10000; i++)
        {
            var v = rng.Next(lowerBound, upperBound);
            Assert.True(v >= lowerBound && v < upperBound, $"draw {i}: {v} not in [{lowerBound}, {upperBound})");
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(360)]
    public void NextUpper_NeverReturnsUpperBound(int upperBound)
    {
        var rng = new FastRandom(42);
        for (var i = 0; i < 10000; i++)
        {
            var v = rng.Next(upperBound);
            Assert.True(v >= 0 && v < upperBound, $"draw {i}: {v} not in [0, {upperBound})");
        }
    }

    [Fact]
    public void SameSeed_GivesTheSameSequence()
    {
        var a = new FastRandom(42);
        var b = new FastRandom(42);
        for (var i = 0; i < 1000; i++)
        {
            Assert.Equal(a.Next(), b.Next());
            Assert.Equal(a.NextDouble(), b.NextDouble());
            Assert.Equal(a.Next(-5, 7), b.Next(-5, 7));
        }
    }

    [Fact]
    public void Reinitialise_RestartsTheSequence()
    {
        var rng = new FastRandom(42);
        var first = Enumerable.Range(0, 5).Select(_ => rng.Next()).ToList();
        rng.Reinitialise(42);
        var again = Enumerable.Range(0, 5).Select(_ => rng.Next()).ToList();

        Assert.Equal(first, again);
    }
}
