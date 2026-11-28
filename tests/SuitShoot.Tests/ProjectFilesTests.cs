using System.Text.RegularExpressions;

namespace SuitShoot.Tests;

/// <summary>
/// Repo-level rules: exact package pins, no RuntimeIdentifier, no ImageSharp, no nuget.config, the flow library never
/// references the game, and the README documents the check command and every SUITSHOOT_* switch.
/// </summary>
public class ProjectFilesTests
{
    private static readonly Regex PackageVersion =
        new("<PackageReference\\b[^>]*\\bVersion=\"([^\"]*)\"", RegexOptions.Compiled);

    private static readonly Regex PlainVersion = new("^[0-9]+\\.[0-9]+\\.[0-9]+$", RegexOptions.Compiled);

    private static readonly Regex SuitShootConstant = new("\"(SUITSHOOT_[A-Z0-9_]+)\"", RegexOptions.Compiled);

    private static readonly string[] AppPins =
    [
        "<PackageReference Include=\"Yak2D\" Version=\"1.3.2\" />",
        "<PackageReference Include=\"JAJ.Packages.MiniAudioEx\" Version=\"3.3.0\" />",
        "<PackageReference Include=\"Silk.NET.SDL\" Version=\"2.23.0\" />",
    ];

    private static readonly string[] TestPins =
    [
        "<PackageReference Include=\"xunit.v3\" Version=\"3.2.2\" />",
        "<PackageReference Include=\"xunit.runner.visualstudio\" Version=\"3.1.5\" />",
        "<PackageReference Include=\"Microsoft.NET.Test.Sdk\" Version=\"18.5.1\" />",
        "<PackageReference Include=\"StbImageSharp\" Version=\"2.30.16\" />",
    ];

    private static bool OutsideBuildFolders(string folder, string file)
    {
        var parts = Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar);
        return !parts.Contains("bin") && !parts.Contains("obj") && !parts.Contains(".git");
    }

    /// <summary>Files under <paramref name="folder"/> matching <paramref name="pattern"/>, skipping bin/, obj/ and .git/.</summary>
    private static IEnumerable<string> SourceFiles(string folder, string pattern) =>
        Directory.GetFiles(folder, pattern, SearchOption.AllDirectories).Where(f => OutsideBuildFolders(folder, f));

    private static List<string> AllProjects()
    {
        var root = RepoRoot.Find();
        return new[] { "src", "tests" }
            .SelectMany(d => SourceFiles(Path.Combine(root, d), "*.csproj"))
            .ToList();
    }

    private static string ReadProject(params string[] parts) =>
        File.ReadAllText(Path.Combine(new[] { RepoRoot.Find() }.Concat(parts).ToArray()));

    [Fact]
    public void Solution_ListsExactlyTheThreeProjects()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find(), "SuitShoot.slnx"));
        var listed = Regex.Matches(text, "<Project\\b[^>]*\\bPath=\"([^\"]*)\"").Select(m => m.Groups[1].Value).ToList();

        Assert.Equal(
            new[]
            {
                "src/SuitShoot.Flow/SuitShoot.Flow.csproj",
                "src/SuitShoot/SuitShoot.csproj",
                "tests/SuitShoot.Tests/SuitShoot.Tests.csproj",
            },
            listed.Order(StringComparer.Ordinal));
        Assert.Equal(3, AllProjects().Count);
    }

    [Fact]
    public void Projects_SetNoRuntimeIdentifier_AndPinPlainVersions()
    {
        var projects = AllProjects();
        Assert.NotEmpty(projects);

        var versions = 0;
        foreach (var project in projects)
        {
            var text = File.ReadAllText(project);
            foreach (var forbidden in new[] { "<RuntimeIdentifier", "<RuntimeIdentifiers", "<SelfContained" })
            {
                Assert.False(text.Contains(forbidden, StringComparison.Ordinal), $"{project} contains {forbidden}");
            }

            foreach (Match m in PackageVersion.Matches(text))
            {
                versions++;
                Assert.True(PlainVersion.IsMatch(m.Groups[1].Value), $"{project}: version '{m.Groups[1].Value}'");
            }
        }

        Assert.True(versions > 0, "no PackageReference versions found");
    }

    [Fact]
    public void AppProject_PinsExactPackages_AndBuildSettings()
    {
        var text = ReadProject("src", "SuitShoot", "SuitShoot.csproj");

        foreach (var pin in AppPins)
        {
            Assert.Contains(pin, text);
        }

        Assert.Equal(AppPins.Length, PackageVersion.Matches(text).Count);
        Assert.Contains("<TargetFramework>net10.0</TargetFramework>", text);
        Assert.Contains("<Nullable>enable</Nullable>", text);
        Assert.Contains("<ImplicitUsings>enable</ImplicitUsings>", text);
        Assert.Contains("<AllowUnsafeBlocks>true</AllowUnsafeBlocks>", text);
    }

    [Fact]
    public void TestProject_PinsExactPackages_AndOwnsItsEntryPoint()
    {
        var text = ReadProject("tests", "SuitShoot.Tests", "SuitShoot.Tests.csproj");

        foreach (var pin in TestPins)
        {
            Assert.Contains(pin, text);
        }

        Assert.Equal(TestPins.Length, PackageVersion.Matches(text).Count);
        Assert.Contains("<TargetFramework>net10.0</TargetFramework>", text);
        Assert.Contains("<GenerateProgramFile>false</GenerateProgramFile>", text);
        Assert.Contains("<OutputType>Exe</OutputType>", text);
    }

    [Fact]
    public void NoProject_NamesImageSharp_OtherThanStbImageSharp()
    {
        foreach (var project in AllProjects())
        {
            var text = File.ReadAllText(project).Replace("StbImageSharp", string.Empty, StringComparison.Ordinal);
            Assert.False(text.Contains("ImageSharp", StringComparison.OrdinalIgnoreCase), $"{project} names ImageSharp");
        }

        Assert.DoesNotContain("StbImageSharp", ReadProject("src", "SuitShoot", "SuitShoot.csproj"));
    }

    [Fact]
    public void Repo_HasNoNugetConfig()
    {
        var root = RepoRoot.Find();
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        var configs = Directory.EnumerateFiles(root, "*", options)
            .Where(f => OutsideBuildFolders(root, f))
            .Where(f => Path.GetFileName(f).Equals("nuget.config", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Empty(configs);
    }

    [Fact]
    public void FlowProject_ReferencesNoProject()
    {
        var text = ReadProject("src", "SuitShoot.Flow", "SuitShoot.Flow.csproj");

        Assert.DoesNotContain("<ProjectReference", text);
        Assert.False(Regex.IsMatch(text, "SuitShoot\\.csproj"), "SuitShoot.Flow.csproj names SuitShoot.csproj");

        // Its only package is the audio library, at the app's pin.
        Assert.Contains("<PackageReference Include=\"JAJ.Packages.MiniAudioEx\" Version=\"3.3.0\" />", text);
        Assert.Equal(1, Regex.Matches(text, "<PackageReference\\b").Count);
        Assert.Contains("<AllowUnsafeBlocks>true</AllowUnsafeBlocks>", text);
    }

    [Fact]
    public void FlowSources_NeverNameTheGame()
    {
        // Any SuitShoot.* namespace other than SuitShoot.Flow (e.g. SuitShoot.Game, SuitShoot.Engine, SuitShoot.Audio),
        // or a plain `using SuitShoot;`.
        var gameNamespace = new Regex("\\bSuitShoot\\.(?!Flow\\b)\\w");
        var usingGame = new Regex("^\\s*using\\s+SuitShoot\\s*;", RegexOptions.Multiline);
        var flow = Path.Combine(RepoRoot.Find(), "src", "SuitShoot.Flow");

        var sources = SourceFiles(flow, "*.cs").ToList();
        Assert.NotEmpty(sources);
        foreach (var file in sources)
        {
            var text = File.ReadAllText(file);
            Assert.False(gameNamespace.IsMatch(text), $"{file} names a game namespace: {gameNamespace.Match(text).Value}");
            Assert.False(usingGame.IsMatch(text), $"{file} has `using SuitShoot;`");
        }
    }

    [Fact]
    public void Readme_HoldsCheckCommandAndEverySuitShootSwitch()
    {
        var root = RepoRoot.Find();
        var readme = File.ReadAllText(Path.Combine(root, "docs", "DEVELOPING.md"));

        foreach (var required in new[]
                 {
                     "dotnet test SuitShoot.slnx -p:NuGetAudit=false",
                     "dotnet run --project src/SuitShoot",
                     // How the high-score name is typed (P3c: key-down mapping, not a text-input event).
                     "## Porting notes",
                     "key-down mapping",
                 })
        {
            Assert.True(readme.Contains(required, StringComparison.Ordinal), $"docs/DEVELOPING.md lacks '{required}'");
        }

        var switches = SourceFiles(Path.Combine(root, "src"), "*.cs")
            .SelectMany(f => SuitShootConstant.Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value))
            .Distinct()
            .ToList();

        // The six switches this ticket defines; more may be added later, and each must then be documented too.
        foreach (var expected in new[]
                 {
                     "SUITSHOOT_SHOT_DIR", "SUITSHOOT_SHOT_TICKS", "SUITSHOOT_SHOT_EXIT",
                     "SUITSHOOT_AUTOCLICK_TICKS", "SUITSHOOT_INPUT_SCRIPT", "SUITSHOOT_DEBUG",
                 })
        {
            Assert.Contains(expected, switches);
        }

        var missing = switches.Where(s => !readme.Contains(s, StringComparison.Ordinal)).ToList();
        Assert.Empty(missing);
    }

    [Fact]
    public void AppProject_SetsVersion100()
    {
        Assert.Contains("<Version>1.0.0</Version>", ReadProject("src", "SuitShoot", "SuitShoot.csproj"));
    }

    [Fact]
    public void Gitignore_HoldsDist()
    {
        var lines = File.ReadAllLines(Path.Combine(RepoRoot.Find(), ".gitignore")).Select(l => l.Trim());
        Assert.Contains("dist/", lines);
    }

    [Fact]
    public void Readme_HasReleaseSections()
    {
        var readme = File.ReadAllText(Path.Combine(RepoRoot.Find(), "docs", "DEVELOPING.md"));
        var lines = readme.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd()).ToList();

        foreach (var heading in new[]
                 {
                     "## Controls", "## Environment variables", "## High scores", "## Install",
                     "## Credits and licences",
                 })
        {
            Assert.True(lines.Contains(heading), $"docs/DEVELOPING.md lacks the heading '{heading}'");
        }

        foreach (var required in new[]
                 {
                     "bash packaging/publish.sh", "install-desktop.sh", "--uninstall", "dotnet-runtime-10.0", "HScore.ppp",
                     "assets/fonts/licences/",
                 })
        {
            Assert.True(readme.Contains(required, StringComparison.Ordinal), $"docs/DEVELOPING.md lacks '{required}'");
        }
    }
}
