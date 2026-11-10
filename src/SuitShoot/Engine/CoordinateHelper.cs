using System.Numerics;

namespace SuitShoot.Engine;

/// <summary>
/// The single place that maps the 2009 game's coordinates to yak2d's. Game code passes the 2009 numbers unchanged
/// and nothing else in the app subtracts the half-screen offsets.
/// </summary>
/// <remarks>
/// Spaces:
/// <list type="bullet">
/// <item><b>Game</b>: top-left origin, y down, pixels, as GDI+ drew into the 300×510 back buffer
/// (300×450 play area + 60 px bottom bar).</item>
/// <item><b>yak2d screen/world</b>: centre origin, y up, at a 300×510 virtual resolution (camera at the origin,
/// zoom 1).</item>
/// </list>
/// </remarks>
public static class CoordinateHelper
{
    /// <summary>Game width: <c>GAMEWIDTH = 300</c> (frmSuitShoot.cs:49).</summary>
    public const float Width = 300f;

    /// <summary>Play-area height: <c>GAMEHEIGHT = 450</c> (frmSuitShoot.cs:50).</summary>
    public const float GameHeight = 450f;

    /// <summary>Bottom bar height: <c>BOTTOMBARHEIGHT = 60</c> (frmSuitShoot.cs:52).</summary>
    public const float BottomBarHeight = 60f;

    /// <summary>Back-buffer height: GAMEHEIGHT + BOTTOMBARHEIGHT = 510 (frmSuitShoot.cs:50-52).</summary>
    public const float Height = GameHeight + BottomBarHeight;

    /// <summary>Half of <see cref="Width"/> (frmSuitShoot.cs:49).</summary>
    public const float HalfWidth = Width / 2f;

    /// <summary>Half of <see cref="Height"/> (frmSuitShoot.cs:50-52).</summary>
    public const float HalfHeight = Height / 2f;

    /// <summary>Game pixels (top-left, y down) to yak2d screen/world (centre, y up): x − 150, 255 − y.</summary>
    public static Vector2 GameToScreen(float x, float y) => new(x - HalfWidth, HalfHeight - y);

    public static Vector2 GameToScreen(Vector2 game) => GameToScreen(game.X, game.Y);

    /// <summary>yak2d screen/world to game pixels: x + 150, 255 − y.</summary>
    public static Vector2 ScreenToGame(float x, float y) => new(x + HalfWidth, HalfHeight - y);

    public static Vector2 ScreenToGame(Vector2 screen) => ScreenToGame(screen.X, screen.Y);
}
