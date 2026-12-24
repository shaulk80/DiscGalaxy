namespace DiscGalaxy.Core;

/// <summary>
/// Where the targets' shots reach the player's ship, shared by rounds (<see cref="HostileFire"/>), missiles
/// (<see cref="HostileMissileFlight"/>), mortar bursts (<see cref="MortarFire"/>), mines (<see cref="HostileMineField"/>) and thrown branches (<see cref="HostileBranchFlight"/>): at its raised shield's ring, or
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
    /// <param name="reflecting">True while Reflect runs, for what its ring meets too, such as a thrown branch; a real blast passes it.</param>
    public static Vec2? Blast(Ship ship, Blast blast, Polygon hull, ShieldParameters shield, bool reflecting = false)
    {
        if (ship.IsDestroyed)
        {
            return null;
        }

        var center = ship.Motion.Position;
        if (ship.Shield.On || reflecting)
        {
            var isInReach = (blast.Center - center).Length <= shield.Radius + blast.Radius;
            return isInReach ? shield.RingPoint(center, blast.Center) : null;
        }

        var nearest = hull.Contains(blast.Center) ? blast.Center : hull.NearestPoint(blast.Center);
        return (nearest - blast.Center).Length <= blast.Radius ? nearest : null;
    }
}
