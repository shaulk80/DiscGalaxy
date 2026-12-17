namespace DiscGalaxy.Core;

/// <summary>
/// Moves blast missiles for one step: each turns toward its target (<see cref="Missile.Steered"/>), then its path
/// is checked as a swept segment. It explodes where it first touches a target that is not yet broken, an asteroid or
/// the wall (<see cref="ShotImpacts"/>), or where it is when its time runs out (<see cref="Blasting"/>).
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

    private static Blast Explode(ITarget[] targets, Vec2 center, MissileParameters weapon, List<ShotHit> hits)
    {
        return Blasting.Explode(targets, center, weapon.Damage, weapon.BlastRadius, WeaponKind.Missile, hits);
    }
}
