namespace DiscGalaxy.Core;

/// <summary>Whose hull a bar shows (<see cref="HullBar"/>), which decides its color.</summary>
public enum HullBarKind
{
    /// <summary>A practice target or an enemy.</summary>
    Target,

    /// <summary>An enemy whose hull is coming back, by its own repairs or a mender's (<see cref="Mending"/>).</summary>
    Repaired,

    /// <summary>The player's ship.</summary>
    Player,
}
