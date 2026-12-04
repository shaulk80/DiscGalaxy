namespace DiscGalaxy.Core;

/// <summary>
/// The ship and the practice drones bump like two bodies: where the hull overlaps a drone, both are pushed apart
/// by their mass shares (<see cref="DroneKnockParameters"/>), and their closing speed bounces back by the arena's
/// <see cref="ArenaLayout.Bounce"/>, as off an asteroid. No damage. A knocked drone also bounces off the asteroids
/// and the wall, then settles back onto its lane (<see cref="Drone.Recovered"/>). Broken drones are gone.
/// </summary>
public static class DroneCollisions
{
    /// <param name="hull">The hull outline in ship coordinates (<see cref="ShipParameters.HullShape"/>).</param>
    /// <param name="seconds">The time of the fight, for the drones' patrol velocity.</param>
    public static DroneBump Bump(ShipState ship, Polygon hull, IReadOnlyList<Drone> drones, ArenaLayout arena, double seconds)
    {
        var state = ship;
        var bumped = drones.ToArray();
        var share = arena.DroneKnock.ShipShare;
        for (var index = 0; index < bumped.Length; index++)
        {
            var drone = bumped[index];
            if (drone.IsBroken || ArenaCollisions.CircleContact(state, hull, drone.Shape) is not { } contact)
            {
                continue;
            }

            var into = (state.Velocity - drone.VelocityAt(seconds)).Dot(contact.Normal);
            var change = into < 0 ? contact.Normal * (-(1 + arena.Bounce) * into) : Vec2.Zero;
            state = state with { Position = state.Position + (contact.Push * share), Velocity = state.Velocity + (change * share) };
            bumped[index] = drone.Knocked(contact.Push * -(1 - share), change * -(1 - share));
        }

        return new DroneBump(state, bumped);
    }

    /// <summary>Puts a knocked drone back outside any asteroid and inside the wall, bouncing its drift off them.</summary>
    public static Drone KeepClear(Drone drone, ArenaLayout arena)
    {
        var clear = drone;
        foreach (var asteroid in arena.Asteroids)
        {
            var offset = clear.Position - asteroid.Shape.Center;
            var gap = offset.Length - asteroid.Radius - clear.Placement.Radius;
            if (gap < 0 && offset.Length > 0)
            {
                clear = Bounced(clear, offset * (1 / offset.Length), -gap, arena.Bounce);
            }
        }

        var reach = clear.Position.Length + clear.Placement.Radius - arena.Radius;
        if (reach > 0)
        {
            clear = Bounced(clear, clear.Position * (-1 / clear.Position.Length), reach, arena.Bounce);
        }

        return clear;
    }

    /// <param name="normal">Unit vector from the surface toward the free side.</param>
    private static Drone Bounced(Drone drone, Vec2 normal, double depth, double bounce)
    {
        var into = drone.Drift.Dot(normal);
        var change = into < 0 ? normal * (-(1 + bounce) * into) : Vec2.Zero;
        return drone.Knocked(normal * depth, change);
    }
}
