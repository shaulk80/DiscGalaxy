namespace DiscGalaxy.Core;

/// <summary>
/// Where something round that the ship flies into (a pickup, the exit portal) may lie in the arena: wholly inside it,
/// clear of the arena center, where the ship starts, of the asteroids and of the practice drones' lanes.
/// </summary>
internal static class ArenaPlacement
{
    /// <param name="name">How error messages name the thing, such as "pickups.spots[1]" or "portal".</param>
    /// <returns>An error message naming the thing, or null when it lies well.</returns>
    public static string? Error(string name, Vec2 center, double radius, ArenaLayout arena)
    {
        var distance = center.Length;
        if (distance + radius > arena.Radius)
        {
            return $"'{name}' must lie wholly inside the arena ('radius').";
        }

        if (distance <= radius)
        {
            return $"'{name}' must not cover the arena center, where the ship starts.";
        }

        var blocking = arena.Asteroids.FirstOrDefault(asteroid => (asteroid.Shape.Center - center).Length <= asteroid.Radius + radius);
        if (blocking is not null)
        {
            return $"'{name}' must keep clear of the asteroid at ({blocking.X}, {blocking.Y}).";
        }

        var drone = arena.Drones.FirstOrDefault(placement => (placement.Lane.NearestPoint(center) - center).Length <= placement.Radius + radius);
        return drone is null ? null : $"'{name}' must keep clear of the lane of the drone at ({drone.X}, {drone.Y}).";
    }
}
