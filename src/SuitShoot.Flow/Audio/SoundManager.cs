namespace SuitShoot.Flow;

/// <summary>
/// Named sounds over an <see cref="ISoundBackend"/>, with per-sound and master volume, mute and manual fades.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><see cref="Load"/> registers a name with its file, loop flag, stream flag and volume.</item>
/// <item><see cref="Play"/> / <see cref="Stop"/> pass straight to the backend; one-sound-at-a-time rules live in
///   <see cref="MusicPlayer"/>.</item>
/// <item><see cref="Pause"/>: MiniAudioEx has no pause, so this stops the sound.</item>
/// <item><see cref="Fade"/>: a <see cref="FadeRamp"/> advanced by <see cref="Update"/> each logic step.
///   <see cref="FadeOutAndStop"/> ramps from the current volume to 0 and stops the sound when the ramp ends.</item>
/// <item><see cref="SetSoundVolume"/>, <see cref="SetLoop"/>, <see cref="SetVolume"/> (master, clamped to 0..1, 0
///   accepted), <see cref="Mute"/> / <see cref="Unmute"/> (master to 0, then restore the previous master).</item>
/// </list>
/// Unknown sound names are ignored.
/// </remarks>
public sealed class SoundManager(ISoundBackend backend)
{
    private readonly ISoundBackend _backend = backend;
    private readonly HashSet<string> _names = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FadeRamp> _fades = new(StringComparer.Ordinal);
    private readonly HashSet<string> _stopWhenFaded = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> _volumes = new(StringComparer.Ordinal);
    private float _masterBeforeMute = 1f;

    /// <summary>Current master volume (0..1).</summary>
    public float MasterVolume { get; private set; } = 1f;

    public bool IsMuted { get; private set; }

    public bool IsLoaded(string name) => _names.Contains(name);

    public bool IsFading(string name) => _fades.ContainsKey(name);

    /// <summary>
    /// Loads a sound; <paramref name="streamFromDisk"/> is forwarded to the backend. If the backend throws, the name
    /// stays unloaded and later calls on it do nothing.
    /// </summary>
    public void Load(string name, string path, bool loop, bool streamFromDisk, float volume)
    {
        _backend.Load(name, path, loop, streamFromDisk, volume);
        _names.Add(name);
        _volumes[name] = volume;
    }

    public void Play(string name)
    {
        if (_names.Contains(name))
        {
            _backend.Play(name);
        }
    }

    /// <summary>Stops the sound at once and drops any fade running on it, so no later <see cref="Update"/> touches it.</summary>
    public void Stop(string name)
    {
        if (_names.Contains(name))
        {
            _fades.Remove(name);
            _stopWhenFaded.Remove(name);
            _backend.Stop(name);
        }
    }

    /// <summary>The sound's volume as last sent to the backend (load volume, <see cref="SetSoundVolume"/> or a fade).</summary>
    public float SoundVolume(string name) => _volumes.TryGetValue(name, out var v) ? v : 0f;

    /// <summary>
    /// Fades the sound from its current volume to 0 over <paramref name="durationMs"/>, then stops it on the
    /// <see cref="Update"/> step the ramp reaches 0. A later <see cref="Fade"/> or <see cref="Stop"/> on the same name
    /// cancels the pending stop.
    /// </summary>
    public void FadeOutAndStop(string name, float durationMs)
    {
        if (!_names.Contains(name))
        {
            return;
        }

        Fade(name, SoundVolume(name), 0f, durationMs);
        _stopWhenFaded.Add(name);
    }

    /// <summary>
    /// Hard cut: drops every running fade first (so no later <see cref="Update"/> touches a sound), then stops every
    /// loaded sound. Volumes and loop settings are left as they are; <see cref="Play"/> works afterwards as before.
    /// </summary>
    public void StopAll()
    {
        _fades.Clear();
        _stopWhenFaded.Clear();
        foreach (var name in _names)
        {
            _backend.Stop(name);
        }
    }

    /// <summary>MiniAudioEx has no pause; this stops the sound.</summary>
    public void Pause(string name) => Stop(name);

    /// <summary>
    /// Starts a linear volume ramp; a new fade on the same name replaces any active one (and any pending
    /// <see cref="FadeOutAndStop"/> stop).
    /// </summary>
    public void Fade(string name, float from, float to, float durationMs)
    {
        if (!_names.Contains(name))
        {
            return;
        }

        var ramp = new FadeRamp(from, to, durationMs);
        _fades[name] = ramp;
        _stopWhenFaded.Remove(name);
        SendVolume(name, ramp.Current);
    }

    public void SetSoundVolume(string name, float volume)
    {
        if (_names.Contains(name))
        {
            SendVolume(name, volume);
        }
    }

    private void SendVolume(string name, float volume)
    {
        _volumes[name] = volume;
        _backend.SetVolume(name, volume);
    }

    public void SetLoop(string name, bool loop)
    {
        if (_names.Contains(name))
        {
            _backend.SetLoop(name, loop);
        }
    }

    /// <summary>Sets the master volume, clamped to 0..1. While muted, the value is kept for <see cref="Unmute"/>.</summary>
    public void SetVolume(float volume)
    {
        if (float.IsNaN(volume))
        {
            return;
        }

        volume = Math.Clamp(volume, 0f, 1f);
        if (IsMuted)
        {
            _masterBeforeMute = volume;
            return;
        }

        MasterVolume = volume;
        _backend.SetMasterVolume(volume);
    }

    public void Mute()
    {
        if (IsMuted)
        {
            return;
        }

        _masterBeforeMute = MasterVolume;
        IsMuted = true;
        MasterVolume = 0f;
        _backend.SetMasterVolume(0f);
    }

    public void Unmute()
    {
        if (!IsMuted)
        {
            return;
        }

        IsMuted = false;
        MasterVolume = _masterBeforeMute;
        _backend.SetMasterVolume(MasterVolume);
    }

    /// <summary>
    /// Advances every active fade by one logic step and pushes the volumes to the backend; a
    /// <see cref="FadeOutAndStop"/> ramp that completes on this step stops its sound here.
    /// </summary>
    public void Update(float stepSeconds)
    {
        if (_fades.Count == 0)
        {
            return;
        }

        List<string>? finished = null;
        foreach (var (name, ramp) in _fades)
        {
            SendVolume(name, ramp.Advance(stepSeconds));
            if (ramp.IsComplete)
            {
                (finished ??= new List<string>()).Add(name);
            }
        }

        if (finished is not null)
        {
            foreach (var name in finished)
            {
                _fades.Remove(name);
                if (_stopWhenFaded.Remove(name))
                {
                    _backend.Stop(name);
                }
            }
        }
    }
}
