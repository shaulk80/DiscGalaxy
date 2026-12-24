using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>A glowing line: a bright core in a wider glow (a mender's link, a beam between enemies). Widths are pixels, strengths are opacities from 0 to 1.</summary>
/// <param name="GlowWidth">The glow, from edge to edge.</param>
/// <param name="GlowStrength">The glow in its middle.</param>
/// <param name="CoreWidth">The core, from edge to edge.</param>
/// <param name="CoreStrength">The core.</param>
public sealed record GlowLineLook(
    [property: JsonPropertyName("glowWidth"), JsonRequired] double GlowWidth,
    [property: JsonPropertyName("glowStrength"), JsonRequired] double GlowStrength,
    [property: JsonPropertyName("coreWidth"), JsonRequired] double CoreWidth,
    [property: JsonPropertyName("coreStrength"), JsonRequired] double CoreStrength)
{
    /// <param name="name">How error messages name this object, such as "line".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.glowWidth", GlowWidth)
            ?? DataChecks.Fraction($"{name}.glowStrength", GlowStrength)
            ?? DataChecks.Positive($"{name}.coreWidth", CoreWidth)
            ?? DataChecks.Fraction($"{name}.coreStrength", CoreStrength);
    }
}
