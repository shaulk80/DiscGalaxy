namespace DiscGalaxy.Core;

/// <summary>
/// What the arena does to a ship that flew into it: the ship's hull is a circle; where it overlaps an asteroid
/// or crosses the wall, it is put back against the surface, and its speed into the surface bounces back by the
/// arena's <see cref="ArenaLayout.Bounce"/> share. Speed along the surface is kept, so a glancing hit slides.
/// No damage (stage 1 has no hull damage until M3).
/// </summary>
public static class ArenaCollisions
{
    /// <summary>Slack for rounding when <see cref="IsClear"/> checks a ship that was just put against a surface.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>
    /// Asteroids first, the wall last: where an asteroid and the wall squeeze the hull, the ship stays inside the
    /// arena and may touch the asteroid for a step.
    /// </summary>
    public static ShipState Resolve(ShipState ship, double hullRadius, ArenaLayout arena)
    {
        var state = ship;
        foreach (var asteroid in arena.Asteroids)
        {
            state = OffAsteroid(state, hullRadius, asteroid.Shape, arena.Bounce);
        }

        return InsideWall(state, hullRadius, arena.Radius, arena.Bounce);
    }

    /// <summary>True when a hull at the position is inside the wall and touches no asteroid.</summary>
    public static bool IsClear(Vec2 position, double hullRadius, ArenaLayout arena)
    {
        var insideWall = position.Length + hullRadius <= arena.Radius + Tolerance;
        return insideWall && arena.Asteroids.All(asteroid => (position - asteroid.Shape.Center).Length >= asteroid.Radius + hullRadius - Tolerance);
    }

    private static ShipState InsideWall(ShipState state, double hullRadius, double wallRadius, double bounce)
    {
        var limit = Math.Max(0, wallRadius - hullRadius);
        var distance = state.Position.Length;
        if (distance <= limit)
        {
            return state;
        }

        var outward = state.Position * (1 / distance);
        return Bounced(state, outward * limit, outward * -1, bounce);
    }

    private static ShipState OffAsteroid(ShipState state, double hullRadius, Circle asteroid, double bounce)
    {
        var offset = state.Position - asteroid.Center;
        var reach = asteroid.Radius + hullRadius;
        var distance = offset.Length;
        if (distance >= reach)
        {
            return state;
        }

        // Exactly on the center there is no direction to push; send the ship back the way its tail points.
        var away = distance > 0 ? offset * (1 / distance) : Vec2.FromAngle(state.Heading + Math.PI);
        return Bounced(state, asteroid.Center + (away * reach), away, bounce);
    }

    /// <summary>Puts the ship at the contact point; the normal points from the surface toward the free side.</summary>
    private static ShipState Bounced(ShipState state, Vec2 contact, Vec2 normal, double bounce)
    {
        var into = state.Velocity.Dot(normal);
        if (into >= 0)
        {
            return state with { Position = contact };
        }

        var velocity = state.Velocity - (normal * ((1 + bounce) * into));
        return state with { Position = contact, Velocity = velocity };
    }
}
