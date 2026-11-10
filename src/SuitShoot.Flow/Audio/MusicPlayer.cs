namespace SuitShoot.Flow;

/// <summary>
/// Music with System.Media.SoundPlayer semantics, as the 2009 game used it: the three players SP, HP and GP
/// (frmSuitShoot.cs:28-30) and only one sound playing at a time. Starting a sound first stops the one playing.
/// Whether a sound loops or plays once comes from its loop flag at load time; this class never calls SetLoop.
/// </summary>
public sealed class MusicPlayer(SoundManager sound)
{
    /// <summary>The sound last started and not yet stopped, or null.</summary>
    public string? Playing { get; private set; }

    /// <summary>
    /// <c>GP.PlayLooping()</c> (frmSuitShoot.cs:1736) and <c>HP.PlayLooping()</c> (frmSuitShoot.cs:2618): stops the
    /// current sound, then starts <paramref name="name"/>. An unloaded name is ignored and the current sound keeps
    /// playing.
    /// </summary>
    public void PlayLooping(string name) => StartAlone(name);

    /// <summary>
    /// <c>SP.Play()</c> (frmSuitShoot.cs:6606): plays once; like SoundPlayer.Play it replaces the current sound
    /// (stop first, then play). An unloaded name is ignored.
    /// </summary>
    public void Play(string name) => StartAlone(name);

    /// <summary>
    /// <c>HP.Stop()</c> (frmSuitShoot.cs:2466) and <c>GP.Stop()</c> (frmSuitShoot.cs:2547): stops
    /// <paramref name="name"/>, and clears <see cref="Playing"/> when it is that sound.
    /// </summary>
    public void Stop(string name)
    {
        sound.Stop(name);
        if (Playing == name)
        {
            Playing = null;
        }
    }

    private void StartAlone(string name)
    {
        if (!sound.IsLoaded(name))
        {
            return;
        }

        if (Playing is not null)
        {
            sound.Stop(Playing);
        }

        sound.Play(name);
        Playing = name;
    }
}
