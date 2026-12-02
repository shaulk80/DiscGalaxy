namespace DiscGalaxy.Core;

/// <summary>Player intent for one step. Thrust is 0 to 1, Turn is -1 (counter-clockwise) to 1 (clockwise).</summary>
public readonly record struct ShipInput(double Thrust, double Turn);
