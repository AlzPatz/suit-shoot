using SuitShoot.Audio;
using SuitShoot.Flow;

namespace SuitShoot.Tests;

/// <summary>The three 2009 sounds (frmSuitShoot.cs:28-30) and their files in the build output.</summary>
public class SoundTableTests
{
    [Fact]
    public void Entries_AreTheThree2009Sounds_WithLoopAndStreamFlags()
    {
        Assert.Equal("assets/audio", SoundTable.AudioFolder);
        Assert.Equal(
            new[]
            {
                new SoundEntry("happy", "happy.wav", true, true),
                new SoundEntry("git", "git.wav", true, true),
                new SoundEntry("test", "Test.wav", false, false),
            },
            SoundTable.Entries);
    }

    [Fact]
    public void Names_AreUnique()
    {
        var names = SoundTable.Entries.Select(e => e.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void EveryFile_ExistsInTheBuildOutput()
    {
        foreach (var e in SoundTable.Entries)
        {
            var path = Path.Combine(AppContext.BaseDirectory, SoundTable.PathUnderOutput(e.File));
            Assert.True(File.Exists(path), $"missing {path}");
        }
    }

    [Fact]
    public void LoadAll_SendsLoopAndStreamFlags()
    {
        var fake = new FakeSoundBackend();
        var sound = new SoundManager(fake);
        var log = new StringWriter();

        SoundTable.LoadAll(sound, "/any", log);

        Assert.Equal(new[] { "Load:happy", "Load:git", "Load:test" }, fake.Calls);
        Assert.Equal(string.Empty, log.ToString());
        foreach (var e in SoundTable.Entries)
        {
            Assert.True(sound.IsLoaded(e.Name), e.Name);
            Assert.Equal(e.Loop, fake.Loops[e.Name]);
            Assert.Equal(e.Stream, fake.Streams[e.Name]);
            Assert.Equal(1f, fake.Volumes[e.Name]);
        }
    }
}
