namespace SuitShoot.Flow;

/// <summary>
/// Holds the ordered screens and switches between them. A <see cref="ChangeTo"/> takes effect after the current
/// step, and the new screen's first Update is the next step (<see cref="Step"/> enforces this order).
/// </summary>
public sealed class ScreenManager<TStep>
{
    private int _index;
    private IScreen<TStep>? _pending;

    public ScreenManager(IReadOnlyList<IScreen<TStep>> screens)
    {
        ArgumentNullException.ThrowIfNull(screens);
        if (screens.Count == 0)
        {
            throw new ArgumentException("At least one screen is required.", nameof(screens));
        }

        Screens = screens;
    }

    public IReadOnlyList<IScreen<TStep>> Screens { get; }

    public IScreen<TStep> Current => Screens[_index];

    public bool Started { get; private set; }

    /// <summary>Enters the first screen.</summary>
    public void Start()
    {
        _index = 0;
        Started = true;
        Current.Enter();
    }

    /// <summary>
    /// One logic step: the current screen's Update, then any change it asked for. A screen entered here gets its
    /// first Update on the next step.
    /// </summary>
    public void Step(TStep step)
    {
        Current.Update(step);
        ApplyPendingChange();
    }

    /// <summary>
    /// Asks for a screen change. Deferred: nothing changes until <see cref="ApplyPendingChange"/>, which
    /// <see cref="Step"/> calls after the Update. A second call in the same step replaces the first.
    /// <paramref name="next"/> must be one of <see cref="Screens"/>.
    /// </summary>
    public void ChangeTo(IScreen<TStep> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        if (IndexOf(next) < 0)
        {
            throw new ArgumentException("The screen is not managed by this ScreenManager.", nameof(next));
        }

        _pending = next;
    }

    /// <summary>Applies a pending <see cref="ChangeTo"/>: exits the current screen, enters the new one. True if it did.</summary>
    public bool ApplyPendingChange()
    {
        if (_pending is null)
        {
            return false;
        }

        var next = _pending;
        _pending = null;
        Current.Exit();
        _index = IndexOf(next);
        Current.Enter();
        return true;
    }

    private int IndexOf(IScreen<TStep> screen)
    {
        for (var i = 0; i < Screens.Count; i++)
        {
            if (ReferenceEquals(Screens[i], screen))
            {
                return i;
            }
        }

        return -1;
    }
}
