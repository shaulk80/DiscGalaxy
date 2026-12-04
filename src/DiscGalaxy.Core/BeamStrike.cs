namespace DiscGalaxy.Core;

/// <summary>
/// Beams hit at once: each ray stops at the first thing on it (<see cref="ShotImpacts"/>), a drone that is not yet
/// broken (it loses the step's damage), an asteroid or the wall, and is drawn only up to there.
/// </summary>
public static class BeamStrike
{
    public static BeamsResolved Resolve(IReadOnlyList<BeamShot> shots, IReadOnlyList<Drone> drones, ArenaLayout arena)
    {
        var targets = drones.ToArray();
        var beams = new List<Segment>();
        var hits = new List<ShotHit>();
        foreach (var shot in shots)
        {
            if (ShotImpacts.First(shot.Ray, targets, arena) is not { } impact)
            {
                beams.Add(shot.Ray);
                continue;
            }

            var end = shot.Ray.PointAt(impact.Fraction);
            beams.Add(shot.Ray with { To = end });
            hits.Add(ShotImpacts.Strike(targets, impact, end, shot.Damage));
        }

        return new BeamsResolved(beams, targets, hits);
    }
}
