namespace SuitShoot.Game;

/// <summary>The player's gun types (frmSuitShoot.cs:483-486), 2009 names kept.</summary>
public enum GunType
{
    SINGLE, DOUBLE, TRIPLE
}

/// <summary>
/// One player bullet the 2009 fire code would have created: the arguments of <c>new Bullet(x, y, xSpeed, ySpeed,
/// colourType)</c> at frmSuitShoot.cs:6487-6549. P1e feeds these into the bullet pool.
/// </summary>
/// <param name="ColourType">The power level at the shot: BLUE, RED or YELLOW (GameConstants, frmSuitShoot.cs:81-83).</param>
public readonly record struct ShotEvent(double X, double Y, double XSpeed, double YSpeed, int ColourType);

/// <summary>
/// The three warnings UpdateEnergies raised as FlashingTextDisplays: LOW POWER (frmSuitShoot.cs:2129), HULL CRITICAL
/// (frmSuitShoot.cs:2228) and SHIELD CRITICAL (frmSuitShoot.cs:2241). P1f turns them into displays and applies the
/// FlashingTextDisplay latches.
/// </summary>
public enum PlayerWarning
{
    LowPower, HullCritical, ShieldCritical
}
