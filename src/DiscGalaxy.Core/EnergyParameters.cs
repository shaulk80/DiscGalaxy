using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The ship's shared energy bar (brief: one bar feeds weapons, shields and afterburner). The "energy" object of
/// game/data/ship.json.
/// </summary>
/// <param name="Capacity">Energy of a full bar; every fight starts full.</param>
/// <param name="RechargePerSecond">Energy gained per second, always, also while something draws from the bar.</param>
public sealed record EnergyParameters(
    [property: JsonPropertyName("capacity"), JsonRequired] double Capacity,
    [property: JsonPropertyName("rechargePerSecond"), JsonRequired] double RechargePerSecond)
{
    internal string? Error()
    {
        return DataChecks.Positive("energy.capacity", Capacity)
            ?? DataChecks.NonNegative("energy.rechargePerSecond", RechargePerSecond);
    }
}
