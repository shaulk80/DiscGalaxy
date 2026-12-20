using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The ship's shared energy bar (brief: one bar feeds weapons, shields and afterburner). The "energy" object of
/// a hull in game/data/hulls.json.
/// </summary>
/// <param name="Capacity">Energy of a full bar; every fight starts full.</param>
/// <param name="RechargePerSecond">Energy gained per second, also while something draws from the bar, but not while the shield is up (decision 0045).</param>
/// <param name="CombinedFireFactor">
/// While more than one weapon slot is active, every shot costs its weapon's energy times this factor, at least 1
/// (brief: combined fire costs more than the sum of the weapons' own costs).
/// </param>
public sealed record EnergyParameters(
    [property: JsonPropertyName("capacity"), JsonRequired] double Capacity,
    [property: JsonPropertyName("rechargePerSecond"), JsonRequired] double RechargePerSecond,
    [property: JsonPropertyName("combinedFireFactor"), JsonRequired] double CombinedFireFactor)
{
    private const double MinCombinedFireFactor = 1;

    internal string? Error()
    {
        return DataChecks.Positive("energy.capacity", Capacity)
            ?? DataChecks.NonNegative("energy.rechargePerSecond", RechargePerSecond)
            ?? DataChecks.AtLeast("energy.combinedFireFactor", CombinedFireFactor, MinCombinedFireFactor);
    }
}
