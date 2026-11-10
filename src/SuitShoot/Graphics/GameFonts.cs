namespace SuitShoot.Graphics;

/// <summary>
/// The 14 GDI+ <c>Font</c> fields of frmSuitShoot.cs:184-198 (all Regular). Each maps to a baked file through
/// <see cref="GameFonts.FileFor"/>, as in the fonts asset's index.md table.
/// </summary>
public enum GameFont
{
    /// <summary><c>fontTopBorder</c>, Arial 8 (frmSuitShoot.cs:184).</summary>
    TopBorder,

    /// <summary><c>fontBottomBorderSetText</c>, Arial 5 (frmSuitShoot.cs:185).</summary>
    BottomBorderSetText,

    /// <summary><c>fontBottomBorder</c>, Arial 7 (frmSuitShoot.cs:186).</summary>
    BottomBorder,

    /// <summary><c>fontHighScoreTable</c>, Xirod 8 (frmSuitShoot.cs:187).</summary>
    HighScoreTable,

    /// <summary><c>fontEnterName</c>, Xirod 8 (frmSuitShoot.cs:188).</summary>
    EnterName,

    /// <summary><c>fontRetry</c>, Xirod 6 (frmSuitShoot.cs:189).</summary>
    Retry,

    /// <summary><c>fontPause</c>, Xirod 7 (frmSuitShoot.cs:190).</summary>
    Pause,

    /// <summary><c>fontGAMEOVER</c>, Arial 11 (frmSuitShoot.cs:191).</summary>
    GameOver,

    /// <summary><c>fontLevelChange</c>, Arial 9 (frmSuitShoot.cs:193).</summary>
    LevelChange,

    /// <summary><c>fontPowerUpCollected</c>, Arial 8 (frmSuitShoot.cs:194).</summary>
    PowerUpCollected,

    /// <summary><c>fontWeaponUpgrade</c>, Arial 8 (frmSuitShoot.cs:195).</summary>
    WeaponUpgrade,

    /// <summary><c>fontLowShieldsAndHull</c>, Arial 8 (frmSuitShoot.cs:196).</summary>
    LowShieldsAndHull,

    /// <summary><c>fontLowWeapon</c>, Arial 7 (frmSuitShoot.cs:197).</summary>
    LowWeapon,

    /// <summary><c>fontTimeLeft</c>, Arial 7 (frmSuitShoot.cs:198).</summary>
    TimeLeft,
}

/// <summary>
/// The eight baked font files (fonts asset suit-shoot-fonts), where they are in the build output, and which file each
/// 2009 field uses. Arial is baked from Liberation Sans, Xirod from Xirod 3.001 (licences in assets/fonts/licences/).
/// </summary>
public static class GameFonts
{
    /// <summary>The fonts' folder under the output folder (the csproj copies the repo's assets/** there).</summary>
    public const string Folder = "assets/fonts";

    /// <summary>
    /// Every file and its <c>info size=</c> in px (GDI+'s em at 96 dpi, pt × 96/72 rounded; index.md table), so text
    /// draws at scale 1. The digit in the name is the 2009 point size.
    /// </summary>
    public static readonly IReadOnlyList<(string Name, float Size)> All =
    [
        ("arial5", 7f),
        ("arial7", 9f),
        ("arial8", 11f),
        ("arial9", 12f),
        ("arial11", 15f),
        ("xirod6", 8f),
        ("xirod7", 9f),
        ("xirod8", 11f),
    ];

    /// <summary>The file (without extension) for a 2009 field, as the fonts asset's index.md table maps it.</summary>
    public static string FileFor(GameFont font) => font switch
    {
        GameFont.BottomBorderSetText => "arial5",
        GameFont.BottomBorder => "arial7",
        GameFont.LowWeapon => "arial7",
        GameFont.TimeLeft => "arial7",
        GameFont.TopBorder => "arial8",
        GameFont.PowerUpCollected => "arial8",
        GameFont.WeaponUpgrade => "arial8",
        GameFont.LowShieldsAndHull => "arial8",
        GameFont.LevelChange => "arial9",
        GameFont.GameOver => "arial11",
        GameFont.Retry => "xirod6",
        GameFont.Pause => "xirod7",
        GameFont.HighScoreTable => "xirod8",
        GameFont.EnterName => "xirod8",
        _ => throw new ArgumentOutOfRangeException(nameof(font), font, "not a 2009 font field"),
    };

    /// <summary>The .fnt path under the output folder, e.g. "assets/fonts/xirod7.fnt".</summary>
    public static string FntRelativePath(string name) => Folder + "/" + name + ".fnt";

    /// <summary>The page png under the output folder, e.g. "assets/fonts/xirod7_0.png" (one page per font).</summary>
    public static string PageRelativePath(string name) => Folder + "/" + name + "_0.png";

    /// <summary>
    /// The yak2d texture name of a font's page, relative to <see cref="SuitShootApp.TextureFolderRoot"/>
    /// ("assets/images"): "fonts/&lt;name&gt;_0". The csproj links the page pngs a second time to
    /// assets/images/fonts/ in the output.
    /// </summary>
    public static string PageYakName(BitmapFont font) => "fonts/" + font.PageTextureName(0);

    /// <summary>Loads every font in <see cref="All"/> from <paramref name="baseDirectory"/>, keyed by name.</summary>
    public static IReadOnlyDictionary<string, BitmapFont> Load(string baseDirectory)
    {
        var fonts = new Dictionary<string, BitmapFont>(StringComparer.Ordinal);
        foreach (var (name, size) in All)
        {
            var path = Path.Combine(baseDirectory, FntRelativePath(name).Replace('/', Path.DirectorySeparatorChar));
            fonts[name] = BitmapFont.Load(name, size, path);
        }

        return fonts;
    }
}
