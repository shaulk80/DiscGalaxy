using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a cloaked enemy's shimmer looks, from game/data/art/cloak.json (decisions 0049 and 0059): its hull's outline, with
/// brighter waves that run round it. Strengths are opacities from 0 to 1, widths are pixels.
/// </summary>
/// <param name="Color">The shimmer and the flash of a cloak that comes on or goes off.</param>
/// <param name="Fill">How strong the color is within the outline.</param>
/// <param name="RimWidth">The outline.</param>
/// <param name="RimStrength">The outline between the waves.</param>
/// <param name="WaveStrength">What a wave adds to the outline at its height.</param>
/// <param name="Waves">How many waves run round the outline.</param>
/// <param name="WaveTurnsPerSecond">How often a wave runs round the outline.</param>
/// <param name="FlashStrength">What the outline has besides as the cloak comes on or goes off; it fades while a new cloak settles (<see cref="CloakParameters.Settle"/>).</param>
/// <param name="FlashSeconds">How long the flash of a cloak that went off lasts.</param>
public sealed record CloakLook(
    [property: JsonPropertyName("color"), JsonRequired] IReadOnlyList<double> Color,
    [property: JsonPropertyName("fill"), JsonRequired] double Fill,
    [property: JsonPropertyName("rimWidth"), JsonRequired] double RimWidth,
    [property: JsonPropertyName("rimStrength"), JsonRequired] double RimStrength,
    [property: JsonPropertyName("waveStrength"), JsonRequired] double WaveStrength,
    [property: JsonPropertyName("waves"), JsonRequired] int Waves,
    [property: JsonPropertyName("waveTurnsPerSecond"), JsonRequired] double WaveTurnsPerSecond,
    [property: JsonPropertyName("flashStrength"), JsonRequired] double FlashStrength,
    [property: JsonPropertyName("flashSeconds"), JsonRequired] double FlashSeconds)
{
    internal string? Error()
    {
        return DataChecks.Color("color", Color)
            ?? DataChecks.Fraction("fill", Fill)
            ?? DataChecks.Positive("rimWidth", RimWidth)
            ?? DataChecks.Fraction("rimStrength", RimStrength)
            ?? DataChecks.Fraction("waveStrength", WaveStrength)
            ?? DataChecks.AtLeast("waves", Waves, 1)
            ?? DataChecks.NonNegative("waveTurnsPerSecond", WaveTurnsPerSecond)
            ?? DataChecks.Fraction("flashStrength", FlashStrength)
            ?? DataChecks.Positive("flashSeconds", FlashSeconds);
    }
}
