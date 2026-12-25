namespace DiscGalaxy.Core;

/// <summary>
/// Where an enemy's cloak (<see cref="CloakParameters"/>) is: on (<see cref="Left"/> above 0), recovering
/// (<see cref="Recovery"/> above 0), or ready, the default, which is how a fight starts.
/// </summary>
/// <param name="Left">Seconds it can still stay on; 0 while it is off.</param>
/// <param name="Recovery">Seconds left before it can come on again.</param>
/// <param name="EvadeWait">Seconds left before it can come on early again to get the enemy away (<see cref="EvadeParameters"/>).</param>
/// <param name="HullLost">Hull points the enemy lost in plain sight since its last cloak.</param>
public readonly record struct CloakState(double Left = 0, double Recovery = 0, double EvadeWait = 0, double HullLost = 0)
{
    public bool On => Left > 0;

    /// <summary>One step: a cloak that is on runs down, one that is off recovers, and one that is ready comes on when it may.</summary>
    /// <param name="mayStart">The enemy may cloak now.</param>
    /// <param name="evades">The enemy has to get away now: the cloak comes on before it has recovered, if it has not done so for its cooldown.</param>
    public CloakState Step(CloakParameters cloak, bool mayStart, bool evades, double deltaSeconds)
    {
        var waited = this with { EvadeWait = Math.Max(0, EvadeWait - deltaSeconds) };
        if (On)
        {
            var left = Left - deltaSeconds;
            return left > 0 ? waited with { Left = left } : waited.Off(cloak);
        }

        if (Recovery <= 0 && mayStart)
        {
            return new CloakState(cloak.Seconds, 0, waited.EvadeWait);
        }

        if (evades && waited.EvadeWait <= 0 && cloak.Evade is { } evade)
        {
            return new CloakState(cloak.Seconds, 0, evade.Cooldown);
        }

        return waited with { Recovery = Math.Max(0, Recovery - deltaSeconds) };
    }

    /// <summary>The cloak off and recovering; the same when it is off already.</summary>
    public CloakState Off(CloakParameters cloak)
    {
        return On ? new CloakState(0, cloak.Recover, EvadeWait) : this;
    }

    /// <summary>The cloak after a hit that took hull points: off, unless it still settles (<see cref="CloakParameters.Settle"/>); in plain sight the hull points lost add up.</summary>
    public CloakState Hit(CloakParameters cloak, double hullLost)
    {
        if (!On)
        {
            return this with { HullLost = HullLost + hullLost };
        }

        return SecondsSinceChange(cloak) >= cloak.Settle ? Off(cloak) : this;
    }

    /// <summary>Seconds since it came on or went off, for the game to show the change; null for a cloak that is ready.</summary>
    public double? SecondsSinceChange(CloakParameters cloak)
    {
        if (On)
        {
            return cloak.Seconds - Left;
        }

        return Recovery > 0 ? cloak.Recover - Recovery : null;
    }
}
