namespace DiscGalaxy.Core;

/// <summary>
/// Spike of M5 (art direction): grows every hull by a factor as the data loads, so a larger ship can be flown before a
/// size goes into the data. The hull outlines, the shield rings (the ship's shield, an enemy's front shield) and the
/// practice drones grow; collisions follow, since they use the same shapes. Everything else, such as speeds,
/// distances and a raider's strike radius, stays as the data has it. The game grows hulls by 2 (decision 0017) until
/// M5 task 4 writes the grown sizes into the data and removes this.
/// </summary>
public static class HullScale
{
    public static ShipParameters Ship(ShipParameters ship, double factor)
    {
        return ship with
        {
            Hull = Corners(ship.Hull, factor),
            Shield = ship.Shield with { Radius = ship.Shield.Radius * factor },
        };
    }

    public static EnemyCatalog Enemies(EnemyCatalog catalog, double factor)
    {
        return catalog with { Enemies = [.. catalog.Enemies.Select(kind => Enemy(kind, factor))] };
    }

    public static ArenaLayout Arena(ArenaLayout arena, double factor)
    {
        return arena with { Drones = [.. arena.Drones.Select(drone => drone with { Radius = drone.Radius * factor })] };
    }

    private static EnemyKind Enemy(EnemyKind kind, double factor)
    {
        return kind with
        {
            Hull = Corners(kind.Hull, factor),
            FrontShield = kind.FrontShield is null ? null : kind.FrontShield with { Radius = kind.FrontShield.Radius * factor },
        };
    }

    private static List<HullPoint> Corners(IReadOnlyList<HullPoint> corners, double factor)
    {
        return [.. corners.Select(corner => new HullPoint(corner.X * factor, corner.Y * factor))];
    }
}
