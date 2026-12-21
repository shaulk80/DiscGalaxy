namespace DiscGalaxy.Core;

/// <summary>
/// Lets the ship's weapons shoot down the targets' missiles (decision 0047). For the weapons' part of a fight step the
/// missiles stand in one list behind the fight's targets (<see cref="Behind"/>), so whatever a round, a beam or a
/// homing missile meets first stops it, and a blast or a mine reaches both alike. After it <see cref="Split"/> takes
/// them apart again, and <see cref="Hit"/> names the hits on them.
/// </summary>
public static class MissileScreen
{
    /// <summary>The fight's targets, then the hostile missiles; the targets keep their indexes.</summary>
    public static IReadOnlyList<ITarget> Behind(IReadOnlyList<ITarget> targets, IReadOnlyList<HostileMissile> missiles)
    {
        return missiles.Count == 0 ? targets : [.. targets, .. missiles];
    }

    /// <param name="struck">The list <see cref="Behind"/> made, after the ship's weapons.</param>
    /// <param name="targets">How many of them are the fight's targets.</param>
    public static MissilesScreened Split(IReadOnlyList<ITarget> struck, int targets)
    {
        var missiles = struck.Skip(targets).OfType<HostileMissile>().ToList();
        return new MissilesScreened([.. struck.Take(targets)], [.. missiles.Where(missile => !missile.IsBroken)], [.. missiles.Where(missile => missile.IsBroken)]);
    }

    /// <summary>The hit as the fight reports it: one on a missile names no target, since the fight's targets do not hold it.</summary>
    /// <param name="targets">How many of the list are the fight's targets.</param>
    public static ShotHit Hit(ShotHit hit, int targets)
    {
        return hit.TargetIndex >= targets ? hit with { Target = HitTarget.Missile, TargetIndex = null } : hit;
    }
}
