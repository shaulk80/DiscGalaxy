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
    Asteroid,
    Wall,
}
