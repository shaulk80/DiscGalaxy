namespace DiscGalaxy.Core;

/// <summary>
/// The heat of the arena's star (decision 0072): with each pulse (<see cref="HeatParameters"/>) it hits the ship and every target whose
/// middle is in it. For the ship it is a hit like any other: a raised shield takes what the bar can pay. A target's shield takes it
/// when it covers the side that faces the star, as with a blast (<see cref="ITarget.Guards"/>).
/// </summary>
public static class Burning
{
    /// <param name="before">Time since the fight started, before the step.</param>
    /// <param name="after">The same after it.</param>
    public static Burned Resolve(Ship ship, ShipParameters parameters, IReadOnlyList<ITarget> targets, ArenaLayout arena, double before, double after)
    {
        if (arena.Star is not { } star || !star.Heat.Pulses(before, after))
        {
            return new Burned(ship, null, targets, []);
        }

        var struck = Struck(ship, parameters, star);
        var burned = targets.ToArray();
        var burns = new List<BodyHit>();
        for (var index = 0; index < burned.Length; index++)
        {
            var target = burned[index];
            var damage = target.IsBroken ? 0 : star.DamageAt(target.Position);
            if (damage <= 0)
            {
                continue;
            }

            var shielded = target.Guards(star.Shape.Center);
            burned[index] = shielded ? target : target.Damaged(damage);
            burns.Add(new BodyHit(target.NearestPoint(star.Shape.Center), index, shielded, burned[index].IsBroken, damage));
        }

        return new Burned(struck?.Ship ?? ship, struck?.Hit, burned, burns);
    }

    /// <summary>The ship after the pulse, hit on the side that faces the star; null outside the heat.</summary>
    private static ShipStruck? Struck(Ship ship, ShipParameters parameters, Star star)
    {
        var damage = star.DamageAt(ship.Motion.Position);
        if (damage <= 0)
        {
            return null;
        }

        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var center = star.Shape.Center;
        var spot = ship.Shield.On ? parameters.Shield.RingPoint(ship.Motion.Position, center) : hull.NearestPoint(center);
        return ship.Struck(damage, spot, parameters.Shield, DamageSource.StarHeat);
    }
}
