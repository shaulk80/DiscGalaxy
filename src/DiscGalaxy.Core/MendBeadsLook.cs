using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The beads that run along a mender's link to its patient: white discs in a glow of the link's color.</summary>
/// <param name="Gap">Pixels between two beads.</param>
/// <param name="Speed">Pixels a second they run.</param>
/// <param name="Radius">Pixels from a bead's center to its rim.</param>
/// <param name="GlowReach">How far the glow reaches, as a multiple of the bead's radius.</param>
/// <param name="GlowStrength">The glow's opacity in the middle, from 0 to 1.</param>
public sealed record MendBeadsLook(
    [property: JsonPropertyName("gap"), JsonRequired] double Gap,
    [property: JsonPropertyName("speed"), JsonRequired] double Speed,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("glowReach"), JsonRequired] double GlowReach,
    [property: JsonPropertyName("glowStrength"), JsonRequired] double GlowStrength)
{
    /// <summary>The closest two beads may be: a gap near 0 would draw thousands of them.</summary>
    private const double LeastGap = 5;

    /// <param name="name">How error messages name this object, such as "beads".</param>
    internal string? Error(string name)
    {
        return DataChecks.AtLeast($"{name}.gap", Gap, LeastGap)
            ?? DataChecks.NonNegative($"{name}.speed", Speed)
            ?? DataChecks.Positive($"{name}.radius", Radius)
            ?? DataChecks.Positive($"{name}.glowReach", GlowReach)
            ?? DataChecks.Fraction($"{name}.glowStrength", GlowStrength);
    }
}
