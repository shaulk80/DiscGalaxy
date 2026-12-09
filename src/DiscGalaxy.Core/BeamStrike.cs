namespace DiscGalaxy.Core;

/// <summary>
/// Beams hit at once: each ray stops at the first thing on it (<see cref="ShotImpacts"/>), a target that is not yet
/// broken (it loses the step's damage), an asteroid or the wall, and is drawn only up to there.
/// </summary>
public static class BeamStrike
{
    public static BeamsResolved Resolve(IReadOnlyList<BeamShot> shots, IReadOnlyList<ITarget> targets, ArenaLayout arena)
    {
        var struck = targets.ToArray();
        var beams = new List<BeamTrace>();
        var hits = new List<ShotHit>();
        foreach (var shot in shots)
        {
            if (ShotImpacts.First(shot.Ray, struck, arena) is not { } impact)
            {
                beams.Add(new BeamTrace(shot.Ray, false));
                continue;
            }

            var end = shot.Ray.PointAt(impact.Fraction);
            beams.Add(new BeamTrace(shot.Ray with { To = end }, true));
            hits.Add(ShotImpacts.Strike(struck, impact, end, shot.Damage, WeaponKind.Beam));
        }

        return new BeamsResolved(beams, struck, hits);
    }
}
