namespace DiscGalaxy.Core;

/// <summary>The damage one source did to the player's ship in a fight (<see cref="DamageTaken"/>).</summary>
/// <param name="Shield">What the raised shield took of its hits.</param>
/// <param name="Hull">What came off the hull, never more than the hull had left.</param>
public sealed record DamageEntry(DamageSource Source, double Shield, double Hull)
{
    public double Total => Shield + Hull;
}
