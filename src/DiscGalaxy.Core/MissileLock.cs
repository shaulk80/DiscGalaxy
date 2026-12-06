namespace DiscGalaxy.Core;

/// <summary>Which target a blast missile locks when it is launched: the one nearest the mouse, if it is near enough.</summary>
public static class MissileLock
{
    /// <summary>
    /// The index of the target that is not yet broken whose center is nearest the aim point and at most
    /// <paramref name="lockRadius"/> from it, or null when there is none (the missile then flies straight).
    /// </summary>
    public static int? Target(IReadOnlyList<ITarget> targets, Vec2 aim, double lockRadius)
    {
        int? nearest = null;
        var nearestDistance = lockRadius;
        for (var index = 0; index < targets.Count; index++)
        {
            var distance = (targets[index].Position - aim).Length;
            if (!targets[index].IsBroken && distance <= nearestDistance)
            {
                nearest = index;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
