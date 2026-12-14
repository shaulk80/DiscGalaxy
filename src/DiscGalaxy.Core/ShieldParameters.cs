using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The shield, raised while the right button is held (brief: it protects only while raised, drains energy while
/// held and more when hit). The "shield" object of a hull in game/data/hulls.json.
/// </summary>
/// <param name="EnergyPerSecond">Energy drawn from the bar per second while the shield is up.</param>
/// <param name="EnergyPerDamage">
/// Energy a hit on the raised shield costs per point of damage it absorbs. When the bar cannot pay the whole hit,
/// the shield absorbs what the bar can pay and the rest reaches the hull; 0 makes absorbing free.
/// </param>
/// <param name="Radius">
/// Pixels from the ship's center to the shield's ring, beyond the hull's farthest corner. While the shield is up,
/// hostile rounds stop where they reach the ring.
/// </param>
public sealed record ShieldParameters(
    [property: JsonPropertyName("energyPerSecond"), JsonRequired] double EnergyPerSecond,
    [property: JsonPropertyName("energyPerDamage"), JsonRequired] double EnergyPerDamage,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius)
{
    /// <param name="hullReach">Pixels from the ship's center to the hull's farthest corner (<see cref="Polygon.Reach"/>).</param>
    internal string? Error(double hullReach)
    {
        return DataChecks.Positive("shield.energyPerSecond", EnergyPerSecond)
            ?? DataChecks.NonNegative("shield.energyPerDamage", EnergyPerDamage)
            ?? RadiusError(hullReach);
    }

    private string? RadiusError(double hullReach)
    {
        if (double.IsFinite(Radius) && Radius > hullReach)
        {
            return null;
        }

        return $"'shield.radius' must be beyond the hull's farthest corner ({hullReach:0.#} px).";
    }
}
