namespace DiscGalaxy.Core;

/// <summary>
/// What the arena does to a ship that flew into it: the hull is the ship's outline (<see cref="ShipParameters.Hull"/>),
/// turned with the ship; where it overlaps an asteroid or crosses the wall, the ship is put back against the
/// surface, and its speed into the surface bounces back by the arena's <see cref="ArenaLayout.Bounce"/> share.
/// Speed along the surface is kept, so a glancing hit slides. Turning a wing into a rock pushes the ship off it.
/// No damage (decision 0006). Practice drones bump the ship too (<see cref="TargetCollisions"/>).
/// </summary>
public static class ArenaCollisions
{
    /// <summary>Slack for rounding when a ship was just put against a surface.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>
    /// A push off one surface can, rarely, press the hull into another (a narrow gap, the tail notch), so the
    /// surfaces are checked again, at most this often.
    /// </summary>
    private const int MaxPasses = 4;

    /// <summary>
    /// Asteroids first, the wall last in every pass: where an asteroid and the wall squeeze the hull, the ship
    /// stays inside the arena and may touch the asteroid for a step.
    /// </summary>
    /// <param name="hull">The hull outline in ship coordinates (<see cref="ShipParameters.HullShape"/>).</param>
    public static ShipState Resolve(ShipState ship, Polygon hull, ArenaLayout arena)
    {
        var state = ship;
        for (var pass = 0; pass < MaxPasses; pass++)
        {
            var before = state;
            foreach (var asteroid in arena.Asteroids)
            {
                state = Bounced(state, CircleContact(state, hull, asteroid.Shape), arena.Bounce);
            }

            state = Bounced(state, WallContact(state, hull, arena.Radius), arena.Bounce);
            if (state == before)
            {
                break;
            }
        }

        return state;
    }

    /// <summary>True when the hull of a ship at that position and heading is inside the wall and touches no asteroid.</summary>
    public static bool IsClear(ShipState ship, Polygon hull, ArenaLayout arena)
    {
        return WallContact(ship, hull, arena.Radius) is null
            && arena.Asteroids.All(asteroid => CircleContact(ship, hull, asteroid.Shape) is null);
    }

    /// <summary>The corner farthest out decides: the arena is round, so the hull is inside when all its corners are.</summary>
    private static HullContact? WallContact(ShipState ship, Polygon hull, double wallRadius)
    {
        var farthest = hull.Placed(ship.Position, ship.Heading).Corners.MaxBy(corner => corner.Length);
        var distance = farthest.Length;
        if (distance <= wallRadius + Tolerance)
        {
            return null;
        }

        var inward = farthest * (-1 / distance);
        return new HullContact(inward * (distance - wallRadius), inward);
    }

    /// <summary>
    /// Where the hull overlaps a circle (an asteroid, a drone), or null. The hull's edge nearest to the circle's
    /// center decides. When the center is inside the hull (a deep hit), the ship is pushed out across that edge.
    /// </summary>
    internal static HullContact? CircleContact(ShipState ship, Polygon hull, Circle circle)
    {
        var placed = hull.Placed(ship.Position, ship.Heading);
        var inside = placed.Contains(circle.Center);
        var offset = placed.NearestPoint(circle.Center) - circle.Center;
        var distance = offset.Length;
        if (!inside && distance >= circle.Radius - Tolerance)
        {
            return null;
        }

        var away = distance > 0 ? offset * ((inside ? -1 : 1) / distance) : AwayFromCenter(ship, circle.Center);
        var depth = inside ? circle.Radius + distance : circle.Radius - distance;
        return new HullContact(away * depth, away);
    }

    /// <summary>For an edge exactly on the circle's center: away from the center, or back the way the tail points.</summary>
    private static Vec2 AwayFromCenter(ShipState ship, Vec2 center)
    {
        var offset = ship.Position - center;
        var distance = offset.Length;
        return distance > 0 ? offset * (1 / distance) : Vec2.FromAngle(ship.Heading + Math.PI);
    }

    /// <summary>Moves the ship out of the overlap and bounces the speed into the surface; no contact leaves it as it is.</summary>
    private static ShipState Bounced(ShipState state, HullContact? contact, double bounce)
    {
        if (contact is not { } hit)
        {
            return state;
        }

        var position = state.Position + hit.Push;
        var into = state.Velocity.Dot(hit.Normal);
        if (into >= 0)
        {
            return state with { Position = position };
        }

        var velocity = state.Velocity - (hit.Normal * ((1 + bounce) * into));
        return state with { Position = position, Velocity = velocity };
    }
}
