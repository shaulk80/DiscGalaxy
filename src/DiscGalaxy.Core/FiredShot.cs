namespace DiscGalaxy.Core;

/// <summary>
/// A round fired, a missile launched, a beam's pulse or a shell fired or a mine laid in a step (<see cref="FightStep.Fired"/>), by the player's
/// ship or a target, for the game to show its muzzle flash and sound it. A held beam is not a shot: it burns while it
/// fires (<see cref="FightStep.Beams"/>) and sounds as its loop.
/// </summary>
/// <param name="Position">Where it left: the gun pod of the ship's slot, or the center of the target that fired it.</param>
/// <param name="Direction">Unit vector of the gun's aim; the shooter's own velocity, which the round carries, is left out.</param>
/// <param name="Kind">The weapon kind: <see cref="WeaponKind.Cannon"/> for every round, the targets' included; <see cref="WeaponKind.Shell"/> for a target's mortar shell and its thrown branch too, <see cref="WeaponKind.Missile"/> for a target's missile and <see cref="WeaponKind.Mine"/> for its mine; <see cref="WeaponKind.Beam"/> for a pulse.</param>
/// <param name="Shooter">Index of the target that fired it in <see cref="Fight.Targets"/>; null for the player's ship.</param>
/// <param name="Damage">
/// Hull points its rounds together (all the pellets of a scatter shot), or its missiles' blasts, take from what they hit;
/// the game sizes the flash by it.
/// </param>
/// <param name="Pellets">
/// Rounds or missiles the shot fired in a fan (<see cref="CannonParameters.Pellets"/>, <see cref="MissileParameters.Count"/>);
/// 1 for every other shot.
/// </param>
/// <param name="Sound">The id of the sound the weapon names in the data (<see cref="WeaponParameters.Sound"/>, a target's <see cref="IFiringCycle.Sound"/>); null when it names none.</param>
public readonly record struct FiredShot(Vec2 Position, Vec2 Direction, WeaponKind Kind, int? Shooter, double Damage, int Pellets = 1, string? Sound = null)
{
    public bool IsHostile => Shooter is not null;
}
