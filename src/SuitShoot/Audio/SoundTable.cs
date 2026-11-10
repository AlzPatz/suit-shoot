using SuitShoot.Flow;

namespace SuitShoot.Audio;

/// <summary>One sound: its name, file under <see cref="SoundTable.AudioFolder"/>, loop flag and stream flag.</summary>
public readonly record struct SoundEntry(string Name, string File, bool Loop, bool Stream);

/// <summary>
/// The three 2009 sounds, the System.Media.SoundPlayer instances SP, HP and GP (frmSuitShoot.cs:28-30). Files are
/// relative to <see cref="AudioFolder"/>, which the csproj copies into the build output. SoundPlayer had no volume,
/// so every sound loads at volume 1.
/// </summary>
public static class SoundTable
{
    public const string AudioFolder = "assets/audio";

    /// <summary>HP: the title music, looped (frmSuitShoot.cs:29, :2618).</summary>
    public const string Happy = "happy";

    /// <summary>GP: the in-game music, looped (frmSuitShoot.cs:30, :1736).</summary>
    public const string Git = "git";

    /// <summary>SP: the embedded Test.wav, played once by debug key <c>i</c> (frmSuitShoot.cs:28, :6606).</summary>
    public const string Test = "test";

    public static readonly IReadOnlyList<SoundEntry> Entries =
    [
        // HP = new SoundPlayer(StartupPath\happy.wav) (frmSuitShoot.cs:29); looped, streamed from disk.
        new(Happy, "happy.wav", true, true),
        // GP = new SoundPlayer(StartupPath\git.wav) (frmSuitShoot.cs:30); looped, streamed from disk.
        new(Git, "git.wav", true, true),
        // SP = new SoundPlayer(embedded WAVS.Test.wav) (frmSuitShoot.cs:28); once, decoded into memory.
        new(Test, "Test.wav", false, false),
    ];

    /// <summary>The file's path relative to the output folder, '/'-separated.</summary>
    public static string PathUnderOutput(string file) => AudioFolder + "/" + file;

    /// <summary>
    /// Loads every entry from under <paramref name="baseDirectory"/>; a sound whose load throws (missing or
    /// undecodable file) gets one line in <paramref name="log"/> and is skipped, so later calls on it do nothing.
    /// </summary>
    public static void LoadAll(SoundManager sound, string baseDirectory, TextWriter log)
    {
        foreach (var e in Entries)
        {
            var path = Path.Combine(baseDirectory, PathUnderOutput(e.File).Replace('/', Path.DirectorySeparatorChar));
            try
            {
                sound.Load(e.Name, path, e.Loop, e.Stream, 1f);
            }
            catch (Exception ex)
            {
                log.WriteLine("audio load failed: " + e.Name + " (" + path + "): " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }
}
