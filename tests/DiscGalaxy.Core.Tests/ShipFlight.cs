namespace DiscGalaxy.Core.Tests;

/// <summary>How the ship flies in a scripted minute of a fight (<see cref="ShipFlights"/>).</summary>
public enum ShipFlight
{
    /// <summary>The ship stays where it starts.</summary>
    Still,

    /// <summary>Full thrust with a fifth of the turn: a circle about 860 px across.</summary>
    Circle,

    /// <summary>Full thrust straight away from the enemy, along the wall once near it.</summary>
    Flee,

    /// <summary>As <see cref="Flee"/>, with the afterburner held while the energy lasts.</summary>
    FleeWithAfterburner,
}
