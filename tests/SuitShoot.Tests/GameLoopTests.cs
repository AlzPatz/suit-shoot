using System.Numerics;
using SuitShoot.Engine;
using SuitShoot.Tools;

namespace SuitShoot.Tests;

public class GameLoopTests
{
    private const float OneStep = 1f / 60f;

    private static readonly FrameInput NoInput = new(false, false, false, false, false, false, Vector2.Zero);
    private static readonly FrameInput LeftRelease = new(false, true, false, false, false, false, Vector2.Zero);

    /// <summary>Records every step the loop runs: the tick it completes, its left release and its StepTime.</summary>
    private sealed class Recorder
    {
        private readonly Func<int> _tick;

        public Recorder(Func<int> tick) => _tick = tick;

        public List<(int Tick, bool LeftReleased, int Step)> Steps { get; } = [];

        /// <summary>The tick completed by the last step that ran (0 before any).</summary>
        public int LastStepTick => Steps.Count == 0 ? 0 : Steps[^1].Tick;

        // GameLoop.Tick is still the previous count while the step runs, so the step completes Tick + 1.
        public void Step(StepInputState state, StepTime time) => Steps.Add((_tick() + 1, state.LeftReleased, time.Step));
    }

    private static (GameLoop Loop, Recorder Recorder, List<int> Ticks) Build(
        Func<bool>? holdSteps = null, Action<int>? alsoOnTick = null)
    {
        GameLoop loop = null!;
        var recorder = new Recorder(() => loop.Tick);
        var ticks = new List<int>();
        loop = new GameLoop(
            new StepInput([]),
            recorder.Step,
            t =>
            {
                ticks.Add(t);
                alsoOnTick?.Invoke(t);
            },
            holdSteps);
        return (loop, recorder, ticks);
    }

    /// <summary>What FrameCapture.Rendering does: if a listed tick is pending, take it with the state on screen.</summary>
    private static void Render(Recorder recorder, CaptureSchedule schedule, List<(int[] Ticks, int ShownStep)> captured)
    {
        if (schedule.AwaitingRender)
        {
            captured.Add((schedule.TakePending(), recorder.LastStepTick));
        }
    }

    [Fact]
    public void ReleaseInZeroStepFrame_SeenOnceByNextStep()
    {
        var (loop, recorder, _) = Build();

        Assert.Equal(0, loop.Frame(0f, LeftRelease));
        Assert.Equal(1, loop.Frame(OneStep, NoInput));
        Assert.Equal(1, loop.Frame(OneStep, NoInput));

        Assert.Equal(new[] { true, false }, recorder.Steps.Select(s => s.LeftReleased));
    }

    [Fact]
    public void ReleaseInTwoStepFrame_OnlyFirstStepSeesIt()
    {
        var (loop, recorder, _) = Build();

        Assert.Equal(2, loop.Frame(2f / 60f, LeftRelease));

        Assert.Equal(new[] { true, false }, recorder.Steps.Select(s => s.LeftReleased));
    }

    [Fact]
    public void Tick_AdvancesByStepCount()
    {
        var (loop, recorder, ticks) = Build();

        var total = 0;
        foreach (var dt in new[] { 0f, OneStep, 0.1f, 0.005f, 0.03f })
        {
            total += loop.Frame(dt, NoInput);
            Assert.Equal(total, loop.Tick);
        }

        Assert.Equal(Enumerable.Range(1, total), ticks);
        Assert.Equal(total, recorder.Steps.Count);
    }

    [Fact]
    public void StepCompletingTickN_GetsStepTimeNMinusOne()
    {
        var (loop, recorder, _) = Build();

        foreach (var dt in new[] { OneStep, 2f / 60f, 0f, 0.1f, OneStep })
        {
            loop.Frame(dt, NoInput);
        }

        Assert.NotEmpty(recorder.Steps);
        Assert.All(recorder.Steps, s => Assert.Equal(s.Tick - 1, s.Step));
        Assert.Equal(Enumerable.Range(0, recorder.Steps.Count), recorder.Steps.Select(s => s.Step));
    }

    [Fact]
    public void CaptureOn_HoldsAtListedTickUntilRendered_CapturesThatTicksState()
    {
        var schedule = new CaptureSchedule([3, 5]);
        var (loop, recorder, _) = Build(() => schedule.AwaitingRender, schedule.OnTick);
        var captured = new List<(int[] Ticks, int ShownStep)>();

        // Every frame would run 2 steps.
        Assert.Equal(2, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(2, loop.Tick);
        Render(recorder, schedule, captured);
        Assert.Empty(captured);

        // Step 3 is listed: the second step of this frame is held back.
        Assert.Equal(1, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(3, loop.Tick);
        Assert.True(schedule.AwaitingRender);

        // No render yet (e.g. a slow or hidden window): no step runs.
        Assert.Equal(0, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(3, loop.Tick);

        Render(recorder, schedule, captured);
        Assert.False(schedule.AwaitingRender);

        // Steps 4 and 5; 5 is listed and is the frame's last step.
        Assert.Equal(2, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(5, loop.Tick);
        Assert.Equal(0, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(5, loop.Tick);
        Render(recorder, schedule, captured);

        Assert.Equal(2, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(7, loop.Tick);
        Render(recorder, schedule, captured);

        Assert.Equal(2, captured.Count);
        Assert.Equal(new[] { 3 }, captured[0].Ticks);
        Assert.Equal(3, captured[0].ShownStep);
        Assert.Equal(new[] { 5 }, captured[1].Ticks);
        Assert.Equal(5, captured[1].ShownStep);
    }

    [Fact]
    public void CaptureOff_SameFramesRunExactlyAsWithoutHold()
    {
        var dts = new[] { 2f / 60f, 2f / 60f, 0f, 2f / 60f, 0.1f, 0.005f, 0.03f, 2f / 60f };

        var (plain, _, plainTicks) = Build();
        var off = new CaptureSchedule([]);
        var (held, _, offTicks) = Build(() => off.AwaitingRender, off.OnTick);

        var plainSteps = dts.Select(dt => plain.Frame(dt, NoInput)).ToArray();
        var heldSteps = dts.Select(dt => held.Frame(dt, NoInput)).ToArray();

        Assert.Equal(new[] { 2, 2, 0, 2, 6, 0, 2, 2 }, plainSteps);
        Assert.Equal(plainSteps, heldSteps);
        Assert.Equal(plain.Tick, held.Tick);
        Assert.Equal(plainTicks, offTicks);
        Assert.False(off.AwaitingRender);
    }
}
