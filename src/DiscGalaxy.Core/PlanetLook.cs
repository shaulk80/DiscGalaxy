using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The look of an arena's planet, from game/data/art/planet.json (decisions 0049 and 0070).</summary>
/// <param name="Tint">What the colors of its rock are multiplied by, red, green and blue.</param>
/// <param name="Haze">The color of the haze around it.</param>
/// <param name="HazeWidth">Pixels from its surface out to where the haze ends; it is far narrower than the pull.</param>
/// <param name="HazeStrength">The haze's opacity at the surface, 0 to 1.</param>
public sealed record PlanetLook(
    [property: JsonPropertyName("tint"), JsonRequired] IReadOnlyList<double> Tint,
    [property: JsonPropertyName("haze"), JsonRequired] IReadOnlyList<double> Haze,
    [property: JsonPropertyName("hazeWidth"), JsonRequired] double HazeWidth,
    [property: JsonPropertyName("hazeStrength"), JsonRequired] double HazeStrength)
{
    internal string? Error()
    {
        return DataChecks.Color("tint", Tint)
            ?? DataChecks.Color("haze", Haze)
            ?? DataChecks.Positive("hazeWidth", HazeWidth)
            ?? DataChecks.Fraction("hazeStrength", HazeStrength);
    }
}
