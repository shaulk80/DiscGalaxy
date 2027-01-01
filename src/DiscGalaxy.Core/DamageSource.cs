namespace DiscGalaxy.Core;

/// <summary>
/// What hurt the player's ship, as the result screen counts it: a kind of target and its attack. Every pirate
/// fighter's gun is one source, so the damage of a swarm adds up in one line. The planet and the star are sources without a target.
/// </summary>
/// <param name="Ship">A practice turret or an enemy (a plain practice drone has no attack); null for the planet and the star.</param>
/// <param name="Kind">The enemy's kind for <see cref="RosterShip.Enemy"/>; null for the practice targets, the planet and the star.</param>
public readonly record struct DamageSource(RosterShip? Ship, EnemyKind? Kind, ShipAttack Attack)
{
    /// <summary>The ship flew into the arena's planet (<see cref="PlanetLanding"/>).</summary>
    public static DamageSource PlanetImpact => new(null, null, ShipAttack.Impact);

    /// <summary>The ship was in the heat of the arena's star (<see cref="Burning"/>).</summary>
    public static DamageSource StarHeat => new(null, null, ShipAttack.Heat);
}
