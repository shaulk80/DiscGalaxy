using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The mark on the hull of an enemy that mends: a white disc in a glow of the link's color, with a white ring around it.</summary>
/// <param name="Radius">Pixels from the disc's center to its rim.</param>
/// <param name="GlowRadius">Pixels the glow reaches.</param>
/// <param name="GlowStrength">The glow's opacity in the middle, from 0 to 1.</param>
/// <param name="RingRadius">Pixels from the center to the ring.</param>
/// <param name="RingWidth">Pixels of the ring's line.</param>
public sealed record MendSourceLook(
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("glowRadius"), JsonRequired] double GlowRadius,
    [property: JsonPropertyName("glowStrength"), JsonRequired] double GlowStrength,
    [property: JsonPropertyName("ringRadius"), JsonRequired] double RingRadius,
    [property: JsonPropertyName("ringWidth"), JsonRequired] double RingWidth)
{
    /// <param name="name">How error messages name this object, such as "source".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.radius", Radius)
            ?? DataChecks.Positive($"{name}.glowRadius", GlowRadius)
            ?? DataChecks.Fraction($"{name}.glowStrength", GlowStrength)
            ?? DataChecks.Positive($"{name}.ringRadius", RingRadius)
            ?? DataChecks.Positive($"{name}.ringWidth", RingWidth);
    }
}
