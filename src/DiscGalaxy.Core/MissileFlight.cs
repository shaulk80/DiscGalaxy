namespace DiscGalaxy.Core;

/// <summary>
/// Moves blast missiles for one step: each turns toward its target (<see cref="Missile.Steered"/>), then its path
/// is checked as a swept segment. It explodes where it first touches a target that is not yet broken, an asteroid or
/// the wall (<see cref="ShotImpacts"/>), or where it is when its time runs out. The blast takes the weapon's damage
/// from every target that is not yet broken and reaches into its radius; it does not hurt the player's ship.
/// </summary>
public static class MissileFlight
{
    public static MissilesResolved Step(IReadOnlyList<Missile> missiles, IReadOnlyList<ITarget> targets, ArenaLayout arena, double deltaSeconds)
    {
        var struck = targets.ToArray();
        var flying = new List<Missile>();
        var hits = new List<ShotHit>();
        var blasts = new List<Blast>();
        foreach (var launched in missiles)
        {
            var missile = launched.Steered(struck, deltaSeconds);
            var path = new Segment(missile.Position, missile.Position + (missile.Velocity * Math.Min(deltaSeconds, missile.SecondsLeft)));
            var left = missile.SecondsLeft - deltaSeconds;
            if (ShotImpacts.First(path, struck, arena) is { } impact)
            {
                blasts.Add(Explode(struck, path.PointAt(impact.Fraction), missile.Weapon, hits));
            }
            else if (left > 0)
            {
                flying.Add(missile with { Position = path.To, SecondsLeft = left });
            }
            else
            {
                blasts.Add(Explode(struck, path.To, missile.Weapon, hits));
            }
        }

        return new MissilesResolved(flying, struck, hits, blasts);
    }

    /// <param name="targets">The targets, changed in place.</param>
    /// <param name="hits">Gets one hit for every target the blast reaches.</param>
    private static Blast Explode(ITarget[] targets, Vec2 center, MissileParameters weapon, List<ShotHit> hits)
    {
        for (var index = 0; index < targets.Length; index++)
        {
            var target = targets[index];
            var offset = center - target.Position;
            var distance = offset.Length;
            var radius = target.Shape.Radius;
            if (target.IsBroken || distance > weapon.BlastRadius + radius)
            {
                continue;
            }

            targets[index] = target.Damaged(weapon.Damage);
            var edge = distance > radius ? target.Position + (offset * (radius / distance)) : center;
            hits.Add(new ShotHit(edge, HitTarget.Target, index, targets[index].IsBroken));
        }

        return new Blast(center, weapon.BlastRadius);
    }
}
