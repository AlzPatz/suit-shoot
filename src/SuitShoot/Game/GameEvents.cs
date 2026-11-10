namespace SuitShoot.Game;

/// <summary>
/// A fact raised by <see cref="GameModel.Step"/> for the effects and messages work (P1f). 2009 created the screen
/// messages and particles in place; here only the fact is raised. The numScreenMessages / MaxNumParticles guards and
/// the FlashingTextDisplay latches are P1f's and are not applied here.
/// </summary>
public abstract record GameEvent;

/// <summary>"WEAPON UPGRADED!" (frmSuitShoot.cs:3137), on a stage change that raises the gun type or power level.</summary>
public sealed record WeaponUpgraded : GameEvent;

/// <summary>The new stage's two messages when the pause between stages ends (frmSuitShoot.cs:4556-4559).</summary>
public sealed record StageMessages(string stageDescription, string stageMessage) : GameEvent;

/// <summary>"SUPER WEAPON ACTIVE: F*CK EM UP!" (frmSuitShoot.cs:1944), every step the super gun is running.</summary>
public sealed record SuperWeaponActive : GameEvent;

/// <summary>"Super Weapon Upgrade Collected" (frmSuitShoot.cs:3582).</summary>
public sealed record PowerUpCollected : GameEvent;

/// <summary>
/// A suit's death particles (frmSuitShoot.cs:3354-3360 for a bullet kill, :3455-3462 for a crash into the ship):
/// <paramref name="ParticleCount"/> particles at the suit's position with the given speeds.
/// </summary>
public sealed record SuitDestroyed(double X, double Y, double XSpeed, double YSpeed, int ParticleCount) : GameEvent;

/// <summary>The ship's death burst of numParticlesWhenDie particles at (X, Y) (frmSuitShoot.cs:2181-2188).</summary>
public sealed record PlayerExploded(double X, double Y) : GameEvent;
