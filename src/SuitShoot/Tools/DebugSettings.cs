using System.Collections;

namespace SuitShoot.Tools;

/// <summary>
/// Debug switch from the environment: SUITSHOOT_DEBUG=1 only shows the 2009 FPS counter in the top bar
/// (frmSuitShoot.cs:5879). The 2009 debug keys are removed (decision 2026-11-28). Only the value <c>1</c> (surrounding
/// whitespace ignored) is on; unset, empty, <c>0</c> or anything else is off.
/// </summary>
public sealed class DebugSettings
{
    public const string Key = "SUITSHOOT_DEBUG";

    public static readonly DebugSettings Off = new();

    public bool Enabled { get; init; }

    public static DebugSettings FromEnvironment() => Parse(Environment.GetEnvironmentVariables());

    public static DebugSettings Parse(IDictionary env) =>
        (env[Key] as string)?.Trim() == "1" ? new DebugSettings { Enabled = true } : Off;
}
