using SuitShoot.Audio;
using SuitShoot.Flow;

namespace SuitShoot.Tests;

/// <summary>
/// <see cref="MusicPlayer"/> keeps System.Media.SoundPlayer's one-sound-at-a-time rule (frmSuitShoot.cs:28-30).
/// </summary>
public class MusicPlayerTests
{
    private static (FakeSoundBackend Fake, MusicPlayer Music) Make()
    {
        var fake = new FakeSoundBackend();
        var sound = new SoundManager(fake);
        SoundTable.LoadAll(sound, "/any", new StringWriter());
        return (fake, new MusicPlayer(sound));
    }

    [Fact]
    public void PlayLooping_StopsCurrentBeforePlayingNext()
    {
        var (fake, music) = Make();

        music.PlayLooping(SoundTable.Happy);
        music.PlayLooping(SoundTable.Git);

        var playHappy = fake.Calls.IndexOf("Play:happy");
        var stopHappy = fake.Calls.IndexOf("Stop:happy");
        var playGit = fake.Calls.IndexOf("Play:git");
        Assert.True(playHappy >= 0, "happy never played");
        Assert.True(stopHappy > playHappy, "happy not stopped after it played");
        Assert.True(stopHappy < playGit, "happy not stopped before git played");
        Assert.Equal("git", music.Playing);
    }

    [Fact]
    public void Stop_StopsTheSound_AndClearsPlaying()
    {
        var (fake, music) = Make();
        music.PlayLooping(SoundTable.Git);

        music.Stop(SoundTable.Git);

        Assert.Equal("Stop:git", fake.Calls[^1]);
        Assert.Null(music.Playing);
    }

    [Fact]
    public void MixedSequence_NeverTwoSoundsAtOnce()
    {
        var (fake, music) = Make();
        var before = fake.Calls.Count;

        music.PlayLooping(SoundTable.Happy);
        music.Play(SoundTable.Test);
        music.PlayLooping(SoundTable.Git);
        music.PlayLooping(SoundTable.Happy);

        // Replay the backend calls: Play adds a sound, Stop removes it; at most one may be playing after any call.
        var playing = new HashSet<string>(StringComparer.Ordinal);
        var plays = 0;
        foreach (var call in fake.Calls.Skip(before))
        {
            if (call.StartsWith("Play:", StringComparison.Ordinal))
            {
                playing.Add(call["Play:".Length..]);
                plays++;
            }
            else if (call.StartsWith("Stop:", StringComparison.Ordinal))
            {
                playing.Remove(call["Stop:".Length..]);
            }

            Assert.True(playing.Count <= 1, $"two sounds at once after {call}: {string.Join(",", playing)}");
        }

        Assert.Equal(4, plays);
        Assert.Equal("happy", Assert.Single(playing));
        Assert.Equal("happy", music.Playing);
    }

    [Fact]
    public void PlayLooping_UnknownName_SendsNothing_KeepsCurrent()
    {
        var (fake, music) = Make();
        music.PlayLooping(SoundTable.Happy);
        var before = fake.Calls.Count;

        music.PlayLooping("made_up");
        music.Play("made_up");

        Assert.Equal(before, fake.Calls.Count);
        Assert.Equal("happy", music.Playing);
    }

    [Fact]
    public void Music_NeverChangesLoopFlags()
    {
        var (fake, music) = Make();

        music.PlayLooping(SoundTable.Happy);
        music.Play(SoundTable.Test);
        music.Stop(SoundTable.Test);

        Assert.DoesNotContain(fake.Calls, c => c.StartsWith("SetLoop:", StringComparison.Ordinal));
    }
}
