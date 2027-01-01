namespace DiscGalaxy.Core;

/// <summary>
/// Where the groups of a fight with drawn starts may begin (<see cref="GroupPlacer"/>). Shared by the random fight
/// (<see cref="RandomFight"/>) and the custom fight (<see cref="CustomFight"/>);
/// an arena whose ship does not start in the center brings its own (<see cref="ArenaStart"/>).
/// </summary>
public interface IGroupStarts
{
    /// <summary>The least distance, in pixels, from the ship's start to a group's middle.</summary>
    double Nearest { get; }

    /// <summary>The greatest distance from the ship's start to a group's middle.</summary>
    double Farthest { get; }

    /// <summary>The least distance, in pixels, between the starts of two groups.</summary>
    double Apart { get; }
}
