namespace DiscGalaxy.Core;

/// <summary>
/// The ship and the targets (drones and enemies) bump like two bodies: where the hull overlaps a target
/// (<see cref="ITarget.Contact"/>), both are pushed apart by their mass shares (<see cref="ITarget.Mass"/>, a drone's
/// from <see cref="DroneKnockParameters"/>), and their closing speed bounces back by the arena's <see cref="ArenaLayout.Bounce"/>, as off
/// an asteroid. No damage, except from a target that rams (<see cref="ITarget.RamDamage"/>, a rushing raider): its
/// ram is noted for the ship to take (<see cref="Ramming"/>) and it moves on (<see cref="ITarget.Rammed"/>). A knocked drone also bounces off the asteroids and the wall, then settles back onto its
/// lane (<see cref="Drone.Recovered"/>); an enemy bounces off them in its own next step. Broken targets are gone.
/// </summary>
public static class TargetCollisions
{
    /// <param name="hull">The hull outline in ship coordinates (<see cref="ShipParameters.HullShape"/>).</param>
    public static TargetBump Bump(ShipState ship, Polygon hull, IReadOnlyList<ITarget> targets, ArenaLayout arena)
    {
        var state = ship;
        var bumped = targets.ToArray();
        var rams = new List<RamHit>();
        for (var index = 0; index < bumped.Length; index++)
        {
            var target = bumped[index];
            if (target.IsBroken || target.Contact(state, hull) is not { } contact)
            {
                continue;
            }

            if (target.RamDamage > 0)
            {
                rams.Add(new RamHit(target.NearestPoint(state.Position), target.RamDamage));
                target = target.Rammed();
            }

            var share = target.Mass is { } mass ? DroneKnockParameters.ShipShareOf(mass) : arena.DroneKnock.ShipShare;
            var into = (state.Velocity - target.Velocity).Dot(contact.Normal);
            var change = into < 0 ? contact.Normal * (-(1 + arena.Bounce) * into) : Vec2.Zero;
            state = state with { Position = state.Position + (contact.Push * share), Velocity = state.Velocity + (change * share) };
            bumped[index] = target.Knocked(contact.Push * -(1 - share), change * -(1 - share));
        }

        return new TargetBump(state, bumped, rams);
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
