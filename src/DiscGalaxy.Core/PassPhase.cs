namespace DiscGalaxy.Core;

/// <summary>
/// Where an enemy is in its pass cycle (<see cref="PassCycle"/>), in the cycle's order. A fight starts with a run-in,
/// the default value.
/// </summary>
public enum PassPhase
{
    /// <summary>Flies at the player's ship, nose on the lead point, and fires one burst.</summary>
    RunIn,

    /// <summary>Flies on past the ship, away from the side it came from.</summary>
    BreakAway,

    /// <summary>Gathers with its swarm behind the ship and waits for the others.</summary>
    Regroup,

    /// <summary>Flies out to its own bearing around the ship, where the next run-in starts.</summary>
    SwingOut,
}
