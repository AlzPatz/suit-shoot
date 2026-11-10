using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Graphics;

namespace SuitShoot.Tools;

/// <summary>
/// The debug smoke screen behind SUITSHOOT_DEBUG=1 (decision O1): one card per non-extra texture, in manifest order,
/// each shown for <see cref="StepsPerCard"/> steps (2 s), then round again. A card is a grey backdrop, the texture 1:1
/// at the top-left (bigger images are clipped by the screen), the four suit frames, a line across the bottom bar and
/// the shield's gradient ellipse, then one red line of text in each of the eight font files
/// (<see cref="FontSamples"/>). It records into an <see cref="ISpriteDraw"/> and, given a
/// <see cref="MusicPlayer"/>, starts happy.wav looping on its first step.
/// </summary>
public sealed class SmokeScreen(TextureTable textures, MusicPlayer? music = null)
{
    /// <summary>Steps per card: 120 fixed 1/60 s steps = 2 s.</summary>
    public const int StepsPerCard = 120;

    // ShieldSize = 60 (frmSuitShoot.cs:900); the 2009 colour list frmSuitShoot.cs:902-907 starts at
    // Color.FromArgb(60, 0, 255, 0) (:904) and fades to alpha 0.
    private const int ShieldSize = 60;

    /// <summary>
    /// One 2009 font field per baked file, in file order: arial5, arial7, arial8, arial9, arial11, xirod6, xirod7,
    /// xirod8 (<see cref="GameFonts.FileFor"/>).
    /// </summary>
    public static readonly GameFont[] FontSamples =
    [
        GameFont.BottomBorderSetText,
        GameFont.BottomBorder,
        GameFont.TopBorder,
        GameFont.LevelChange,
        GameFont.GameOver,
        GameFont.Retry,
        GameFont.Pause,
        GameFont.HighScoreTable,
    ];

    private int _step;

    /// <summary>The index into <see cref="TextureTable.Images"/> of the card the next <see cref="Step"/> draws.</summary>
    public int CardIndex => textures.Images.Count == 0 ? 0 : (_step / StepsPerCard) % textures.Images.Count;

    /// <summary>Records this step's card into <paramref name="draw"/>, then advances one step.</summary>
    public void Step(ISpriteDraw draw)
    {
        if (_step == 0)
        {
            // The title music, as HP.PlayLooping() (frmSuitShoot.cs:2618).
            music?.PlayLooping(SoundTable.Happy);
        }

        draw.FillRectangle(Argb.FromArgb(255, 64, 64, 64), 0, 0, CoordinateHelper.Width, CoordinateHelper.Height);

        if (textures.Images.Count > 0)
        {
            var image = textures.Images[CardIndex];
            draw.DrawImage(TextureTable.YakName(image.Png), 0, 0, image.Width, image.Height);
        }

        for (var i = 0; i < 4; i++)
        {
            draw.DrawFrame("Suits_4x19x22", i, 10 + (24 * i), 470);
        }

        draw.DrawLine(Argb.FromArgb(255, 255, 255), 0, 460, CoordinateHelper.Width, 460);
        draw.FillGradientEllipse(
            Argb.FromArgb(60, 0, 255, 0),
            Argb.FromArgb(0, 0, 255, 0),
            new Rect(120, 380, ShieldSize, ShieldSize));

        // One line per font file, red like the pause text's Brushes.Red (frmSuitShoot.cs:5961), at whole-pixel
        // points above the ellipse.
        for (var i = 0; i < FontSamples.Length; i++)
        {
            draw.DrawString(
                FontSamples[i],
                GameFonts.FileFor(FontSamples[i]) + " GAME PAUSED 0123456789",
                Argb.FromArgb(255, 0, 0),
                4,
                250 + (15 * i));
        }

        _step++;
    }
}
