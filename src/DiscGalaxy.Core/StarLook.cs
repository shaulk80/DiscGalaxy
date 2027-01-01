using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The look of an arena's star and its heat, from game/data/art/star.json (decisions 0049, 0072 and 0073).</summary>
/// <param name="Core">The color of its middle, red, green and blue; parts above 1 bloom.</param>
/// <param name="Edge">Its color at the surface.</param>
/// <param name="Grain">Pixels, the size of the boiling cells on its surface.</param>
/// <param name="Churn">How fast they boil; 0 stands still.</param>
/// <param name="Contrast">How much the cells stand out, 0 to 1.</param>
/// <param name="Corona">How strong the streamers over its surface are, 0 to 1.</param>
/// <param name="Heat">The color of the heat around it.</param>
/// <param name="HeatStrength">The heat's opacity at the surface, 0 to 1.</param>
/// <param name="RimStrength">Its opacity just inside the rim, where it starts to burn.</param>
/// <param name="RimLine">The opacity of the line on the rim.</param>
/// <param name="RimWidth">Pixels, the width of that line.</param>
/// <param name="Flame">The color of the flames that the heat licks off a hull, before they cool to the heat's color.</param>
public sealed record StarLook(
    [property: JsonPropertyName("core"), JsonRequired] IReadOnlyList<double> Core,
    [property: JsonPropertyName("edge"), JsonRequired] IReadOnlyList<double> Edge,
    [property: JsonPropertyName("grain"), JsonRequired] double Grain,
    [property: JsonPropertyName("churn"), JsonRequired] double Churn,
    [property: JsonPropertyName("contrast"), JsonRequired] double Contrast,
    [property: JsonPropertyName("corona"), JsonRequired] double Corona,
    [property: JsonPropertyName("heat"), JsonRequired] IReadOnlyList<double> Heat,
    [property: JsonPropertyName("heatStrength"), JsonRequired] double HeatStrength,
    [property: JsonPropertyName("rimStrength"), JsonRequired] double RimStrength,
    [property: JsonPropertyName("rimLine"), JsonRequired] double RimLine,
    [property: JsonPropertyName("rimWidth"), JsonRequired] double RimWidth,
    [property: JsonPropertyName("flame"), JsonRequired] IReadOnlyList<double> Flame)
{
    internal string? Error()
    {
        return DataChecks.Color("core", Core)
            ?? DataChecks.Color("edge", Edge)
            ?? DataChecks.Positive("grain", Grain)
            ?? DataChecks.NonNegative("churn", Churn)
            ?? DataChecks.Fraction("contrast", Contrast)
            ?? DataChecks.Fraction("corona", Corona)
            ?? DataChecks.Color("heat", Heat)
            ?? DataChecks.Fraction("heatStrength", HeatStrength)
            ?? DataChecks.Fraction("rimStrength", RimStrength)
            ?? DataChecks.Fraction("rimLine", RimLine)
            ?? DataChecks.Positive("rimWidth", RimWidth)
            ?? DataChecks.Color("flame", Flame);
    }
}
