namespace DiscGalaxy.Core;

/// <summary>Where an obstacle (an asteroid, the planet, a circle of a piece of debris) may lie: wholly inside the arena and off its center, where the ship starts.</summary>
internal static class ObstaclePlacement
{
    /// <param name="name">How error messages name the obstacle, such as "asteroids[2]".</param>
    /// <returns>An error message naming the obstacle, or null when it lies well.</returns>
    public static string? Error(string name, Circle shape, double arenaRadius)
    {
        var distance = shape.Center.Length;
        if (distance + shape.Radius > arenaRadius)
        {
            return $"'{name}' must lie wholly inside the arena ('radius').";
        }

        return distance <= shape.Radius ? $"'{name}' must not cover the arena center, where the ship starts." : null;
    }
}
