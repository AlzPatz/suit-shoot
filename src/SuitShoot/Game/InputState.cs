namespace SuitShoot.Game;

/// <summary>
/// The player's input for one fixed step: the 2009 button booleans (frmSuitShoot.cs:380-384) plus the mouse.
/// Real key and mouse sampling is P3d; this is the abstract state <see cref="PlayerModel.Step"/> reads.
/// </summary>
/// <remarks>
/// Keyboard (frmSuitShoot.cs:6211-6376): Right/Left arrows set RIGHT/LEFT (frmSuitShoot.cs:6244-6245), Up sets THRUST
/// (frmSuitShoot.cs:6246-6248), Space sets FIRE (frmSuitShoot.cs:6354), A sets SUPERGUN (frmSuitShoot.cs:6355); KeyUp
/// clears them (frmSuitShoot.cs:6371-6376).
/// Mouse (frmSuitShoot.cs:6761-6795): MouseMove sets the ship X directly (frmSuitShoot.cs:6763), the left button sets
/// FIRE and the right button sets THRUST (frmSuitShoot.cs:6784-6787), MouseUp clears them (frmSuitShoot.cs:6792-6795).
/// 2009 cleared RIGHT/LEFT after every frame (frmSuitShoot.cs:2019-2020), so keyboard steering ran on key auto-repeat;
/// here Left/Right mean "held this step" and P3d decides how to sample them.
/// </remarks>
/// <param name="Left">LEFT (frmSuitShoot.cs:380, :6245).</param>
/// <param name="Right">RIGHT (frmSuitShoot.cs:381, :6244).</param>
/// <param name="Thrust">THRUST from the Left Ctrl key (frmSuitShoot.cs:382; 2009 used Up, :6246-6248; moved to Left Ctrl
/// by decision 2026-11-11).</param>
/// <param name="Fire">FIRE from the Space key (frmSuitShoot.cs:383, :6354).</param>
/// <param name="SuperGun">SUPERGUN from the A key (frmSuitShoot.cs:384, :6355).</param>
/// <param name="MouseLeft">Left mouse button held: fires (frmSuitShoot.cs:6784, :6792).</param>
/// <param name="MouseRight">Right mouse button held: thrusts (frmSuitShoot.cs:6785-6787, :6793-6795).</param>
/// <param name="MouseMoved">A MouseMove happened since the last step (frmSuitShoot.cs:6761).</param>
/// <param name="MouseX">The game-pixel mouse X of that MouseMove (frmSuitShoot.cs:6763 <c>e.X</c>).</param>
public readonly record struct InputState(
    bool Left,
    bool Right,
    bool Thrust,
    bool Fire,
    bool SuperGun,
    bool MouseLeft,
    bool MouseRight,
    bool MouseMoved,
    double MouseX)
{
    /// <summary>The 2009 FIRE boolean: Space (frmSuitShoot.cs:6354) or the left mouse button (frmSuitShoot.cs:6784).</summary>
    public bool Firing => Fire || MouseLeft;

    /// <summary>The 2009 THRUST boolean: Left Ctrl (2009's Up, frmSuitShoot.cs:6246-6248) or the right mouse button (frmSuitShoot.cs:6785-6787).</summary>
    public bool Thrusting => Thrust || MouseRight;
}
