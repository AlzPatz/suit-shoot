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
        var (fake, _, music) = MakeWithSound();
        return (fake, music);
    }

    private static (FakeSoundBackend Fake, SoundManager Sound, MusicPlayer Music) MakeWithSound()
    {
        var fake = new FakeSoundBackend();
        var sound = new SoundManager(fake);
        SoundTable.LoadAll(sound, "/any", new StringWriter());
        return (fake, sound, new MusicPlayer(sound));
    }

    private static int StopCount(FakeSoundBackend fake, string name) => fake.Calls.Count(c => c == "Stop:" + name);

    private static IEnumerable<float> VolumesOf(FakeSoundBackend fake, string name) =>
        fake.VolumeLog.Where(v => v.Name == name).Select(v => v.Volume);

    // ---- Fades between screens (decision 3bd9959d) ------------------------------------------------------------------

    [Fact]
    public void SoundTable_FadeConstants_AreTheTicketValues()
    {
        Assert.Equal(0.5f, SoundTable.GitTargetVolume);
        Assert.Equal(1.0f, SoundTable.HappyTargetVolume);
        Assert.Equal(500f, SoundTable.MusicFadeOutMs);
        Assert.Equal(1000f, SoundTable.MusicFadeInMs);
    }

    [Fact]
    public void FadeOutAndStop_ReachesZero_AndStopsOnce_After500MsOfUpdates_NotBefore()
    {
        var (fake, sound, music) = MakeWithSound();
        music.PlayLooping(SoundTable.Happy);

        music.FadeOutAndStop(SoundTable.Happy, SoundTable.MusicFadeOutMs);
        Assert.Equal(0, StopCount(fake, SoundTable.Happy));
        Assert.Null(music.Playing);
        Assert.Equal(1f, fake.Volumes[SoundTable.Happy]); // ramps from the current volume

        // 500 ms at 1/60 s is 30 updates; the first 29 leave it playing above 0.
        for (int i = 1; i < 30; i++)
        {
            sound.Update(1f / 60f);
            Assert.Equal(0, StopCount(fake, SoundTable.Happy));
            Assert.True(fake.Volumes[SoundTable.Happy] > 0f, $"0 after {i} updates");
        }

        sound.Update(1f / 60f); // update 30: 500 ms
        Assert.Equal(0f, fake.Volumes[SoundTable.Happy]);
        Assert.Equal(1, StopCount(fake, SoundTable.Happy));
        Assert.True(fake.Calls.LastIndexOf("SetVolume:happy") < fake.Calls.IndexOf("Stop:happy"));
        Assert.False(sound.IsFading(SoundTable.Happy));

        for (int i = 0; i < 60; i++) sound.Update(1f / 60f);
        Assert.Equal(1, StopCount(fake, SoundTable.Happy));
        Assert.All(VolumesOf(fake, SoundTable.Happy), v => Assert.InRange(v, 0f, SoundTable.HappyTargetVolume));
    }

    [Fact]
    public void FadeInLooping_SetsZeroBeforePlay_AndReachesGitTargetBy1000Ms()
    {
        var (fake, sound, music) = MakeWithSound();

        music.FadeInLooping(SoundTable.Git, SoundTable.GitTargetVolume, SoundTable.MusicFadeInMs);
        Assert.Equal("git", music.Playing);
        Assert.Equal(1, fake.PlayCount(SoundTable.Git));
        int zero = fake.Calls.IndexOf("SetVolume:git");
        Assert.True(zero >= 0 && zero < fake.Calls.IndexOf("Play:git"), string.Join(",", fake.Calls));
        Assert.Equal(0f, VolumesOf(fake, SoundTable.Git).First());

        // 1000 ms at 1/60 s is 60 updates; below the target until the last.
        for (int i = 1; i < 60; i++)
        {
            sound.Update(1f / 60f);
            Assert.True(fake.Volumes[SoundTable.Git] < SoundTable.GitTargetVolume, $"target after {i} updates");
        }

        sound.Update(1f / 60f);
        Assert.Equal(SoundTable.GitTargetVolume, fake.Volumes[SoundTable.Git]);
        Assert.False(sound.IsFading(SoundTable.Git));

        for (int i = 0; i < 60; i++) sound.Update(1f / 60f);
        Assert.Equal(SoundTable.GitTargetVolume, fake.Volumes[SoundTable.Git]);
        Assert.DoesNotContain("Stop:git", fake.Calls);
        Assert.All(VolumesOf(fake, SoundTable.Git), v => Assert.InRange(v, 0f, SoundTable.GitTargetVolume));
    }

    [Fact]
    public void MenuToGameToTitle_Crossfades_VolumesStayWithin0ToTarget_NoHardStops()
    {
        var (fake, sound, music) = MakeWithSound();
        void Steps(int n)
        {
            for (int i = 0; i < n; i++) sound.Update(1f / 60f);
        }

        // Title: happy in. Menu Start: happy out while git comes in the next step. Game over half-way through git's
        // fade in: git out from where it got to. Title: happy in again.
        music.FadeInLooping(SoundTable.Happy, SoundTable.HappyTargetVolume, SoundTable.MusicFadeInMs);
        Steps(90);
        music.FadeOutAndStop(SoundTable.Happy, SoundTable.MusicFadeOutMs);
        Steps(1);
        music.FadeInLooping(SoundTable.Git, SoundTable.GitTargetVolume, SoundTable.MusicFadeInMs);
        Assert.Equal(0, StopCount(fake, SoundTable.Happy)); // git starting does not cut happy's fade
        Steps(29);
        Assert.Equal(1, StopCount(fake, SoundTable.Happy));
        float gitNow = fake.Volumes[SoundTable.Git];
        Assert.InRange(gitNow, 0.01f, SoundTable.GitTargetVolume - 0.01f);
        music.FadeOutAndStop(SoundTable.Git, SoundTable.MusicFadeOutMs);
        Assert.Equal(gitNow, fake.Volumes[SoundTable.Git]); // no jump up to the target before ramping down
        Steps(30);
        Assert.Equal(1, StopCount(fake, SoundTable.Git));
        music.FadeInLooping(SoundTable.Happy, SoundTable.HappyTargetVolume, SoundTable.MusicFadeInMs);
        Steps(60);

        Assert.Equal(SoundTable.HappyTargetVolume, fake.Volumes[SoundTable.Happy]);
        Assert.Equal(1, StopCount(fake, SoundTable.Happy));
        Assert.All(VolumesOf(fake, SoundTable.Happy), v => Assert.InRange(v, 0f, SoundTable.HappyTargetVolume));
        Assert.All(VolumesOf(fake, SoundTable.Git), v => Assert.InRange(v, 0f, SoundTable.GitTargetVolume));
    }

    [Fact]
    public void FadeInLooping_OnASoundStillFadingOut_CancelsItsPendingStop()
    {
        var (fake, sound, music) = MakeWithSound();
        music.PlayLooping(SoundTable.Happy);
        music.FadeOutAndStop(SoundTable.Happy, SoundTable.MusicFadeOutMs);
        for (int i = 0; i < 10; i++) sound.Update(1f / 60f);

        music.FadeInLooping(SoundTable.Happy, SoundTable.HappyTargetVolume, SoundTable.MusicFadeInMs);
        for (int i = 0; i < 120; i++) sound.Update(1f / 60f);

        Assert.Equal(0, StopCount(fake, SoundTable.Happy));
        Assert.Equal(SoundTable.HappyTargetVolume, fake.Volumes[SoundTable.Happy]);
        Assert.Equal("happy", music.Playing);
    }

    [Fact]
    public void Stop_DropsAPendingFade_SoNoLaterUpdateTouchesTheSound()
    {
        var (fake, sound, music) = MakeWithSound();
        music.FadeInLooping(SoundTable.Git, SoundTable.GitTargetVolume, SoundTable.MusicFadeInMs);

        music.Play(SoundTable.Test); // a one-shot sound: stops git at once, as before
        var before = fake.Calls.Count;
        for (int i = 0; i < 120; i++) sound.Update(1f / 60f);

        Assert.False(sound.IsFading(SoundTable.Git));
        Assert.Equal(before, fake.Calls.Count);
    }

    [Fact]
    public void Fades_OnTheSilentBackend_AndOnUnloadedNames_DoNotThrow()
    {
        var silent = new SoundManager(new SilentSoundBackend());
        SoundTable.LoadAll(silent, "/any", new StringWriter());
        var music = new MusicPlayer(silent);
        var unloaded = new MusicPlayer(new SoundManager(new FakeSoundBackend()));

        var ex = Record.Exception(() =>
        {
            music.FadeInLooping(SoundTable.Git, SoundTable.GitTargetVolume, SoundTable.MusicFadeInMs);
            music.FadeOutAndStop(SoundTable.Git, SoundTable.MusicFadeOutMs);
            for (int i = 0; i < 60; i++) silent.Update(1f / 60f);
            unloaded.FadeInLooping(SoundTable.Happy, SoundTable.HappyTargetVolume, SoundTable.MusicFadeInMs);
            unloaded.FadeOutAndStop(SoundTable.Happy, SoundTable.MusicFadeOutMs);
        });

        Assert.Null(ex);
        Assert.Null(unloaded.Playing);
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
