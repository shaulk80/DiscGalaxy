namespace DiscGalaxy.Core;

/// <summary>The ship after a hit (<see cref="Ship.Struck"/>) and what the hit did, for the game to show.</summary>
public readonly record struct ShipStruck(Ship Ship, ShipHit Hit);
