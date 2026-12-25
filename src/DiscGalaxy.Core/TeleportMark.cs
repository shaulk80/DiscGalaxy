namespace DiscGalaxy.Core;

/// <summary>Where an enemy is about to land (<see cref="TeleportPart"/>), for the arena and the HUD to show.</summary>
/// <param name="Shape">The marked spot, as wide as the circle round the enemy's hull.</param>
/// <param name="Progress">From 0 as the mark appears to 1 as the enemy lands.</param>
public readonly record struct TeleportMark(Circle Shape, double Progress)
{
    /// <summary>The marks of all targets that are about to teleport, in the order of the targets.</summary>
    public static IReadOnlyList<TeleportMark> Of(IReadOnlyList<ITarget> targets)
    {
        return [.. targets.OfType<Enemy>().Select(enemy => enemy.Mark).OfType<TeleportMark>()];
    }
}
