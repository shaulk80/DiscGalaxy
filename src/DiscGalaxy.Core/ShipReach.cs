namespace DiscGalaxy.Core;

/// <summary>
/// Where the targets' shots reach the player's ship, shared by rounds (<see cref="HostileFire"/>), missiles
/// (<see cref="HostileMissileFlight"/>), mortar bursts (<see cref="MortarFire"/>), mines (<see cref="HostileMineField"/>) and beams (<see cref="CrossbeamFire"/>): at its raised shield's ring, or
/// else at its hull. A destroyed ship is not reached any more.
/// </summary>
public static class ShipReach
{
    /// <summary>
    /// Where the path meets the shield's ring, while the shield is raised or Reflect runs, or else the hull; null when
    /// it misses.
    /// </summary>
    /// <param name="hull">The hull outline where the ship is now.</param>
    /// <param name="reflecting">True while Reflect runs.</param>
    public static double? Meets(Ship ship, Segment path, Polygon hull, ShieldParameters shield, bool reflecting)
    {
        if (ship.IsDestroyed)
        {
            return null;
        }

        return ship.Shield.On || reflecting ? path.EntersAt(new Circle(ship.Motion.Position, shield.Radius)) : path.EntersAt(hull);
    }

    /// <summary>Where the blast reaches the ship: on its raised shield's ring, or at the hull point nearest the blast; null when it is out of reach.</summary>
    /// <param name="hull">The hull outline where the ship is now.</param>
    public static Vec2? Blast(Ship ship, Blast blast, Polygon hull, ShieldParameters shield)
    {
        if (ship.IsDestroyed)
        {
            return null;
        }

        var center = ship.Motion.Position;
        if (ship.Shield.On)
        {
            var isInReach = (blast.Center - center).Length <= shield.Radius + blast.Radius;
            return isInReach ? shield.RingPoint(center, blast.Center) : null;
        }

        var nearest = hull.Contains(blast.Center) ? blast.Center : hull.NearestPoint(blast.Center);
        return (nearest - blast.Center).Length <= blast.Radius ? nearest : null;
    }

    /// <summary>Where a beam along the line touches the ship: where it enters the raised shield's ring, or else the point of the line nearest the ship's center when it touches the hull; null when it misses.</summary>
    /// <param name="halfWidth">Pixels from the line to the beam's edge.</param>
    /// <param name="hull">The hull outline where the ship is now.</param>
    public static Vec2? Beam(Ship ship, Segment line, double halfWidth, Polygon hull, ShieldParameters shield)
    {
        if (ship.IsDestroyed)
        {
            return null;
        }

        var center = ship.Motion.Position;
        var nearest = line.NearestPoint(center);
        if (ship.Shield.On)
        {
            var enters = line.EntersAt(new Circle(center, shield.Radius)) is { } fraction ? line.PointAt(fraction) : nearest;
            return (nearest - center).Length <= shield.Radius + halfWidth ? enters : null;
        }

        var touches = line.EntersAt(hull) is not null || hull.Corners.Any(corner => (line.NearestPoint(corner) - corner).Length <= halfWidth);
        return touches ? nearest : null;
    }
}
