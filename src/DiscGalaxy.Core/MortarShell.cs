namespace DiscGalaxy.Core;

/// <summary>
/// A hostile mortar's shell on its way to its marked spot (<see cref="MortarFire"/>). It flies over everything, so until
/// it bursts only the spot and the time left matter.
/// </summary>
/// <param name="From">Where it was lobbed.</param>
/// <param name="Spot">Where it bursts; fixed at the launch.</param>
/// <param name="Age">Seconds since the launch.</param>
/// <param name="Source">Whose mortar lobbed it, for the result screen.</param>
public readonly record struct MortarShell(Vec2 From, Vec2 Spot, double Age, MortarParameters Weapon, DamageSource Source)
{
    /// <summary>How much of its flight is over, 0 at the launch to 1 at the burst.</summary>
    public double Progress => Math.Clamp(Age / Weapon.FlightSeconds, 0, 1);
}
