namespace DiscGalaxy.Core;

/// <summary>
/// What hurt the player's ship, as the result screen counts it: a kind of target and its attack. Every pirate
/// fighter's gun is one source, so the damage of a swarm adds up in one line. The planet is a source without a target.
/// </summary>
/// <param name="Ship">A practice turret or an enemy (a plain practice drone has no attack); null for the planet.</param>
/// <param name="Kind">The enemy's kind for <see cref="RosterShip.Enemy"/>; null for the practice targets and the planet.</param>
public readonly record struct DamageSource(RosterShip? Ship, EnemyKind? Kind, ShipAttack Attack)
{
    /// <summary>The ship flew into the arena's planet (<see cref="PlanetLanding"/>).</summary>
    public static DamageSource PlanetImpact => new(null, null, ShipAttack.Impact);
}
