namespace DiscGalaxy.Core;

/// <summary>
/// Picks where a teleporting enemy lands (<see cref="TeleportPart"/>, decision 0060): at its distance from
/// where the ship will be then if it flies straight on, on a side the pilot cannot foresee. The same fight always gives the same spot: the side comes from where the ship is and the
/// time, not from a dice roll that would have to be kept.
/// </summary>
internal static class TeleportSpots
{
    /// <summary>How many sides are tried; spread by the golden angle, they lie close all round the ship.</summary>
    private const int Tries = 32;

    /// <summary>Radians between two tries, the golden angle, so each lies far from those before it.</summary>
    private const double GoldenAngle = 2.399963229728653;

    /// <summary>Radians round the ship between where the enemy is and its spot, at least: two shots in a row come from different sides.</summary>
    private const double LeastTurn = Math.PI / 3;

    /// <summary>
    /// The first spot tried that has a clear line to the ship; without any, the first that is free; null when there is no
    /// free one either. A free spot lies wholly inside the wall, off the asteroids, a planet, a star's heat and the mines the enemy avoids, and on another side of the ship than the enemy is.
    /// </summary>
    /// <param name="markSeconds">Seconds until it lands.</param>
    public static Vec2? Choose(Enemy enemy, TeleportPart part, double markSeconds, Surroundings around)
    {
        var ship = ShipThen(around, markSeconds);
        var first = Side(around);
        var free = Enumerable.Range(0, Tries)
            .Select(attempt => ship + part.Offset(first + (attempt * GoldenAngle)))
            .Where(spot => IsFree(enemy, part, spot, around) && IsAnotherSide(enemy.Position - ship, spot - ship))
            .ToList();
        if (free.Count == 0)
        {
            return null;
        }

        var clear = free.FindIndex(spot => !around.Arena.Blocks(spot, ship));
        return free[Math.Max(0, clear)];
    }

    /// <summary>Where the ship will be if it flies straight on, inside the wall.</summary>
    private static Vec2 ShipThen(Surroundings around, double seconds)
    {
        var then = around.Ship.Position + (around.Ship.Velocity * seconds);
        return then.Length <= around.Arena.Radius ? then : then * (around.Arena.Radius / then.Length);
    }

    private static bool IsFree(Enemy enemy, TeleportPart part, Vec2 spot, Surroundings around)
    {
        var arena = around.Arena;
        var room = enemy.Shape.Radius + part.Clearance;
        return spot.Length + room <= arena.Radius
            && (arena.Hazard is not { } hazard || (spot - hazard.Zone.Center).Length >= hazard.Zone.Radius + room)
            && arena.Obstacles.All(obstacle => (spot - obstacle.Center).Length >= obstacle.Radius + room)
            && MineWatch.Rooms(enemy, around).All(mine => (spot - mine.Center).Length >= mine.Radius + part.Clearance);
    }

    private static bool IsAnotherSide(Vec2 from, Vec2 to)
    {
        return Math.Abs(Math.IEEERemainder(to.Angle - from.Angle, Math.Tau)) >= LeastTurn;
    }

    /// <summary>
    /// Radians, the side tried first. Two enemies that recharge in step mark their spots in the same step, so
    /// neighbors in the fight's list start on opposite sides of the ship and do not land on one spot.
    /// </summary>
    private static double Side(Surroundings around)
    {
        var state = 0UL;
        double[] parts = [around.Ship.Position.X, around.Ship.Position.Y, around.Seconds];
        foreach (var part in parts)
        {
            state = SplitMix.Mix(state ^ BitConverter.DoubleToUInt64Bits(part));
        }

        return (SplitMix.NextUnit(ref state) * Math.Tau) + (around.Self * Math.PI);
    }
}
