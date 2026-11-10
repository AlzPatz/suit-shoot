namespace SuitShoot.Engine;

/// <summary>
/// The fixed 60 Hz step loop, without yak2d (Q1). The 2009 <c>GameLoop()</c> (frmSuitShoot.cs:1666-2078) was an
/// uncapped <c>Application.DoEvents</c> busy loop whose logic advanced by each pass's measured time; here the logic
/// runs in whole 1/60 s steps, each given its <see cref="StepTime"/>.
/// Per step: the step's input, then <paramref name="step"/>, then the tick.
/// <paramref name="holdSteps"/> (frame capture) is asked before every step; while it returns true no further step
/// runs, and the clock's remaining steps for that frame are dropped. Null (the default) never holds.
/// </summary>
public sealed class GameLoop(
    StepInput input,
    Action<StepInputState, StepTime> step,
    Action<int>? onTick = null,
    Func<bool>? holdSteps = null)
{
    private readonly FixedStepClock _clock = new();

    /// <summary>Completed fixed steps; tick N is the state after N steps.</summary>
    public int Tick { get; private set; }

    /// <summary>Feeds one engine frame and runs the whole steps it makes. Returns the number of steps run.</summary>
    public int Frame(float dtSeconds, FrameInput frameInput)
    {
        input.Frame(frameInput);
        var steps = _clock.Advance(dtSeconds);
        for (var i = 0; i < steps; i++)
        {
            if (holdSteps is not null && holdSteps())
            {
                // The listed tick's state stays on screen until its frame has been rendered.
                return i;
            }

            // The step is numbered by the tick it completes; its StepTime is zero-based (step N-1 completes tick N).
            var state = input.Consume(Tick + 1);
            step(state, new StepTime(Tick));
            Tick++;
            onTick?.Invoke(Tick);
        }

        return steps;
    }
}
