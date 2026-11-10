using SuitShoot.Audio;
using SuitShoot.Flow;

namespace SuitShoot.Tests;

/// <summary>The silent audio fallback: <see cref="SoundStartup"/>, the logging <see cref="SoundTable.LoadAll"/> and <see cref="SilentSoundBackend"/>.</summary>
public class SoundStartupTests
{
    private static string[] Lines(StringWriter log) =>
        log.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>A backend whose <c>Load</c> throws for one name (as a missing file would); everything else is recorded.</summary>
    private sealed class ThrowingLoadBackend(FakeSoundBackend inner, string failing) : ISoundBackend
    {
        public void Load(string name, string path, bool loop, bool streamFromDisk, float volume)
        {
            if (name == failing)
            {
                throw new FileNotFoundException("made-up missing file", path);
            }

            inner.Load(name, path, loop, streamFromDisk, volume);
        }

        public void Play(string name) => inner.Play(name);

        public void Stop(string name) => inner.Stop(name);

        public void SetVolume(string name, float volume) => inner.SetVolume(name, volume);

        public void SetLoop(string name, bool loop) => inner.SetLoop(name, loop);

        public void SetMasterVolume(float volume) => inner.SetMasterVolume(volume);
    }

    [Fact]
    public void InitThrows_SilentBackend_OneLogLine_NoContextCalls()
    {
        var log = new StringWriter();
        var made = 0;

        var s = SoundStartup.Create(
            () => throw new InvalidOperationException("no device"),
            () =>
            {
                made++;
                return new FakeSoundBackend();
            },
            log);

        Assert.IsType<SilentSoundBackend>(s.Backend);
        Assert.False(s.ContextInitialized);
        Assert.Equal(0, made);
        var line = Assert.Single(Lines(log));
        Assert.StartsWith("audio unavailable: ", line);
        Assert.Contains("InvalidOperationException", line);
        Assert.Contains("no device", line);

        var calls = 0;
        s.Update(() => calls++);
        s.Update(() => calls++);
        s.Shutdown(() => calls++);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void InitSucceeds_UsesMadeBackend_AndCallsContext()
    {
        var log = new StringWriter();
        var backend = new FakeSoundBackend();
        var inits = 0;

        var s = SoundStartup.Create(() => inits++, () => backend, log);

        Assert.Equal(1, inits);
        Assert.Same(backend, s.Backend);
        Assert.True(s.ContextInitialized);
        Assert.Equal(string.Empty, log.ToString());

        var updates = 0;
        var shutdowns = 0;
        s.Update(() => updates++);
        s.Shutdown(() => shutdowns++);
        Assert.Equal(1, updates);
        Assert.Equal(1, shutdowns);
    }

    [Fact]
    public void LoadAll_OneSoundThrows_OthersLoad_OneLogLine()
    {
        var log = new StringWriter();
        var fake = new FakeSoundBackend();
        var sound = new SoundManager(new ThrowingLoadBackend(fake, "test"));

        SoundTable.LoadAll(sound, "/any", log);

        Assert.False(sound.IsLoaded("test"));
        Assert.True(sound.IsLoaded("happy"));
        Assert.True(sound.IsLoaded("git"));

        var line = Assert.Single(Lines(log));
        Assert.StartsWith("audio load failed: ", line);
        Assert.Contains("test", line);
        var path = Path.Combine("/any", SoundTable.PathUnderOutput("Test.wav").Replace('/', Path.DirectorySeparatorChar));
        Assert.Contains(path, line);

        sound.Play("test");
        sound.Stop("test");
        sound.Fade("test", 0.9f, 0f, 3000f);
        Assert.DoesNotContain(fake.Calls, c => c.EndsWith(":test", StringComparison.Ordinal));
    }

    [Fact]
    public void SilentSoundBackend_AcceptsEveryCall()
    {
        ISoundBackend b = new SilentSoundBackend();

        var ex = Record.Exception(() =>
        {
            b.Load("made_up", "/nowhere/made_up.wav", true, true, 0.5f);
            b.Load("made_up_2", "/nowhere/made_up_2.wav", false, false, 1f);
            b.Play("made_up");
            b.Stop("made_up");
            b.SetVolume("made_up", 0.2f);
            b.SetLoop("made_up", false);
            b.SetMasterVolume(0f);
        });

        Assert.Null(ex);
    }
}
