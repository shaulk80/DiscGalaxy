namespace DiscGalaxy.Core;

/// <summary>
/// Moves rounds for one step. Each round's path in the step is checked as a swept segment, so a fast round cannot
/// pass through a thin target between two frames. The first thing on the path stops it (<see cref="ShotImpacts"/>):
/// a target that is not yet broken (it loses the round's damage), an asteroid (cover) or the arena wall. A round
/// Reflect sent back passes its own shooter's shield. A target's spinning branch sends a round back at the ship
/// (<see cref="BranchScreen.Mirrored"/>).
/// </summary>
public static class RoundFlight
{
    /// <param name="branches">The targets' branches, thrown and held; null for none.</param>
    public static ShotsResolved Step(IReadOnlyList<Round> rounds, IReadOnlyList<ITarget> targets, ArenaLayout arena, double deltaSeconds, IReadOnlyList<BranchScreen>? branches = null)
    {
        var struck = targets.ToArray();
        var flying = new List<Round>();
        var hits = new List<ShotHit>();
        var mirrored = new List<Round>();
        foreach (var round in rounds)
        {
            var path = new Segment(round.Position, round.Position + (round.Velocity * Math.Min(deltaSeconds, round.SecondsLeft)));
            if (ShotImpacts.First(path, struck, arena, branches) is { } impact)
            {
                var point = path.PointAt(impact.Fraction);
                hits.Add(ShotImpacts.Strike(struck, ThroughOwnShield(impact, round), point, round.Damage, WeaponKind.Cannon));
                if (impact.Branch is { } branch)
                {
                    mirrored.Add(branch.Mirrored(round, point));
                }

                continue;
            }

            var left = round.SecondsLeft - deltaSeconds;
            if (left > 0)
            {
                flying.Add(round with { Position = path.To, SecondsLeft = left });
            }
        }

        return new ShotsResolved(flying, struck, hits) { Mirrored = mirrored };
    }

    /// <summary>
    /// A reflected round (<see cref="Round.Shooter"/>) that meets its own shooter's shield passes it, as it left through
    /// it, and strikes the hull behind it (decision 0035); any other impact stays as it is.
    /// </summary>
    private static ShotImpact ThroughOwnShield(ShotImpact impact, Round round)
    {
        if (impact.Target != HitTarget.Shield || impact.TargetIndex is null || impact.TargetIndex != round.Shooter)
        {
            return impact;
        }

        return impact with { Target = HitTarget.Target };
    }
}
