using System.Collections;

namespace SuitShoot.Tools;

/// <summary>
/// Window behaviour from the environment. A check run (any of SUITSHOOT_SHOT_DIR, SUITSHOOT_SHOT_TICKS,
/// SUITSHOOT_SHOT_EXIT, SUITSHOOT_INPUT_SCRIPT or SUITSHOOT_AUTOCLICK_TICKS set to a non-empty value) is
/// <see cref="CheckMode"/>: the window keeps its 300×510 (1×) start size and the fullscreen keys are off.
/// </summary>
public sealed class WindowSettings
{
    public static readonly WindowSettings Normal = new();

    public bool CheckMode { get; init; }

    public static WindowSettings FromEnvironment() => Parse(Environment.GetEnvironmentVariables());

    public static WindowSettings Parse(IDictionary env)
    {
        var keys = new[]
        {
            CaptureSettings.DirKey,
            CaptureSettings.TicksKey,
            CaptureSettings.ExitKey,
            InputScriptSettings.Key,
            AutoclickSettings.TicksKey,
        };

        return keys.Any(k => !string.IsNullOrEmpty(env[k] as string)) ? new WindowSettings { CheckMode = true } : Normal;
    }
}
