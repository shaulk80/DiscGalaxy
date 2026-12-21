using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>A mortar shell in the air: a glowing ball with a dark body, larger at the top of its arc.</summary>
/// <param name="Radius">Pixels from the shell's center to its rim on the ground.</param>
/// <param name="ArcGrowth">How much larger the shell looks at the top of its arc, as a share of its size.</param>
/// <param name="GlowReach">How far the glow reaches, as a multiple of the shell's radius.</param>
/// <param name="GlowStrength">The glow's opacity in the middle, from 0 to 1.</param>
/// <param name="Body">The color of the dark body, as red, green and blue.</param>
public sealed record MortarShellLook(
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("arcGrowth"), JsonRequired] double ArcGrowth,
    [property: JsonPropertyName("glowReach"), JsonRequired] double GlowReach,
    [property: JsonPropertyName("glowStrength"), JsonRequired] double GlowStrength,
    [property: JsonPropertyName("body"), JsonRequired] IReadOnlyList<double> Body)
{
    /// <param name="name">How error messages name this object, such as "shell".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.radius", Radius)
            ?? DataChecks.NonNegative($"{name}.arcGrowth", ArcGrowth)
            ?? DataChecks.Positive($"{name}.glowReach", GlowReach)
            ?? DataChecks.Fraction($"{name}.glowStrength", GlowStrength)
            ?? DataChecks.Color($"{name}.body", Body);
    }
}
