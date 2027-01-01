namespace DiscGalaxy.Core;

/// <summary>Where an obstacle (an asteroid, the planet, the star, a circle of a piece of debris) may lie: wholly inside the arena and off the ship's start.</summary>
internal static class ObstaclePlacement
{
    /// <param name="name">How error messages name the obstacle, such as "asteroids[2]".</param>
    /// <returns>An error message naming the obstacle, or null when it lies well.</returns>
    public static string? Error(string name, Circle shape, ArenaLayout arena)
    {
        if (shape.Center.Length + shape.Radius > arena.Radius)
        {
            return $"'{name}' must lie wholly inside the arena ('radius').";
        }

        return ArenaPlacement.StartError(name, (shape.Center - arena.ShipStart).Length <= shape.Radius, arena);
    }
}
