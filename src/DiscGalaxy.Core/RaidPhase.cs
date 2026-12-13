namespace DiscGalaxy.Core;

/// <summary>
/// Where a raider is in its raid cycle (<see cref="RaidCycle"/>), in the cycle's order. A fight starts with a hold, the
/// default value.
/// </summary>
public enum RaidPhase
{
    /// <summary>Comes to its hold distance from the player's ship and waits there, nose on the ship.</summary>
    Hold,

    /// <summary>Brakes and points its nose at the ship; the nose glows and a line shows where the rush goes.</summary>
    Signal,

    /// <summary>Flies at the ship at full thrust to strike it at point-blank range.</summary>
    Rush,

    /// <summary>Flies back out to its hold distance after a strike.</summary>
    Retreat,

    /// <summary>A short hold after a rush that did not strike, which ends in a new signal; it flies as in a hold.</summary>
    Regroup,
}
