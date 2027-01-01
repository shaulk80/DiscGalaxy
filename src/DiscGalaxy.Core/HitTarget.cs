namespace DiscGalaxy.Core;

/// <summary>What a round, beam or blast ran into.</summary>
public enum HitTarget
{
    /// <summary>A drone or an enemy (<see cref="ITarget"/>).</summary>
    Target,

    /// <summary>An enemy's shield (<see cref="FrontShieldParameters"/>), which takes no damage.</summary>
    Shield,

    /// <summary>A target's missile in flight (<see cref="HostileMissile"/>), which a few hull points shoot down.</summary>
    Missile,

    /// <summary>A mine a target laid (<see cref="HostileMine"/>), which a few hull points shoot too.</summary>
    Mine,

    /// <summary>A target's spinning branch, thrown or held (<see cref="BranchScreen"/>), which takes no damage.</summary>
    Branch,

    /// <summary>An asteroid, the planet, the star or a piece of debris, fixed or loose (<see cref="ArenaLayout.Cover"/>).</summary>
    Asteroid,
    Wall,
}
