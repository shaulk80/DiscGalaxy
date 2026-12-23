namespace DiscGalaxy.Core;

/// <summary>
/// Lets the ship's weapons shoot the targets' missiles and mines (decisions 0047 and 0056). For the weapons' part of a
/// fight step they stand in one list behind the fight's targets (<see cref="Behind"/>), so whatever a round, a beam or a
/// homing missile meets first stops it, and a blast or a mine reaches all alike. After it <see cref="Split"/> takes
/// them apart again, and <see cref="Hit"/> names the hits on them.
/// </summary>
public static class MissileScreen
{
    /// <summary>The fight's targets, then the hostile missiles, then the hostile mines; the targets keep their indexes.</summary>
    public static IReadOnlyList<ITarget> Behind(IReadOnlyList<ITarget> targets, IReadOnlyList<HostileMissile> missiles, IReadOnlyList<HostileMine> mines)
    {
        return missiles.Count + mines.Count == 0 ? targets : [.. targets, .. missiles, .. mines];
    }

    /// <param name="struck">The list <see cref="Behind"/> made, after the ship's weapons.</param>
    /// <param name="targets">How many of them are the fight's targets.</param>
    public static MissilesScreened Split(IReadOnlyList<ITarget> struck, int targets)
    {
        var ordnance = struck.Skip(targets).ToList();
        var left = ordnance.Where(shot => !shot.IsBroken).ToList();
        return new MissilesScreened(
            [.. struck.Take(targets)],
            [.. left.OfType<HostileMissile>()],
            [.. left.OfType<HostileMine>()],
            [.. ordnance.Where(shot => shot.IsBroken).OfType<IHostileOrdnance>()]);
    }

    /// <summary>The hit as the fight reports it: one on a missile or a mine names no target, since the fight's targets do not hold it.</summary>
    /// <param name="struck">The list the hit's index is in.</param>
    /// <param name="targets">How many of the list are the fight's targets.</param>
    public static ShotHit Hit(ShotHit hit, IReadOnlyList<ITarget> struck, int targets)
    {
        if (hit.TargetIndex is not { } index || index < targets)
        {
            return hit;
        }

        return hit with { Target = struck[index] is HostileMine ? HitTarget.Mine : HitTarget.Missile, TargetIndex = null };
    }
}
