using static SuitShoot.Game.GameConstants;

namespace SuitShoot.Game;

/// <summary>
/// A fixed array with the 2009 live count in front of it: EnemySuits/numEnemies, PlayerBullets/numPBullets and
/// EnemyBullets/numEBullets (frmSuitShoot.cs:410-412, sized at :965-967). Entries 0..Count−1 are the live ones.
/// </summary>
public sealed class EntityPool<T> where T : class
{
    private readonly T?[] items;
    private readonly Func<T, bool> isDead;

    public EntityPool(int capacity, Func<T, bool> isDead)
    {
        items = new T?[capacity];
        this.isDead = isDead;
    }

    /// <summary>The array size (MAXnumberOfEnemies / MaxnumberOfPbullets / MAXnumberOfEbullets).</summary>
    public int Capacity => items.Length;

    /// <summary>The 2009 counter (numEnemies / numPBullets / numEBullets).</summary>
    public int Count { get; private set; }

    /// <summary>The slot at <paramref name="i"/>; slots at Count and beyond are null after <see cref="Compact"/>.</summary>
    public T? this[int i] => items[i];

    /// <summary>
    /// The 2009 guard-then-store: <c>if (num &lt; MAX) { array[num] = new …; num++; }</c> (enemies frmSuitShoot.cs:4022,
    /// :4029, :4055; enemy bullets :3007-3011; player bullets :6535). At capacity the add is silently ignored: nothing
    /// is stored, the count stays and nothing throws. Returns whether the item was stored.
    /// </summary>
    public bool Add(T item)
    {
        if (Count < Capacity)
        {
            items[Count] = item;
            Count++;
            return true;
        }

        return false;
    }

    /// <summary>
    /// UpdateArrays' remove-and-reorder for one array, verbatim (enemies frmSuitShoot.cs:4573-4616, player bullets
    /// :4622-4630 and :4645-4677, enemy bullets :4632-4640 and :4679-4711). The dead pass's loop bound shrinks as the
    /// count drops, as in 2009, so a dead entry past the shrinking bound survives until the next call. The fill pass
    /// moves each later non-null entry down into the first hole, keeping the living entries in their original order.
    /// </summary>
    public void Compact()
    {
        //Generic COunt Variables
        int j; // frmSuitShoot.cs:4543
        int k; // frmSuitShoot.cs:4544
        bool boolTemp;
        int intTemp;

        //Check if Dead
        for (k = 0; k < Count; k++) // frmSuitShoot.cs:4573
        {
            if (isDead(items[k]!)) // frmSuitShoot.cs:4575 (EnemySuits[k].ISDEAD) / :4624, :4634 (!Alive)
            {
                //If dead remove
                items[k] = null; // frmSuitShoot.cs:4578
                Count--; // frmSuitShoot.cs:4579
            }
        }

        //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
        for (j = 0; j < Count; j++) // frmSuitShoot.cs:4584
        {
            boolTemp = false;
            do
            {
                if (items[j] != null) // frmSuitShoot.cs:4589
                {
                    boolTemp = true;
                }
                else
                {
                    intTemp = 1; // frmSuitShoot.cs:4595
                    //Now find one to fill
                    do
                    {
                        if (items[j + intTemp] != null) // frmSuitShoot.cs:4599
                        {
                            //Copy and make null
                            items[j] = items[j + intTemp]; // frmSuitShoot.cs:4602
                            items[j + intTemp] = null; // frmSuitShoot.cs:4603
                            boolTemp = true;
                        }
                        else
                        {
                            intTemp++; // frmSuitShoot.cs:4608
                        }

                    } while (!boolTemp); // frmSuitShoot.cs:4611
                }

            } while (!boolTemp); // frmSuitShoot.cs:4614

        }
    }

    /// <summary>ResetGameVariables' clear: null every slot, count 0 (frmSuitShoot.cs:1542-1560).</summary>
    public void Clear()
    {
        for (int i = 0; i < items.Length; i++)
        {
            items[i] = null;
        }

        Count = 0;
    }
}

/// <summary>
/// The four 2009 entity arrays (frmSuitShoot.cs:67-69, :965-967, and the power-ups :658-659). Only the array capacity
/// is applied here; the stage's MaxNumberOfEnemies guard (frmSuitShoot.cs:4022 and the formation cases) belongs to
/// spawning.
/// </summary>
public sealed class GamePools
{
    /// <summary>EnemySuits/numEnemies, 700 (frmSuitShoot.cs:67); dead when ISDEAD (frmSuitShoot.cs:4575).</summary>
    public EntityPool<NastySuit> Enemies { get; } = new(MAXnumberOfEnemies, s => s.ISDEAD);

    /// <summary>PlayerBullets/numPBullets, 300 (frmSuitShoot.cs:68); dead when !Alive (frmSuitShoot.cs:4624).</summary>
    public EntityPool<Bullet> PlayerBullets { get; } = new(MaxnumberOfPbullets, b => !b.Alive);

    /// <summary>EnemyBullets/numEBullets, 100 (frmSuitShoot.cs:69); dead when !Alive (frmSuitShoot.cs:4634).</summary>
    public EntityPool<Bullet> EnemyBullets { get; } = new(MAXnumberOfEbullets, b => !b.Alive);

    /// <summary>GAME_PowerUps/GAME_numPowerups, 4 (frmSuitShoot.cs:658-659, MaxNumPowerUps :656); dead when !Alive
    /// (frmSuitShoot.cs:4863).</summary>
    public EntityPool<PowerUp> PowerUps { get; } = new(MaxNumPowerUps, p => !p.Alive);
}
