namespace DiscGalaxy.Core;

/// <summary>
/// Moves blast missiles for one step: each turns toward its target (<see cref="Missile.Steered"/>), then its path
/// is checked as a swept segment. It explodes where it first touches a drone that is not yet broken, an asteroid or
/// the wall (<see cref="ShotImpacts"/>), or where it is when its time runs out. The blast takes the weapon's damage
/// from every drone that is not yet broken and reaches into its radius; it does not hurt the player's ship.
/// </summary>
public static class MissileFlight
{
    public static MissilesResolved Step(IReadOnlyList<Missile> missiles, IReadOnlyList<Drone> drones, ArenaLayout arena, double deltaSeconds)
    {
        var targets = drones.ToArray();
        var flying = new List<Missile>();
        var hits = new List<ShotHit>();
        var blasts = new List<Blast>();
        foreach (var launched in missiles)
        {
            var missile = launched.Steered(targets, deltaSeconds);
            var path = new Segment(missile.Position, missile.Position + (missile.Velocity * Math.Min(deltaSeconds, missile.SecondsLeft)));
            var left = missile.SecondsLeft - deltaSeconds;
            if (ShotImpacts.First(path, targets, arena) is { } impact)
            {
                blasts.Add(Explode(targets, path.PointAt(impact.Fraction), missile.Weapon, hits));
            }
            else if (left > 0)
            {
                flying.Add(missile with { Position = path.To, SecondsLeft = left });
            }
            else
            {
                blasts.Add(Explode(targets, path.To, missile.Weapon, hits));
            }
        }

        return new MissilesResolved(flying, targets, hits, blasts);
    }

    /// <param name="drones">The drones, changed in place.</param>
    /// <param name="hits">Gets one hit for every drone the blast reaches.</param>
    private static Blast Explode(Drone[] drones, Vec2 center, MissileParameters weapon, List<ShotHit> hits)
    {
        for (var index = 0; index < drones.Length; index++)
        {
            var drone = drones[index];
            var offset = center - drone.Position;
            var distance = offset.Length;
            var radius = drone.Placement.Radius;
            if (drone.IsBroken || distance > weapon.BlastRadius + radius)
            {
                continue;
            }

            drones[index] = drone.Damaged(weapon.Damage);
            var edge = distance > radius ? drone.Position + (offset * (radius / distance)) : center;
            hits.Add(new ShotHit(edge, HitTarget.Drone, index, drones[index].IsBroken));
        }

        return new Blast(center, weapon.BlastRadius);
    }
}
