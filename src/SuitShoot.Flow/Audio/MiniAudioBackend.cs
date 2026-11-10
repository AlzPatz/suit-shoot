using MiniAudioEx.Core.StandardAPI;

namespace SuitShoot.Flow;

/// <summary>
/// <see cref="ISoundBackend"/> on MiniAudioEx: one <see cref="AudioClip"/> and one <see cref="AudioSource"/> per
/// named sound. This is the only file that references MiniAudioEx types; the app drives the device lifetime through
/// <see cref="InitializeContext"/>, <see cref="UpdateContext"/> and <see cref="DeinitializeContext"/>.
/// </summary>
/// <remarks>
/// MiniAudioEx has no fade or pause; fades are driven by <see cref="SoundManager"/> through <see cref="SetVolume"/>.
/// Every <see cref="Play"/> goes through the source (never a one-shot), so <see cref="Stop"/> always stops it: one
/// sound at a time, as System.Media.SoundPlayer played them.
/// </remarks>
public sealed class MiniAudioBackend : ISoundBackend
{
    public const int SampleRate = 44100;
    public const int Channels = 2;

    /// <summary>Voices per source.</summary>
    private const int MaxSourcesPerSound = 8;

    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    /// <summary><c>AudioContext.Initialize(44100, 2)</c>; call once from the app's OnStartup.</summary>
    public static void InitializeContext() => AudioContext.Initialize(SampleRate, Channels);

    /// <summary><c>AudioContext.Update()</c>; MiniAudioEx requires this every frame.</summary>
    public static void UpdateContext() => AudioContext.Update();

    /// <summary><c>AudioContext.Deinitialize()</c>; call once on shutdown.</summary>
    public static void DeinitializeContext() => AudioContext.Deinitialize();

    public void Load(string name, string path, bool loop, bool streamFromDisk, float volume)
    {
        // The caller's per-sound flag decides streaming (no file-extension test).
        var clip = new AudioClip(path, streamFromDisk);
        var source = new AudioSource(MaxSourcesPerSound);
        source.Volume = volume;
        source.Loop = loop;
        _entries[name] = new Entry(clip, source);
    }

    public void Play(string name)
    {
        if (_entries.TryGetValue(name, out var e))
        {
            // Always on the source, so Loop applies and Stop stops a once-only sound too (no PlayOneShot overlap).
            e.Source.Play(e.Clip);
        }
    }

    public void Stop(string name)
    {
        if (_entries.TryGetValue(name, out var e))
        {
            e.Source.Stop();
        }
    }

    public void SetVolume(string name, float volume)
    {
        if (_entries.TryGetValue(name, out var e))
        {
            e.Source.Volume = volume;
        }
    }

    public void SetLoop(string name, bool loop)
    {
        if (_entries.TryGetValue(name, out var e))
        {
            e.Source.Loop = loop;
        }
    }

    public void SetMasterVolume(float volume) => AudioContext.MasterVolume = volume;

    private sealed class Entry(AudioClip clip, AudioSource source)
    {
        public AudioClip Clip { get; } = clip;
        public AudioSource Source { get; } = source;
    }
}
