using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The thin line that warns of a beam between two enemies. The width is pixels, strengths are opacities from 0 to 1.</summary>
/// <param name="Width">From edge to edge.</param>
/// <param name="StrengthAtStart">As the warning begins.</param>
/// <param name="StrengthAtBurn">Just before the beam burns, and while an asteroid puts it out.</param>
public sealed record CrossbeamWarningLook(
    [property: JsonPropertyName("width"), JsonRequired] double Width,
    [property: JsonPropertyName("strengthAtStart"), JsonRequired] double StrengthAtStart,
    [property: JsonPropertyName("strengthAtBurn"), JsonRequired] double StrengthAtBurn)
{
    /// <param name="name">How error messages name this object, such as "warning".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.width", Width)
            ?? DataChecks.Fraction($"{name}.strengthAtStart", StrengthAtStart)
            ?? DataChecks.Fraction($"{name}.strengthAtBurn", StrengthAtBurn);
    }
}
