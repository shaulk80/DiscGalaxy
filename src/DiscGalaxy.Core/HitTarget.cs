namespace DiscGalaxy.Core;

/// <summary>What a round, beam or blast ran into.</summary>
public enum HitTarget
{
    /// <summary>A drone or an enemy (<see cref="ITarget"/>).</summary>
    Target,

    /// <summary>An enemy's shield (<see cref="FrontShieldParameters"/>), which takes no damage.</summary>
    Shield,
    Asteroid,
    Wall,
}
