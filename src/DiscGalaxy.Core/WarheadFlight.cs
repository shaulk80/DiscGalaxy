namespace DiscGalaxy.Core;

/// <summary>
/// The flight that blast missiles (<see cref="MissileFlight"/>) and shells (<see cref="ShellFlight"/>) share: the path
/// of a step is checked as a swept segment, and they explode where it first touches a target that is not yet broken, an
/// asteroid or the wall (<see cref="ShotImpacts"/>), or where they are when their time runs out.
/// A target's spinning branch (<see cref="BranchScreen"/>) destroys them without a blast.
/// </summary>
public static class WarheadFlight
{
    /// <param name="secondsLeft">Time until it explodes on its own.</param>
    /// <param name="branches">The targets' branches, for what the ship fired; null for none.</param>
    public static WarheadMove Advance(Vec2 position, Vec2 velocity, double secondsLeft, IReadOnlyList<ITarget> targets, ArenaLayout arena, double deltaSeconds, IReadOnlyList<BranchScreen>? branches = null)
    {
        var path = new Segment(position, position + (velocity * Math.Min(deltaSeconds, secondsLeft)));
        if (ShotImpacts.First(path, targets, arena, branches) is { } impact)
        {
            var stopped = impact.Branch is not null;
            return new WarheadMove(path.PointAt(impact.Fraction), !stopped, stopped);
        }

        return new WarheadMove(path.To, secondsLeft - deltaSeconds <= 0);
    }
}
