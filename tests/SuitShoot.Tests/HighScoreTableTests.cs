using SuitShoot.Game;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="HighScoreTable"/>: the 2009 checksum (HighScoreTable.cs:34-79), the reader (:81-167), the blank table
/// (:169-182) and the validation (:202-212), against the sample table tests/data/HScore.ppp (the lines of
/// sendtodan/HScore.ppp in asset a-c54565a76ef5b70a).
/// </summary>
public class HighScoreTableTests
{
    internal static string SamplePath => Path.Combine(RepoRoot.Find(), "tests", "data", "HScore.ppp");

    internal static readonly string[] SampleNames =
        ["****yeh", "ownerer", "supern00b", "peeeeeep", "rubins", "rollin", "cheat", "n00b", "uber", "r"];

    internal static readonly int[] SampleScores =
        [166370, 158800, 126030, 111490, 77440, 55340, 50930, 41420, 41310, 33580];

    /// <summary>The bytes WriteNewBlankTable writes for 10 scores: "10" then ten blank rows, CRLF.</summary>
    internal static readonly string BlankTableText =
        "10\r\n" + string.Concat(Enumerable.Repeat("----------- 0 103394\r\n", 10));

    /// <summary>A fresh temp folder for one test.</summary>
    internal static string TempFolder()
    {
        var dir = Path.Combine(Path.GetTempPath(), "suitshoot-hs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Theory]
    [InlineData("****yeh", 166370, 353133)]
    [InlineData("ownerer", 158800, 334840)]
    [InlineData("-----------", 0, 103394)]
    public void NameAndScoreToValidationCode_MatchesThe2009Codes(string name, int score, int code)
    {
        Assert.Equal(code, new HighScoreTable().NameAndScoreToValidationCode(name, score));
    }

    [Fact]
    public void SampleTable_IsByteIdenticalToOriginalHScorePpp()
    {
        var original = File.ReadAllBytes(Path.Combine(RepoRoot.Find(), "original", "HScore.ppp"));
        Assert.Equal(original, File.ReadAllBytes(SamplePath));
    }

    [Fact]
    public void SampleTable_ReadsTenRowsInFileOrder_AndEveryRowValidates()
    {
        var table = new HighScoreTable();
        var names = new string[HighScoreTable.NumberOfHighScoresInTable];
        var scores = new int[HighScoreTable.NumberOfHighScoresInTable];
        var codes = new int[HighScoreTable.NumberOfHighScoresInTable];

        Assert.True(table.DoesTableExists(SamplePath));
        table.ReadHighScoreTableToArrays(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable, SamplePath);

        Assert.Equal(SampleNames, names);
        Assert.Equal(SampleScores, scores);
        for (int i = 0; i < names.Length; i++)
        {
            Assert.Equal(table.NameAndScoreToValidationCode(names[i], scores[i]), codes[i]);
        }

        Assert.Equal(353133, codes[0]);
        Assert.Equal(334840, codes[1]);
        Assert.True(table.ValidateTable(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable));
    }

    [Fact]
    public void WriteNewBlankTable_WritesTheCrlfBlankTable_WhichReadsBackValid()
    {
        var dir = TempFolder();
        var path = Path.Combine(dir, "HScore.ppp");
        var table = new HighScoreTable();
        Assert.False(table.DoesTableExists(path));

        table.WriteNewBlankTable(path, HighScoreTable.NumberOfHighScoresInTable);

        Assert.Equal(System.Text.Encoding.ASCII.GetBytes(BlankTableText), File.ReadAllBytes(path));

        var names = new string[HighScoreTable.NumberOfHighScoresInTable];
        var scores = new int[HighScoreTable.NumberOfHighScoresInTable];
        var codes = new int[HighScoreTable.NumberOfHighScoresInTable];
        table.ReadHighScoreTableToArrays(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable, path);
        Assert.All(names, n => Assert.Equal("-----------", n));
        Assert.All(scores, s => Assert.Equal(0, s));
        Assert.All(codes, c => Assert.Equal(103394, c));
        Assert.True(table.ValidateTable(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable));
    }

    [Fact]
    public void TamperedScore_FailsValidateTable()
    {
        var dir = TempFolder();
        var path = Path.Combine(dir, "HScore.ppp");
        var text = File.ReadAllText(SamplePath);
        Assert.Contains("****yeh 166370 353133", text);
        File.WriteAllText(path, text.Replace("****yeh 166370 353133", "****yeh 166371 353133"));

        var table = new HighScoreTable();
        var names = new string[HighScoreTable.NumberOfHighScoresInTable];
        var scores = new int[HighScoreTable.NumberOfHighScoresInTable];
        var codes = new int[HighScoreTable.NumberOfHighScoresInTable];
        table.ReadHighScoreTableToArrays(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable, path);

        Assert.Equal(166371, scores[0]);
        Assert.False(table.ValidateTable(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable));
    }

    [Fact]
    public void MissingFile_ReadReturnsNoTableToOpen()
    {
        var path = Path.Combine(TempFolder(), "HScore.ppp");
        var names = new string[HighScoreTable.NumberOfHighScoresInTable];
        var scores = new int[HighScoreTable.NumberOfHighScoresInTable];
        var codes = new int[HighScoreTable.NumberOfHighScoresInTable];
        Assert.Equal("NoTableToOpen",
            new HighScoreTable().ReadHighScoreTableToArrays(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable, path)); // :162
    }

    /// <summary>
    /// 130000 into a temp copy of the sample table: it beats 8 rows, so CalculatePositionInTable (HighScoreTable.cs:222)
    /// gives 10 − (8 − 1) = 3; AddScoreAndReSortArray (:227-240) puts it after 166370 and 158800 and before 126030 and
    /// drops 33580; WriteToTable (:184-193) writes a CRLF file that reads back with every code valid.
    /// </summary>
    [Fact]
    public void Insert130000_LandsAtPosition3_DropsTheLastRow_AndWritesAValidCrlfTable()
    {
        var path = Path.Combine(TempFolder(), "HScore.ppp");
        File.Copy(SamplePath, path);
        var table = new HighScoreTable();
        var names = new string[HighScoreTable.NumberOfHighScoresInTable];
        var scores = new int[HighScoreTable.NumberOfHighScoresInTable];
        var codes = new int[HighScoreTable.NumberOfHighScoresInTable];
        table.ReadHighScoreTableToArrays(names, scores, codes, HighScoreTable.NumberOfHighScoresInTable, path);
        Assert.Equal(SampleScores, scores);

        int position = table.CalculatePositionInTable(130000, scores, HighScoreTable.NumberOfHighScoresInTable);
        Assert.Equal(3, position);

        table.AddScoreAndReSortArray(HighScoreTable.NumberOfHighScoresInTable, scores, names, codes, 130000, "abd", position);
        table.WriteToTable(path, HighScoreTable.NumberOfHighScoresInTable, names, scores);

        var bytes = File.ReadAllBytes(path);
        var text = System.Text.Encoding.ASCII.GetString(bytes);
        Assert.StartsWith("10\r\n", text);
        Assert.EndsWith("\r\n", text);
        Assert.Equal(11, text.Split("\r\n").Length - 1); // 11 CRLF lines
        Assert.DoesNotContain("\n", text.Replace("\r\n", "")); // no bare LF

        var readNames = new string[HighScoreTable.NumberOfHighScoresInTable];
        var readScores = new int[HighScoreTable.NumberOfHighScoresInTable];
        var readCodes = new int[HighScoreTable.NumberOfHighScoresInTable];
        table.ReadHighScoreTableToArrays(readNames, readScores, readCodes, HighScoreTable.NumberOfHighScoresInTable, path);

        Assert.Equal(new[] { 166370, 158800, 130000, 126030, 111490, 77440, 55340, 50930, 41420, 41310 }, readScores);
        Assert.DoesNotContain(33580, readScores);
        Assert.Equal(
            new[] { "****yeh", "ownerer", "abd", "supern00b", "peeeeeep", "rubins", "rollin", "cheat", "n00b", "uber" },
            readNames);
        Assert.Equal(table.NameAndScoreToValidationCode("abd", 130000), readCodes[2]);
        Assert.Contains("abd 130000 " + readCodes[2] + "\r\n", text);
        Assert.True(table.ValidateTable(readNames, readScores, readCodes, HighScoreTable.NumberOfHighScoresInTable));
    }

    [Fact]
    public void CalculatePositionInTable_TopAndOffTheTable()
    {
        var table = new HighScoreTable();
        int[] scores = [.. SampleScores];
        Assert.Equal(1, table.CalculatePositionInTable(200000, scores, 10)); // beats all 10: 10 − 9
        Assert.Equal(11, table.CalculatePositionInTable(1000, scores, 10)); // beats none: NumScores + 1 (:224)
        Assert.Equal(11, table.CalculatePositionInTable(33580, scores, 10)); // a tie is not higher (:220, strict >)
        Assert.Equal(10, table.CalculatePositionInTable(35000, scores, 10)); // beats only the last row: 10, which the
                                                                              // game's "< 10" (frmSuitShoot.cs:1808) refuses
    }

    [Theory]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(10, "10th")]
    [InlineData(20, "20th")]
    [InlineData(21, "21th")] // the default (:266): the number + "th"
    public void ChangeIntPositionToString_GivesThe2009Strings(int position, string expected)
    {
        Assert.Equal(expected, new HighScoreTable().ChangeIntPositionToString(position)); // HighScoreTable.cs:242-269
    }

    [Fact]
    public void DefaultFileName_IsHScorePppBesideTheExecutable()
    {
        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "HScore.ppp"), HighScoreTable.DefaultFileName); // frmSuitShoot.cs:40
    }
}
