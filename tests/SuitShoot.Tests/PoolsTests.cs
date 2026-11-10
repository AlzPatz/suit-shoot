using SuitShoot.Game;
using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Tests;

/// <summary>
/// The fixed pools against the 2009 add guard (frmSuitShoot.cs:4022/:4055, :3007-3011, :6535) and UpdateArrays'
/// compaction (frmSuitShoot.cs:4573-4616, :4622-4640, :4645-4711).
/// </summary>
public class PoolsTests
{
    private static NastySuit Suit(double x) =>
        new(DIAMONDS, x, 0, 0, 50, StageTable.SetUpGameProperties()[0], false, new FastRandom(1));

    [Fact]
    public void GamePools_HaveThe2009Capacities()
    {
        var pools = new GamePools();
        Assert.Equal(700, pools.Enemies.Capacity); // frmSuitShoot.cs:67
        Assert.Equal(300, pools.PlayerBullets.Capacity); // frmSuitShoot.cs:68
        Assert.Equal(100, pools.EnemyBullets.Capacity); // frmSuitShoot.cs:69
        Assert.Equal(0, pools.Enemies.Count);
        Assert.Equal(0, pools.PlayerBullets.Count);
        Assert.Equal(0, pools.EnemyBullets.Count);
    }

    [Fact]
    public void Enemies_The701stIsIgnored_CountAndEntriesUnchanged()
    {
        var pools = new GamePools();
        var added = new List<NastySuit>();
        for (var i = 0; i < MAXnumberOfEnemies; i++)
        {
            var s = Suit(i);
            added.Add(s);
            Assert.True(pools.Enemies.Add(s));
        }

        Assert.Equal(700, pools.Enemies.Count);

        var extra = Suit(-1);
        var stored = pools.Enemies.Add(extra); // must not throw (frmSuitShoot.cs:4022 skips the store)
        Assert.False(stored);
        Assert.Equal(700, pools.Enemies.Count);
        for (var i = 0; i < MAXnumberOfEnemies; i++)
        {
            Assert.Same(added[i], pools.Enemies[i]);
        }
    }

    [Fact]
    public void Enemies_CompactKeepsTheLivingInOrder()
    {
        var pool = new GamePools().Enemies;
        var a = Suit(1);
        var b = Suit(2);
        var c = Suit(3);
        var d = Suit(4);
        var e = Suit(5);
        foreach (var s in new[] { a, b, c, d, e }) pool.Add(s);
        b.ISALIVE = false;
        b.ISDEAD = true;
        d.ISALIVE = false;
        d.ISDEAD = true;

        pool.Compact();

        Assert.Equal(3, pool.Count);
        Assert.Same(a, pool[0]);
        Assert.Same(c, pool[1]);
        Assert.Same(e, pool[2]);
        Assert.Null(pool[3]);
        Assert.Null(pool[4]);
    }

    [Fact]
    public void Bullets_CompactKeepsTheLivingInOrder_BothPools()
    {
        var pools = new GamePools();
        foreach (var pool in new[] { pools.PlayerBullets, pools.EnemyBullets })
        {
            var bullets = Enumerable.Range(0, 5).Select(i => new Bullet(i, i, 0, 0, RED)).ToArray();
            foreach (var bl in bullets) pool.Add(bl);
            bullets[1].Alive = false;
            bullets[3].Alive = false;

            pool.Compact();

            Assert.Equal(3, pool.Count);
            Assert.Same(bullets[0], pool[0]);
            Assert.Same(bullets[2], pool[1]);
            Assert.Same(bullets[4], pool[2]);
            Assert.Null(pool[3]);
            Assert.Null(pool[4]);
        }
    }

    [Fact]
    public void Compact_ShrinkingDeadPassBound_LeavesALateDeadEntryForTheNextCall()
    {
        // frmSuitShoot.cs:4622-4630: the dead pass tests k < numPBullets while numPBullets drops, so with three dead
        // entries the third is not reached; the fill pass moves it to slot 0 and the next UpdateArrays removes it.
        var pool = new GamePools().PlayerBullets;
        var bullets = Enumerable.Range(0, 3).Select(i => new Bullet(i, i, 0, 0, BLUE) { Alive = false }).ToArray();
        foreach (var bl in bullets) pool.Add(bl);

        pool.Compact();
        Assert.Equal(1, pool.Count);
        Assert.Same(bullets[2], pool[0]);
        Assert.Null(pool[1]);
        Assert.Null(pool[2]);

        pool.Compact();
        Assert.Equal(0, pool.Count);
        Assert.Null(pool[0]);
    }

    [Fact]
    public void Clear_ZeroesTheCountAndEverySlot()
    {
        var pools = new GamePools();
        pools.Enemies.Add(Suit(1));
        pools.PlayerBullets.Add(new Bullet(0, 0, 0, 0, BLUE));
        pools.EnemyBullets.Add(new Bullet(0, 0, 0, 0, RED));

        pools.Enemies.Clear();
        pools.PlayerBullets.Clear();
        pools.EnemyBullets.Clear();

        Assert.Equal(0, pools.Enemies.Count);
        Assert.Equal(0, pools.PlayerBullets.Count);
        Assert.Equal(0, pools.EnemyBullets.Count);
        Assert.Null(pools.Enemies[0]);
        Assert.Null(pools.PlayerBullets[0]);
        Assert.Null(pools.EnemyBullets[0]);
    }
}
