using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The look of the debris, from game/data/art/debris.json (decisions 0049 and 0068).</summary>
/// <param name="Shade">What the colors of its sprites are multiplied by, red, green and blue: below 1 it stays behind the ships and the drones.</param>
public sealed record DebrisLook(
    [property: JsonPropertyName("shade"), JsonRequired] IReadOnlyList<double> Shade)
{
    internal string? Error()
    {
        return DataChecks.Color("shade", Shade);
    }
}
