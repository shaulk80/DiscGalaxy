namespace DiscGalaxy.Core;

/// <summary>What a round ran into.</summary>
public enum HitTarget
{
    /// <summary>A drone or an enemy (<see cref="ITarget"/>).</summary>
    Target,
    Asteroid,
    Wall,
}
