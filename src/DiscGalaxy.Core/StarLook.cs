using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The look of an arena's star and its heat, from game/data/art/star.json (decisions 0049 and 0072).</summary>
/// <param name="Core">The color of its middle, red, green and blue; parts above 1 bloom.</param>
/// <param name="Edge">Its color at the surface.</param>
/// <param name="Heat">The color of the heat around it.</param>
/// <param name="HeatStrength">The heat's opacity at the surface, 0 to 1.</param>
/// <param name="RimStrength">Its opacity just inside the rim, where it starts to burn.</param>
/// <param name="RimLine">The opacity of the line on the rim.</param>
/// <param name="RimWidth">Pixels, the width of that line.</param>
public sealed record StarLook(
    [property: JsonPropertyName("core"), JsonRequired] IReadOnlyList<double> Core,
    [property: JsonPropertyName("edge"), JsonRequired] IReadOnlyList<double> Edge,
    [property: JsonPropertyName("heat"), JsonRequired] IReadOnlyList<double> Heat,
    [property: JsonPropertyName("heatStrength"), JsonRequired] double HeatStrength,
    [property: JsonPropertyName("rimStrength"), JsonRequired] double RimStrength,
    [property: JsonPropertyName("rimLine"), JsonRequired] double RimLine,
    [property: JsonPropertyName("rimWidth"), JsonRequired] double RimWidth)
{
    internal string? Error()
    {
        return DataChecks.Color("core", Core)
            ?? DataChecks.Color("edge", Edge)
            ?? DataChecks.Color("heat", Heat)
            ?? DataChecks.Fraction("heatStrength", HeatStrength)
            ?? DataChecks.Fraction("rimStrength", RimStrength)
            ?? DataChecks.Fraction("rimLine", RimLine)
            ?? DataChecks.Positive("rimWidth", RimWidth);
    }
}
