namespace DiscGalaxy.Core;

/// <summary>
/// What the arena does to a ship that flew into it: the hull is the ship's outline (<see cref="ShipParameters.Hull"/>),
/// turned with the ship; where it overlaps a fixed obstacle (<see cref="ArenaLayout.Fixed"/>) or crosses the wall, the ship is put back against the
/// surface, and its speed into the surface bounces back by the arena's <see cref="ArenaLayout.Bounce"/> share.
/// Speed along the surface is kept, so a glancing hit slides. Turning a wing into a rock pushes the ship off it.
/// No damage here (decision 0006); an impact on the planet hurts the player's ship (<see cref="PlanetLanding"/>). Practice drones bump the ship too (<see cref="TargetCollisions"/>).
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
    /// Obstacles first, the wall last in every pass: where an obstacle and the wall squeeze the hull, the ship
    /// stays inside the arena and may touch the obstacle for a step.
    /// </summary>
    /// <param name="hull">The hull outline in ship coordinates (<see cref="ShipParameters.HullShape"/>).</param>
    public static ShipState Resolve(ShipState ship, Polygon hull, ArenaLayout arena)
    {
        var state = ship;
        var reach = hull.Reach;
        for (var pass = 0; pass < MaxPasses; pass++)
        {
            var before = state;
            foreach (var obstacle in arena.Fixed)
            {
                if (IsNear(state, reach, obstacle))
                {
                    state = Bounced(state, FixedContact(state, hull, obstacle, arena.Planet), arena.Bounce);
                }
            }

            state = Bounced(state, WallContact(state, hull, arena.Radius), arena.Bounce);
            if (state == before)
            {
                break;
            }
        }

        return state;
    }

    /// <summary>True when the hull of a ship at that position and heading is inside the wall and touches no obstacle.</summary>
    public static bool IsClear(ShipState ship, Polygon hull, ArenaLayout arena)
    {
        var reach = hull.Reach;
        return WallContact(ship, hull, arena.Radius) is null
            && arena.Obstacles.Where(obstacle => IsNear(ship, reach, obstacle)).All(obstacle => CircleContact(ship, hull, obstacle) is null);
    }

    /// <summary>
    /// False when the hull cannot touch the circle, whichever way it is turned. An arena has hundreds of circles, and
    /// placing the hull (<see cref="CircleContact"/>) for each of them costs far more than this.
    /// </summary>
    /// <param name="reach">From the ship's middle to the hull's farthest corner (<see cref="Polygon.Reach"/>).</param>
    private static bool IsNear(ShipState ship, double reach, Circle circle)
    {
        return (circle.Center - ship.Position).Length <= circle.Radius + reach;
    }

    /// <summary>
    /// Where the hull overlaps a fixed obstacle, or null. The planet pushes the ship straight up from its middle, wherever the
    /// hull met it: pushed off a wing tip that touched first, a ship that gravity presses down would slide round the planet for ever.
    /// </summary>
    private static HullContact? FixedContact(ShipState ship, Polygon hull, Circle obstacle, Planet? planet)
    {
        var contact = CircleContact(ship, hull, obstacle);
        if (contact is not { } hit || planet is null || obstacle != planet.Shape)
        {
            return contact;
        }

        var up = AwayFromCenter(ship, obstacle.Center);
        var share = hit.Normal.Dot(up);
        return share > 0 ? new HullContact(up * (hit.Push.Length / share), up) : contact;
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
    /// Where the hull overlaps a circle (an obstacle, a drone), or null. The hull's edge nearest to the circle's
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
    internal static Vec2 AwayFromCenter(ShipState ship, Vec2 center)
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
