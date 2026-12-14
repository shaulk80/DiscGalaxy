namespace DiscGalaxy.Core;

/// <summary>
/// A round fired or a missile launched in a step (<see cref="FightStep.Fired"/>), by the player's ship or a target,
/// for the game to show its muzzle flash. A beam is not a shot: it burns while it fires (<see cref="FightStep.Beams"/>).
/// </summary>
/// <param name="Position">Where it left: the gun pod of the ship's slot, or the center of the target that fired it.</param>
/// <param name="Direction">Unit vector of the gun's aim; the shooter's own velocity, which the round carries, is left out.</param>
/// <param name="Kind">The weapon kind: <see cref="WeaponKind.Cannon"/> for every round, the targets' included.</param>
/// <param name="Shooter">Index of the target that fired it in <see cref="Fight.Targets"/>; null for the player's ship.</param>
/// <param name="Damage">Hull points its round, or its missile's blast, takes from what it hits; the game sizes the flash by it.</param>
public readonly record struct FiredShot(Vec2 Position, Vec2 Direction, WeaponKind Kind, int? Shooter, double Damage)
{
    public bool IsHostile => Shooter is not null;
}
