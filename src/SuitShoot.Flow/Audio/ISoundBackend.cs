namespace SuitShoot.Flow;

/// <summary>
/// The audio device seam. <see cref="MiniAudioBackend"/> is the real implementation; tests use an in-memory fake.
/// </summary>
public interface ISoundBackend
{
    /// <summary>
    /// Loads <paramref name="path"/> under <paramref name="name"/>. <paramref name="streamFromDisk"/> streams the file
    /// instead of decoding it into memory (per sound, so long WAV loops can stream too).
    /// </summary>
    void Load(string name, string path, bool loop, bool streamFromDisk, float volume);
    void Play(string name);
    void Stop(string name);
    void SetVolume(string name, float volume);
    void SetLoop(string name, bool loop);
    void SetMasterVolume(float volume);
}
