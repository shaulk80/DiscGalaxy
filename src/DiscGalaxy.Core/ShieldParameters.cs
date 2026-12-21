using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The shield, raised while the right button is held, for a limited time, then down for a cooldown (decision 0045). It
/// drains energy while held and more when hit, and the bar does not recharge while it is up. The "shield" object of a hull in game/data/hulls.json.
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
/// <param name="MaxSeconds">The longest the shield stays up at a time.</param>
/// <param name="Cooldown">Seconds from the moment it drops, however long it was up, until it can be raised again.</param>
public sealed record ShieldParameters(
    [property: JsonPropertyName("energyPerSecond"), JsonRequired] double EnergyPerSecond,
    [property: JsonPropertyName("energyPerDamage"), JsonRequired] double EnergyPerDamage,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown)
{
    /// <summary>The point of the ring toward a hit's source, where a hit on the raised shield shows; the source itself when it is at the ship's center.</summary>
    /// <param name="center">The ship's center.</param>
    public Vec2 RingPoint(Vec2 center, Vec2 source)
    {
        var toward = source - center;
        return toward.Length > 0 ? center + (toward * (Radius / toward.Length)) : source;
    }

    /// <param name="hullReach">Pixels from the ship's center to the hull's farthest corner (<see cref="Polygon.Reach"/>).</param>
    internal string? Error(double hullReach)
    {
        return DataChecks.Positive("shield.energyPerSecond", EnergyPerSecond)
            ?? DataChecks.NonNegative("shield.energyPerDamage", EnergyPerDamage)
            ?? RadiusError(hullReach)
            ?? DataChecks.Positive("shield.maxSeconds", MaxSeconds)
            ?? DataChecks.Positive("shield.cooldown", Cooldown);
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
