namespace DiscGalaxy.Core;

/// <summary>
/// Where an enemy's self-repair stands (<see cref="RepairParameters"/>). The default, for a fight's start: no hit
/// yet, so repairs could start at once, but a whole hull has nothing to restore.
/// </summary>
/// <param name="Calm">Seconds since the last hit.</param>
/// <param name="Wear">Hull points that repairs can never restore: the rest of each hit's damage after the share.</param>
public readonly record struct RepairState(double Calm, double Wear)
{
    /// <summary>After a hit that took that many hull points: the calm starts again and the wear grows.</summary>
    public RepairState Hit(double hullLost, RepairParameters repair)
    {
        return new RepairState(0, Wear + (hullLost * (1 - repair.Share)));
    }

    /// <summary>True when repairs run: long enough without a hit, with hull below what repairs can reach.</summary>
    public bool Repairing(double hull, double fullHull, RepairParameters repair)
    {
        return repair.PerSecond > 0 && Calm >= repair.Delay && Restorable(hull, fullHull) > 0;
    }

    /// <summary>Hull points that repairs can still bring back: the damage less the wear.</summary>
    public double Restorable(double hull, double fullHull)
    {
        return Math.Max(0, Cap(fullHull) - hull);
    }

    /// <summary>The hull after one step: repairs add their rate once the calm has lasted the delay, up to the full hull less the wear.</summary>
    public double Repaired(double hull, double fullHull, RepairParameters repair, double deltaSeconds)
    {
        if (!Repairing(hull, fullHull, repair))
        {
            return hull;
        }

        return Math.Min(hull + (repair.PerSecond * deltaSeconds), Cap(fullHull));
    }

    /// <summary>The highest hull repairs can reach.</summary>
    private double Cap(double fullHull)
    {
        return fullHull - Wear;
    }
}
