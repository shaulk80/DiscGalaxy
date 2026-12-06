namespace DiscGalaxy.Core;

/// <summary>Where a shot's path first meets a target (<see cref="ITarget.Meets"/>).</summary>
/// <param name="Fraction">0 at the start of the path, 1 at its end.</param>
/// <param name="Shielded">True when its shield stopped the shot before the hull; the shot then does no damage.</param>
public readonly record struct TargetContact(double Fraction, bool Shielded);
