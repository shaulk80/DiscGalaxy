namespace DiscGalaxy.Core;

/// <summary>Where along its path a round meets something first (<see cref="RoundFlight"/>).</summary>
/// <param name="Fraction">0 at the start of the step's path, 1 at its end.</param>
/// <param name="DroneIndex">For a drone, its index; otherwise null.</param>
public readonly record struct RoundImpact(double Fraction, HitTarget Target, int? DroneIndex);
