namespace DiscGalaxy.Core;

/// <summary>
/// Which targets the missiles of a launch lock: those nearest the mouse, if they are near enough. The missiles of a
/// swarm share them out, each its own as long as there are enough (decision 0036). A cloaked target cannot be locked, but
/// a missile that locked it before keeps following it, unless the target shakes it off (<see cref="ITarget.ShakesLocks"/>, decisions 0059 and 0060).
/// </summary>
public static class MissileLock
{
    /// <summary>
    /// The indexes of at most <paramref name="count"/> targets that are neither broken nor cloaked and whose centers are at most
    /// <paramref name="lockRadius"/> from the aim point, nearest first; empty when there is none (a missile then flies
    /// straight).
    /// </summary>
    public static IReadOnlyList<int> Targets(IReadOnlyList<ITarget> targets, Vec2 aim, double lockRadius, int count)
    {
        return [.. Enumerable.Range(0, targets.Count)
            .Where(index => !targets[index].IsBroken && !targets[index].IsCloaked && Distance(targets[index], aim) <= lockRadius)
            .OrderBy(index => Distance(targets[index], aim))
            .Take(count)];
    }

    /// <summary>
    /// The lock of each missile of one launch, in the order of <paramref name="headings"/> (a fan from the edge at the
    /// lower angle to the other): the targets near the aim point (<see cref="Targets"/>, as many as there are missiles)
    /// are put in the order of their bearing from the launcher and shared out in that order, so each missile homes on
    /// the target on its own side of the fan and none crosses another's path. With fewer targets than missiles, the
    /// missiles next to each other share one; with none, no missile has a lock.
    /// </summary>
    /// <param name="from">Where the missiles leave.</param>
    /// <param name="aim">Unit vector of the launcher's aim, the middle of the fan.</param>
    /// <param name="headings">The direction each missile leaves on.</param>
    /// <param name="aimPoint">The mouse point the targets are locked near.</param>
    public static IReadOnlyList<int?> Spread(IReadOnlyList<ITarget> targets, Vec2 from, Vec2 aim, IReadOnlyList<Vec2> headings, Vec2 aimPoint, double lockRadius)
    {
        var locked = Targets(targets, aimPoint, lockRadius, headings.Count)
            .OrderBy(index => Math.IEEERemainder((targets[index].Position - from).Angle - aim.Angle, Math.Tau))
            .ToList();
        if (locked.Count == 0)
        {
            return [.. headings.Select(heading => (int?)null)];
        }

        return [.. Enumerable.Range(0, headings.Count).Select(missile => (int?)locked[missile * locked.Count / headings.Count])];
    }

    private static double Distance(ITarget target, Vec2 aim)
    {
        return (target.Position - aim).Length;
    }
}
