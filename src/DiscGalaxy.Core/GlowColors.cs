using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The two colors of a glowing shot, each as red, green and blue; values above 1 are brighter than white and bloom.</summary>
/// <param name="Glow">The colored halo around the shot.</param>
/// <param name="Core">The white-hot center, tinted toward the glow.</param>
public sealed record GlowColors(
    [property: JsonPropertyName("glow"), JsonRequired] IReadOnlyList<double> Glow,
    [property: JsonPropertyName("core"), JsonRequired] IReadOnlyList<double> Core)
{
    /// <param name="name">How error messages name this object, such as "playerShot".</param>
    internal string? Error(string name)
    {
        return DataChecks.Color($"{name}.glow", Glow) ?? DataChecks.Color($"{name}.core", Core);
    }
}
