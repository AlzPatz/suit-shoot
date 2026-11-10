namespace SuitShoot.Tests;

/// <summary>The repo root: the folder holding SuitShoot.slnx above the test binaries.</summary>
internal static class RepoRoot
{
    public static string Find()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "SuitShoot.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        return root!.FullName;
    }
}
