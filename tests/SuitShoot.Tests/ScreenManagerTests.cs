using SuitShoot.Flow;

namespace SuitShoot.Tests;

public class ScreenManagerTests
{
    /// <summary>Logs Enter/Update/Exit; the step payload is the step number. <see cref="OnUpdate"/> runs inside Update.</summary>
    private sealed class RecordingScreen(string name, List<string> log) : IScreen<int>
    {
        public string Name { get; } = name;

        public Action<int>? OnUpdate { get; set; }

        public void Enter() => log.Add($"Enter:{Name}");

        public void Update(int step)
        {
            log.Add($"Update:{Name}@{step}");
            OnUpdate?.Invoke(step);
        }

        public void Exit() => log.Add($"Exit:{Name}");
    }

    [Fact]
    public void Constructor_RejectsNullOrEmpty()
    {
        Assert.Throws<ArgumentNullException>(() => new ScreenManager<int>(null!));
        Assert.Throws<ArgumentException>(() => new ScreenManager<int>(Array.Empty<IScreen<int>>()));
    }

    [Fact]
    public void Start_EntersFirstScreen()
    {
        var log = new List<string>();
        var screens = new ScreenManager<int>([new RecordingScreen("A", log), new RecordingScreen("B", log)]);

        Assert.False(screens.Started);
        screens.Start();

        Assert.True(screens.Started);
        Assert.Equal("A", screens.Current.Name);
        Assert.Equal(new[] { "Enter:A" }, log);
    }

    [Fact]
    public void ChangeTo_IsDeferredUntilApplied()
    {
        var log = new List<string>();
        var a = new RecordingScreen("A", log);
        var b = new RecordingScreen("B", log);
        var c = new RecordingScreen("C", log);
        var screens = new ScreenManager<int>([a, b, c]);
        screens.Start();
        log.Clear();

        Assert.False(screens.ApplyPendingChange());

        screens.ChangeTo(b);
        screens.ChangeTo(c); // replaces the pending B
        Assert.Same(a, screens.Current);
        Assert.Empty(log);

        Assert.True(screens.ApplyPendingChange());
        Assert.Same(c, screens.Current);
        Assert.Equal(new[] { "Exit:A", "Enter:C" }, log);

        Assert.False(screens.ApplyPendingChange());
    }

    [Fact]
    public void ChangeTo_ScreenOutsideTheStartList_BecomesCurrentWhenApplied()
    {
        var log = new List<string>();
        var a = new RecordingScreen("A", log);
        var screens = new ScreenManager<int>([a]);
        screens.Start();
        log.Clear();

        // A screen made on demand (a fresh game for a retry, a fresh title on quit) is accepted.
        var x = new RecordingScreen("X", log);
        screens.ChangeTo(x);
        Assert.Same(a, screens.Current); // deferred
        Assert.Empty(log);

        Assert.True(screens.ApplyPendingChange());
        Assert.Same(x, screens.Current);
        Assert.Equal(new[] { "Exit:A", "Enter:X" }, log);

        // And on to another new one, then back to a start-list screen.
        var y = new RecordingScreen("Y", log);
        screens.ChangeTo(y);
        Assert.True(screens.ApplyPendingChange());
        Assert.Same(y, screens.Current);
        screens.ChangeTo(a);
        Assert.True(screens.ApplyPendingChange());
        Assert.Same(a, screens.Current);
        Assert.Equal(new[] { "Exit:A", "Enter:X", "Exit:X", "Enter:Y", "Exit:Y", "Enter:A" }, log);
        Assert.Same(a, Assert.Single(screens.Screens)); // the start list is unchanged
    }

    [Fact]
    public void ChangeTo_Null_Throws()
    {
        var log = new List<string>();
        var screens = new ScreenManager<int>([new RecordingScreen("A", log)]);
        screens.Start();

        Assert.Throws<ArgumentNullException>(() => screens.ChangeTo(null!));
    }

    [Fact]
    public void ChangeTo_AppliesAfterTheStep_NewScreenFirstUpdatesNextStep()
    {
        var log = new List<string>();
        var a = new RecordingScreen("A", log);
        var b = new RecordingScreen("B", log);
        var screens = new ScreenManager<int>([a, b]);
        IScreen<int>? currentRightAfterChangeTo = null;
        a.OnUpdate = step =>
        {
            if (step == 1)
            {
                screens.ChangeTo(b);
                currentRightAfterChangeTo = screens.Current;
            }
        };
        screens.Start();

        screens.Step(1);
        Assert.Same(a, currentRightAfterChangeTo);
        Assert.Same(b, screens.Current);
        screens.Step(2);
        screens.Step(3);

        Assert.Equal(
            new[] { "Enter:A", "Update:A@1", "Exit:A", "Enter:B", "Update:B@2", "Update:B@3" },
            log);
    }
}
