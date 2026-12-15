using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The values of Overcharge, the balanced hull's signature system (decision 0033): while it runs, combined fire costs
/// no more than the weapons' own energy and the bar recharges faster; once it ends, the recharge stops for a while.
/// The "overcharge" object of a hull's "signature" in game/data/hulls.json.
/// </summary>
/// <param name="RechargeFactor">While it runs, the bar recharges this many times as fast as usual; at least 1.</param>
/// <param name="StallSeconds">Seconds after it ends during which the bar does not recharge at all; 0 for none.</param>
public sealed record OverchargeParameters(
    [property: JsonPropertyName("rechargeFactor"), JsonRequired] double RechargeFactor,
    [property: JsonPropertyName("stallSeconds"), JsonRequired] double StallSeconds)
{
    private const double MinRechargeFactor = 1;

    /// <param name="name">How error messages name this object, such as "signature.overcharge".</param>
    internal string? Error(string name)
    {
        return DataChecks.AtLeast($"{name}.rechargeFactor", RechargeFactor, MinRechargeFactor)
            ?? DataChecks.NonNegative($"{name}.stallSeconds", StallSeconds);
    }
}
