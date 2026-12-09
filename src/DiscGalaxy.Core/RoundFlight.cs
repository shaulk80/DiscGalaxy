namespace DiscGalaxy.Core;

/// <summary>
/// Moves rounds for one step. Each round's path in the step is checked as a swept segment, so a fast round cannot
/// pass through a thin target between two frames. The first thing on the path stops it (<see cref="ShotImpacts"/>):
/// a target that is not yet broken (it loses the round's damage), an asteroid (cover) or the arena wall.
/// </summary>
public static class RoundFlight
{
    public static ShotsResolved Step(IReadOnlyList<Round> rounds, IReadOnlyList<ITarget> targets, ArenaLayout arena, double deltaSeconds)
    {
        var struck = targets.ToArray();
        var flying = new List<Round>();
        var hits = new List<ShotHit>();
        foreach (var round in rounds)
        {
            var path = new Segment(round.Position, round.Position + (round.Velocity * Math.Min(deltaSeconds, round.SecondsLeft)));
            if (ShotImpacts.First(path, struck, arena) is { } impact)
            {
                hits.Add(ShotImpacts.Strike(struck, impact, path.PointAt(impact.Fraction), round.Damage, WeaponKind.Cannon));
                continue;
            }

            var left = round.SecondsLeft - deltaSeconds;
            if (left > 0)
            {
                flying.Add(round with { Position = path.To, SecondsLeft = left });
            }
        }

        return new ShotsResolved(flying, struck, hits);
    }
}
