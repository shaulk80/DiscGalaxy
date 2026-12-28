namespace DiscGalaxy.Core;

/// <summary>
/// What a shot's path runs into, shared by rounds (<see cref="RoundFlight"/>), beams (<see cref="BeamStrike"/>) and
/// missiles (<see cref="MissileFlight"/>):
/// the first target (drone or enemy) that is not yet broken, where its hull or its shield meets the path
/// (<see cref="ITarget.Meets"/>), a target's spinning branch (<see cref="BranchScreen"/>), an asteroid or a piece of debris (cover) or the arena wall. A shield takes no damage. The player's shots
/// do not hit the player's ship; hostile rounds use it with no targets (<see cref="HostileFire"/>).
/// </summary>
public static class ShotImpacts
{
    /// <summary>The first thing the path meets, or null when it is clear.</summary>
    /// <param name="branches">The targets' branches, for the ship's shots; null for none.</param>
    public static ShotImpact? First(Segment path, IReadOnlyList<ITarget> targets, ArenaLayout arena, IReadOnlyList<BranchScreen>? branches = null)
    {
        var impacts = new List<ShotImpact>();
        for (var index = 0; index < targets.Count; index++)
        {
            if (!targets[index].IsBroken && targets[index].Meets(path) is { } contact)
            {
                impacts.Add(new ShotImpact(contact.Fraction, contact.Shielded ? HitTarget.Shield : HitTarget.Target, index));
            }
        }

        foreach (var branch in branches ?? [])
        {
            if (branch.MeetsAt(path) is { } fraction)
            {
                impacts.Add(new ShotImpact(fraction, HitTarget.Branch, null, branch));
            }
        }

        foreach (var obstacle in arena.Obstacles)
        {
            if (path.EntersAt(obstacle) is { } fraction)
            {
                impacts.Add(new ShotImpact(fraction, HitTarget.Asteroid, null));
            }
        }

        if (path.LeavesAt(new Circle(Vec2.Zero, arena.Radius)) is { } leaving)
        {
            impacts.Add(new ShotImpact(leaving, HitTarget.Wall, null));
        }

        return impacts.Count == 0 ? null : impacts.MinBy(impact => impact.Fraction);
    }

    /// <summary>Applies the damage to the target whose hull the impact met, if any, and tells what the hit looks like.</summary>
    /// <param name="targets">The targets, changed in place.</param>
    /// <param name="position">Where the shot met the surface.</param>
    /// <param name="weapon">The kind of weapon that fired the shot.</param>
    public static ShotHit Strike(ITarget[] targets, ShotImpact impact, Vec2 position, double damage, WeaponKind weapon)
    {
        var broke = false;
        if (impact.Target == HitTarget.Target && impact.TargetIndex is { } index)
        {
            targets[index] = targets[index].Damaged(damage);
            broke = targets[index].IsBroken;
        }

        return new ShotHit(position, impact.Target, impact.TargetIndex, broke, weapon, damage);
    }
}
