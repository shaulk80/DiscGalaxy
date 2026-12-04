namespace DiscGalaxy.Core;

/// <summary>
/// Moves rounds for one step. Each round's path in the step is checked as a swept segment, so a fast round cannot
/// pass through a thin target between two frames. The first thing on the path stops it: a drone that is not yet
/// broken (it loses the round's damage), an asteroid (cover) or the arena wall. Rounds do not hit the player's ship.
/// </summary>
public static class RoundFlight
{
    public static ShotsResolved Step(IReadOnlyList<Round> rounds, IReadOnlyList<Drone> drones, ArenaLayout arena, double deltaSeconds)
    {
        var targets = drones.ToArray();
        var flying = new List<Round>();
        var hits = new List<ShotHit>();
        foreach (var round in rounds)
        {
            var path = new Segment(round.Position, round.Position + (round.Velocity * Math.Min(deltaSeconds, round.SecondsLeft)));
            if (FirstImpact(path, targets, arena) is not { } impact)
            {
                var left = round.SecondsLeft - deltaSeconds;
                if (left > 0)
                {
                    flying.Add(round with { Position = path.To, SecondsLeft = left });
                }

                continue;
            }

            var broke = false;
            if (impact.DroneIndex is { } index)
            {
                targets[index] = targets[index].Damaged(round.Damage);
                broke = targets[index].IsBroken;
            }

            hits.Add(new ShotHit(path.PointAt(impact.Fraction), impact.Target, impact.DroneIndex, broke));
        }

        return new ShotsResolved(flying, targets, hits);
    }

    private static RoundImpact? FirstImpact(Segment path, IReadOnlyList<Drone> drones, ArenaLayout arena)
    {
        var impacts = new List<RoundImpact>();
        for (var index = 0; index < drones.Count; index++)
        {
            if (!drones[index].IsBroken && path.EntersAt(drones[index].Shape) is { } fraction)
            {
                impacts.Add(new RoundImpact(fraction, HitTarget.Drone, index));
            }
        }

        foreach (var asteroid in arena.Asteroids)
        {
            if (path.EntersAt(asteroid.Shape) is { } fraction)
            {
                impacts.Add(new RoundImpact(fraction, HitTarget.Asteroid, null));
            }
        }

        if (path.LeavesAt(new Circle(Vec2.Zero, arena.Radius)) is { } leaving)
        {
            impacts.Add(new RoundImpact(leaving, HitTarget.Wall, null));
        }

        return impacts.Count == 0 ? null : impacts.MinBy(impact => impact.Fraction);
    }
}
