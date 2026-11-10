using System.Collections;
using System.Numerics;
using SuitShoot.Engine;
using SuitShoot.Tools;

namespace SuitShoot.Tests;

public class InputScriptSettingsTests
{
    private static InputScriptSettings Parse(string? value)
    {
        var env = new Hashtable();
        if (value is not null)
        {
            env[InputScriptSettings.Key] = value;
        }

        return InputScriptSettings.Parse(env);
    }

    private static readonly FrameInput RealMouse =
        new(false, false, false, false, false, false, new Vector2(10f, 20f), MouseOverWindow: false);

    [Fact]
    public void Key_IsSuitShootInputScript() => Assert.Equal("SUITSHOOT_INPUT_SCRIPT", InputScriptSettings.Key);

    [Fact]
    public void Parse_DocumentedExample()
    {
        var s = Parse("91:move=150/400,100:press,160:release");

        Assert.Equal(
            new[]
            {
                new InputScriptEvent(91, InputScriptKind.Move, new Vector2(150f, 400f)),
                new InputScriptEvent(100, InputScriptKind.Press, Vector2.Zero),
                new InputScriptEvent(160, InputScriptKind.Release, Vector2.Zero),
            },
            s.Events);
    }

    [Fact]
    public void Parse_BadEntriesIgnored_OrderedByTick_SameTickKeepsListedOrder()
    {
        var s = Parse(" 20:release , ,x:press,-3:press,5:jump,6:move=1,7:move=a/2,8:move=1/2/3,9:,:press,10:press," +
                      "10:release,4:move=1.5/2.25");

        Assert.Equal(
            new[]
            {
                new InputScriptEvent(4, InputScriptKind.Move, new Vector2(1.5f, 2.25f)),
                new InputScriptEvent(10, InputScriptKind.Press, Vector2.Zero),
                new InputScriptEvent(10, InputScriptKind.Release, Vector2.Zero),
                new InputScriptEvent(20, InputScriptKind.Release, Vector2.Zero),
            },
            s.Events);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UnsetOrBlank_IsNone(string? value)
    {
        var s = Parse(value);
        Assert.Same(InputScriptSettings.None, s);
        Assert.Empty(s.Events);
    }

    [Fact]
    public void Script_PressReleaseOnTheirStepsOnly_HeldBetween_PositionFromMove()
    {
        var input = new StepInput([], Parse("91:move=150/400,100:press,160:release").Events);

        for (var tick = 1; tick <= 300; tick++)
        {
            input.Frame(RealMouse);
            var s = input.Consume(tick);

            Assert.Equal(tick == 100, s.LeftPressed);
            Assert.Equal(tick == 160, s.LeftReleased);
            Assert.Equal(tick >= 100 && tick < 160, s.LeftHeld);
            if (tick < 91)
            {
                // Before the first move: the real mouse.
                Assert.Equal(new Vector2(10f, 20f), s.MousePosition);
                Assert.False(s.MouseOverWindow);
            }
            else
            {
                Assert.Equal(new Vector2(150f, 400f), s.MousePosition);
                Assert.True(s.MouseOverWindow);
            }
        }
    }

    [Fact]
    public void Script_BeforeMove_ReportsRealOverWindowFlag()
    {
        var input = new StepInput([], Parse("50:move=1/2").Events);
        input.Frame(RealMouse with { MouseOverWindow = true, MousePosition = new Vector2(5f, 6f) });
        var s = input.Consume(1);
        Assert.True(s.MouseOverWindow);
        Assert.Equal(new Vector2(5f, 6f), s.MousePosition);
    }

    [Fact]
    public void EmptyScript_ConsumeIdentical()
    {
        var plain = new StepInput([]);
        var scripted = new StepInput([], Parse(null).Events);
        for (var tick = 0; tick <= 400; tick++)
        {
            var frame = tick % 7 == 0
                ? new FrameInput(tick % 2 == 0, true, tick % 3 == 0, false, false, false, new Vector2(tick, 2f * tick), tick % 5 == 0)
                : RealMouse;
            plain.Frame(frame);
            scripted.Frame(frame);
            Assert.Equal(plain.Consume(tick), scripted.Consume(tick));
        }
    }

    [Fact]
    public void Autoclick_StillFiresAlongsideScript()
    {
        var autoclick = AutoclickSettings.Parse(new Hashtable { [AutoclickSettings.TicksKey] = "3" });
        var input = new StepInput(autoclick.Ticks, Parse("5:press").Events);

        for (var tick = 1; tick <= 6; tick++)
        {
            input.Frame(RealMouse);
            var s = input.Consume(tick);
            Assert.Equal(tick == 3, s.LeftReleased);
            Assert.Equal(tick == 5, s.LeftPressed);
            if (tick == 3)
            {
                Assert.Equal(StepInput.AutoclickPosition, s.MousePosition);
            }
        }
    }
}
