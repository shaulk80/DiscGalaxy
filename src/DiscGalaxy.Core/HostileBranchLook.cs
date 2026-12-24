using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a thrown branch looks, from game/data/art/hostile-branch.json (decisions 0049 and 0058); its red is the hostile
/// shots' in colors.json, its size the thrower's (<see cref="ThrowerParameters.Radius"/>). Strengths are opacities from
/// 0 to 1, widths are pixels.
/// </summary>
/// <param name="TurnsPerSecond">How fast it spins.</param>
/// <param name="CoreWidth">The bright rod and its twigs, at the middle; they taper to the rim.</param>
/// <param name="GlowWidth">The glow along the rod.</param>
/// <param name="GlowStrength">The glow along the rod.</param>
/// <param name="TrailStrength">The first of the fading copies the rod leaves behind as it spins.</param>
/// <param name="Fill">How strong the red is within the circle it sweeps.</param>
/// <param name="RimWidth">The circle it sweeps, whose touch hurts.</param>
/// <param name="RimStrength">The circle it sweeps.</param>
/// <param name="HeldStrength">How strong all of it is while its thrower holds it as a guard; it grows to 1 through the wind-up.</param>
public sealed record HostileBranchLook(
    [property: JsonPropertyName("turnsPerSecond"), JsonRequired] double TurnsPerSecond,
    [property: JsonPropertyName("coreWidth"), JsonRequired] double CoreWidth,
    [property: JsonPropertyName("glowWidth"), JsonRequired] double GlowWidth,
    [property: JsonPropertyName("glowStrength"), JsonRequired] double GlowStrength,
    [property: JsonPropertyName("trailStrength"), JsonRequired] double TrailStrength,
    [property: JsonPropertyName("fill"), JsonRequired] double Fill,
    [property: JsonPropertyName("rimWidth"), JsonRequired] double RimWidth,
    [property: JsonPropertyName("rimStrength"), JsonRequired] double RimStrength,
    [property: JsonPropertyName("heldStrength"), JsonRequired] double HeldStrength)
{
    internal string? Error()
    {
        return DataChecks.NonNegative("turnsPerSecond", TurnsPerSecond)
            ?? DataChecks.Positive("coreWidth", CoreWidth)
            ?? DataChecks.Positive("glowWidth", GlowWidth)
            ?? DataChecks.Fraction("glowStrength", GlowStrength)
            ?? DataChecks.Fraction("trailStrength", TrailStrength)
            ?? DataChecks.Fraction("fill", Fill)
            ?? DataChecks.Positive("rimWidth", RimWidth)
            ?? DataChecks.Fraction("rimStrength", RimStrength)
            ?? DataChecks.Fraction("heldStrength", HeldStrength);
    }
}
