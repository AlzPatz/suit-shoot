using System.Text.Json;

namespace SuitShoot.Tests;

/// <summary>
/// The restored package graph, read from <c>obj/project.assets.json</c>: every Yak2D package resolves at exactly
/// 1.2.5 (NuGet reads <c>Version="1.2.5"</c> as "1.2.5 or later"), Yak2D's image loader StbImageSharp is there, and
/// no ImageSharp library is.
/// </summary>
public class ImageLoaderTests
{
    [Fact]
    public void AppProjectAssets_PinYak2D123_AndHoldNoImageSharp()
    {
        var libraries = ReadLibraries(Path.Combine(RepoRoot.Find(), "src", "SuitShoot", "obj", "project.assets.json"));

        AssertYak2DPinned(libraries);
        Assert.Contains(libraries, l => l.StartsWith("StbImageSharp/", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(libraries, IsImageSharp);
    }

    [Fact]
    public void TestProjectAssets_PinYak2D123_AndHoldNoImageSharp()
    {
        var libraries = ReadLibraries(Path.Combine(RepoRoot.Find(), "tests", "SuitShoot.Tests", "obj", "project.assets.json"));

        AssertYak2DPinned(libraries);
        Assert.DoesNotContain(libraries, IsImageSharp);
    }

    private const string Yak2DVersion = "1.2.5";

    private static readonly string[] Yak2DPackages =
    [
        "Yak2D", "Yak2D.Api", "Yak2D.Core", "Yak2D.Font", "Yak2D.Graphics",
        "Yak2D.Input", "Yak2D.Internal", "Yak2D.Surface", "Yak2D.Utility",
    ];

    // Each of the nine packages resolves at exactly 1.2.5, and no Yak2D or Yak2D.* library resolves at any other version.
    private static void AssertYak2DPinned(string[] libraries)
    {
        foreach (var id in Yak2DPackages)
        {
            Assert.Contains($"{id}/{Yak2DVersion}", libraries);
        }

        var drifted = libraries.Where(l =>
        {
            var parts = l.Split('/');
            var isYak2D = parts[0].Equals("Yak2D", StringComparison.OrdinalIgnoreCase)
                || parts[0].StartsWith("Yak2D.", StringComparison.OrdinalIgnoreCase);
            return isYak2D && (parts.Length < 2 || parts[1] != Yak2DVersion);
        }).ToList();
        Assert.Empty(drifted);
    }

    // SixLabors.ImageSharp itself, or any "<x>.ImageSharp" bridge such as NeoVeldrid.ImageSharp.
    // StbImageSharp has no dot before "ImageSharp" and is the expected loader.
    private static bool IsImageSharp(string library)
    {
        var id = library.Split('/')[0];
        return id.StartsWith("SixLabors.ImageSharp", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith(".ImageSharp", StringComparison.OrdinalIgnoreCase);
    }

    private static string[] ReadLibraries(string assetsPath)
    {
        Assert.True(File.Exists(assetsPath), $"missing restore output: {assetsPath}");
        using var doc = JsonDocument.Parse(File.ReadAllText(assetsPath));
        return doc.RootElement.GetProperty("libraries").EnumerateObject().Select(p => p.Name).ToArray();
    }
}
