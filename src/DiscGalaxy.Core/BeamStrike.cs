namespace DiscGalaxy.Core;

/// <summary>
/// Beams hit at once. A ray stops at the first thing on it (<see cref="ShotImpacts"/>), a target that is not yet
/// broken (it loses the step's damage), an asteroid or the wall, and is drawn only up to there. A wide beam
/// (decision 0037) burns a strip: every target whose hull reaches into it loses the damage, unless an asteroid or the
/// wall covers it on its line along the strip; the strip itself ends at the first asteroid or the wall on its middle line.
/// A target's spinning branch (<see cref="BranchScreen"/>) stops both as an asteroid does.
/// </summary>
public static class BeamStrike
{
    /// <param name="branches">The targets' branches, thrown and held; null for none.</param>
    public static BeamsResolved Resolve(IReadOnlyList<BeamShot> shots, IReadOnlyList<ITarget> targets, ArenaLayout arena, IReadOnlyList<BranchScreen>? branches = null)
    {
        var struck = targets.ToArray();
        var beams = new List<BeamTrace>();
        var hits = new List<ShotHit>();
        foreach (var shot in shots)
        {
            beams.Add(shot.Width > 0 ? BurnStrip(shot, struck, arena, branches, hits) : BurnRay(shot, struck, arena, branches, hits));
        }

        return new BeamsResolved(beams, struck, hits);
    }

    private static BeamTrace BurnRay(BeamShot shot, ITarget[] struck, ArenaLayout arena, IReadOnlyList<BranchScreen>? branches, List<ShotHit> hits)
    {
        if (ShotImpacts.First(shot.Ray, struck, arena, branches) is not { } impact)
        {
            return new BeamTrace(shot.Ray, false, Pulse: shot.IsPulse);
        }

        var end = shot.Ray.PointAt(impact.Fraction);
        hits.Add(Strike(shot, struck, impact, end));
        return new BeamTrace(shot.Ray with { To = end }, true, Pulse: shot.IsPulse);
    }

    /// <summary>A wide beam: each target is hit on the line of the strip nearest its center, so it is hit once however wide it is.</summary>
    private static BeamTrace BurnStrip(BeamShot shot, ITarget[] struck, ArenaLayout arena, IReadOnlyList<BranchScreen>? branches, List<ShotHit> hits)
    {
        var burns = new List<Vec2>();
        for (var index = 0; index < struck.Length; index++)
        {
            var target = struck[index];
            var lane = Lane(shot, target.Position);
            if (target.IsBroken || ShotImpacts.First(lane, [target], arena, branches) is not { TargetIndex: not null } impact)
            {
                continue;
            }

            var point = lane.PointAt(impact.Fraction);
            hits.Add(Strike(shot, struck, impact with { TargetIndex = index }, point));
            burns.Add(point);
        }

        var cover = ShotImpacts.First(shot.Ray, [], arena, branches);
        var end = cover is { } stop ? shot.Ray.PointAt(stop.Fraction) : shot.Ray.To;
        if (cover is { } covered)
        {
            hits.Add(Strike(shot, struck, covered, end));
        }

        return new BeamTrace(shot.Ray with { To = end }, cover is not null, shot.Width, shot.IsPulse) { Burns = burns };
    }

    /// <summary>The line along the strip, as long as the beam, that passes nearest the point: through it when it lies in the strip, along the strip's edge when not.</summary>
    private static Segment Lane(BeamShot shot, Vec2 point)
    {
        var along = shot.Ray.To - shot.Ray.From;
        var across = new Vec2(-along.Y, along.X) * (1 / along.Length);
        var half = shot.Width / 2;
        var offset = across * Math.Clamp((point - shot.Ray.From).Dot(across), -half, half);
        return new Segment(shot.Ray.From + offset, shot.Ray.To + offset);
    }

    private static ShotHit Strike(BeamShot shot, ITarget[] struck, ShotImpact impact, Vec2 position)
    {
        return ShotImpacts.Strike(struck, impact, position, shot.Damage, WeaponKind.Beam) with { Pulse = shot.IsPulse };
    }
}
