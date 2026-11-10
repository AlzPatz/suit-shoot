namespace SuitShoot.Tests;

/// <summary>
/// Q2 guard: the game sources (namespace SuitShoot.Game, src/SuitShoot/Game) hold no per-spawn timer and no
/// stopwatch-style clock; game time comes only from StepTime. Comments are scanned too.
/// </summary>
public class GameSourcesTests
{
    private static readonly string[] Forbidden = ["suitTimer", "Stopwatch"];

    [Fact]
    public void GameSources_NameNoSuitTimerOrStopwatch()
    {
        var folder = Path.Combine(RepoRoot.Find(), "src", "SuitShoot", "Game");
        var files = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f =>
            {
                var parts = Path.GetRelativePath(folder, f).Split(Path.DirectorySeparatorChar);
                return !parts.Contains("bin") && !parts.Contains("obj");
            })
            .ToList();

        var names = files.Select(Path.GetFileName).ToList();
        Assert.Contains("NastySuit.cs", names);
        Assert.Contains("Bullet.cs", names);
        Assert.Contains("Pools.cs", names);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            foreach (var token in Forbidden)
            {
                Assert.False(text.Contains(token, StringComparison.Ordinal), $"{file} contains {token}");
            }
        }
    }
}
