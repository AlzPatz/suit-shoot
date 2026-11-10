namespace SuitShoot.Flow;

/// <summary>
/// Holds the current screen and switches between screens. <see cref="Start"/> enters the first of the start list; a
/// <see cref="ChangeTo"/> may name any screen, in the start list or not (a screen made on demand, e.g. a fresh one for
/// each round). A change takes effect after the current step, and the new screen's first Update is the next step
/// (<see cref="Step"/> enforces this order).
/// </summary>
public sealed class ScreenManager<TStep>
{
    private IScreen<TStep> _current;
    private IScreen<TStep>? _pending;

    public ScreenManager(IReadOnlyList<IScreen<TStep>> screens)
    {
        ArgumentNullException.ThrowIfNull(screens);
        if (screens.Count == 0)
        {
            throw new ArgumentException("At least one screen is required.", nameof(screens));
        }

        Screens = screens;
        _current = screens[0];
    }

    /// <summary>The start list: <see cref="Start"/> enters its first screen.</summary>
    public IReadOnlyList<IScreen<TStep>> Screens { get; }

    public IScreen<TStep> Current => _current;

    public bool Started { get; private set; }

    /// <summary>Enters the first screen of the start list.</summary>
    public void Start()
    {
        _current = Screens[0];
        Started = true;
        _current.Enter();
    }

    /// <summary>
    /// One logic step: the current screen's Update, then any change it asked for. A screen entered here gets its
    /// first Update on the next step.
    /// </summary>
    public void Step(TStep step)
    {
        _current.Update(step);
        ApplyPendingChange();
    }

    /// <summary>
    /// Asks for a screen change. Deferred: nothing changes until <see cref="ApplyPendingChange"/>, which
    /// <see cref="Step"/> calls after the Update. A second call in the same step replaces the first.
    /// <paramref name="next"/> may be any screen, in <see cref="Screens"/> or not.
    /// </summary>
    public void ChangeTo(IScreen<TStep> next)
    {
        ArgumentNullException.ThrowIfNull(next);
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
        _current.Exit();
        _current = next;
        _current.Enter();
        return true;
    }
}
