namespace DiscGalaxy.Core;

/// <summary>
/// A round fired or a missile launched in a step (<see cref="FightStep.Fired"/>), by the player's ship or a target,
/// for the game to show its muzzle flash. A beam is not a shot: it burns while it fires (<see cref="FightStep.Beams"/>).
/// </summary>
/// <param name="Position">Where it left: the gun pod of the ship's slot, or the center of the target that fired it.</param>
/// <param name="Direction">Unit vector of the gun's aim; the shooter's own velocity, which the round carries, is left out.</param>
/// <param name="Kind">The weapon kind: <see cref="WeaponKind.Cannon"/> for every round, the targets' included.</param>
/// <param name="Shooter">Index of the target that fired it in <see cref="Fight.Targets"/>; null for the player's ship.</param>
/// <param name="Damage">
/// Hull points its rounds together (all the pellets of a scatter shot), or its missile's blast, take from what they hit;
/// the game sizes the flash by it.
/// </param>
/// <param name="Pellets">Rounds the shot fired in a fan (<see cref="CannonParameters.Pellets"/>); 1 for every other shot.</param>
public readonly record struct FiredShot(Vec2 Position, Vec2 Direction, WeaponKind Kind, int? Shooter, double Damage, int Pellets = 1)
{
    public bool IsHostile => Shooter is not null;

    /// <summary>A shot of several rounds in a fan, such as the scatter gun's.</summary>
    public bool IsScatter => Pellets > 1;
}
