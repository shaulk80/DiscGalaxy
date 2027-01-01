namespace DiscGalaxy.Core;

/// <summary>
/// How a target, or the arena's planet or star, hurt the player's ship (<see cref="DamageSource"/>). Bumps into targets, asteroids
/// and the wall do no damage (decision 0006), so they have no attack.
/// </summary>
public enum ShipAttack
{
    /// <summary>A round from its gun: a practice turret's, or an enemy's fixed forward gun.</summary>
    Gun,

    /// <summary>A raider's discharge at point-blank range (<see cref="ITarget.Strike"/>).</summary>
    Strike,

    /// <summary>The burst of a mortar's shell (<see cref="MortarFire"/>).</summary>
    Mortar,

    /// <summary>The blast of a launcher's missile (<see cref="HostileMissileFlight"/>).</summary>
    Missile,

    /// <summary>The blast of a layer's mine (<see cref="HostileMineField"/>).</summary>
    Mine,

    /// <summary>A hit of a thrower's spinning branch (<see cref="HostileBranchFlight"/>).</summary>
    Branch,

    /// <summary>A round of the ship's own that a thrower's branch sent back (<see cref="BranchScreen.Mirrored"/>).</summary>
    OwnRounds,

    /// <summary>The ship's own flight into the planet (<see cref="PlanetLanding"/>).</summary>
    Impact,

    /// <summary>The heat of the star (<see cref="Burning"/>).</summary>
    Heat,
}
