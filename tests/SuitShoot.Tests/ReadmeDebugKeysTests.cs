using System.Text.RegularExpressions;

namespace SuitShoot.Tests;

/// <summary>
/// README.md's "## Debug keys" section (decision O1): it names SUITSHOOT_DEBUG=1 and has a table row for every 2009 debug
/// key (KeyPress, frmSuitShoot.cs:6604-6759), each with a frmSuitShoot.cs line reference.
/// </summary>
public class ReadmeDebugKeysTests
{
    private static readonly Regex LineRef = new(@"frmSuitShoot\.cs:\d+", RegexOptions.CultureInvariant);

    public static readonly TheoryData<string> Keys = new()
    {
        "t", "k", "o", "f", "d", "j", "w", "r", "+", "-", "q", "p", "i", "n",
        "Esc", // KeyDown, frmSuitShoot.cs:6356-6364
    };

    [Fact]
    public void Section_EscRow_CitesTheKeyDownTestBlock()
    {
        var row = RowFor(ReadmeSection(), "Esc");
        Assert.True(row != null, "README \"Debug keys\" has no row for `Esc`");
        Assert.Contains("frmSuitShoot.cs:6356-6364", row!.Split('|')[3], StringComparison.Ordinal);
        Assert.Contains("Kills every enemy suit", row, StringComparison.Ordinal);
    }

    /// <summary>The lines from "## Debug keys" up to the next "## " heading (without it); null when there is none.</summary>
    internal static IReadOnlyList<string>? Section(IEnumerable<string> readmeLines)
    {
        List<string>? section = null;
        foreach (var line in readmeLines)
        {
            if (section == null)
            {
                if (line.TrimEnd() == "## Debug keys") section = [];
                continue;
            }

            if (line.StartsWith("## ", StringComparison.Ordinal)) break;
            section.Add(line);
        }

        return section;
    }

    /// <summary>The table row whose first cell is <c>`key`</c>, or null.</summary>
    internal static string? RowFor(IReadOnlyList<string> section, string key)
    {
        foreach (var line in section)
        {
            var cells = line.Split('|');
            // "| `t` | effect | line |" splits into "", " `t` ", ...
            if (cells.Length >= 4 && line.TrimStart().StartsWith('|') && cells[1].Trim() == "`" + key + "`")
            {
                return line;
            }
        }

        return null;
    }

    /// <summary>True when <paramref name="section"/> has a row for <paramref name="key"/> with a frmSuitShoot.cs:&lt;digits&gt; reference.</summary>
    internal static bool HasKeyWithLineRef(IReadOnlyList<string> section, string key) =>
        RowFor(section, key) is { } row && LineRef.IsMatch(row);

    private static IReadOnlyList<string> ReadmeSection()
    {
        var lines = File.ReadAllLines(Path.Combine(RepoRoot.Find(), "README.md"));
        var section = Section(lines);
        Assert.True(section != null, "README.md has no \"## Debug keys\" section");
        return section!;
    }

    [Fact]
    public void Section_NamesSuitShootDebugEquals1()
    {
        var text = string.Join("\n", ReadmeSection());
        Assert.Contains("SUITSHOOT_DEBUG=1", text, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void Section_HasARowWithALineRef_ForKey(string key)
    {
        var section = ReadmeSection();
        Assert.True(RowFor(section, key) != null, $"README \"Debug keys\" has no row for `{key}`");
        Assert.True(HasKeyWithLineRef(section, key), $"README \"Debug keys\" row for `{key}` has no frmSuitShoot.cs:<line>");
    }

    [Fact]
    public void Parser_ReportsARemovedRowMissing()
    {
        var section = ReadmeSection();
        var withoutPlus = section.Where(l => RowFor([l], "+") == null).ToList();

        Assert.True(HasKeyWithLineRef(section, "+"));
        Assert.False(HasKeyWithLineRef(withoutPlus, "+"));
        Assert.True(HasKeyWithLineRef(withoutPlus, "-"));

        // A row without a line reference fails too.
        var noRef = section.Select(l => RowFor([l], "t") != null ? "| `t` | test message | |" : l).ToList();
        Assert.False(HasKeyWithLineRef(noRef, "t"));
    }
}
