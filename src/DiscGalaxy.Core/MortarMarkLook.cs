using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The spot a mortar shell marks: a ring as wide as its blast, and a second ring that grows from the middle and
/// reaches the first at the burst. Strengths are opacities from 0 to 1, widths are pixels.
/// </summary>
/// <param name="Fill">How strong the red is within the blast, where the growing ring has not come yet.</param>
/// <param name="RingStrengthAtStart">The blast's ring as the shell is lobbed.</param>
/// <param name="RingStrengthAtBurst">The blast's ring as the shell bursts.</param>
/// <param name="RingWidthAtStart">The blast's ring as the shell is lobbed.</param>
/// <param name="RingWidthAtBurst">The blast's ring as the shell bursts.</param>
/// <param name="GrowingFill">How strong the red is within the growing ring, on top of <see cref="Fill"/>.</param>
/// <param name="GrowingRingStrength">The growing ring.</param>
/// <param name="GrowingRingWidth">The growing ring.</param>
public sealed record MortarMarkLook(
    [property: JsonPropertyName("fill"), JsonRequired] double Fill,
    [property: JsonPropertyName("ringStrengthAtStart"), JsonRequired] double RingStrengthAtStart,
    [property: JsonPropertyName("ringStrengthAtBurst"), JsonRequired] double RingStrengthAtBurst,
    [property: JsonPropertyName("ringWidthAtStart"), JsonRequired] double RingWidthAtStart,
    [property: JsonPropertyName("ringWidthAtBurst"), JsonRequired] double RingWidthAtBurst,
    [property: JsonPropertyName("growingFill"), JsonRequired] double GrowingFill,
    [property: JsonPropertyName("growingRingStrength"), JsonRequired] double GrowingRingStrength,
    [property: JsonPropertyName("growingRingWidth"), JsonRequired] double GrowingRingWidth)
{
    /// <param name="name">How error messages name this object, such as "mark".</param>
    internal string? Error(string name)
    {
        return DataChecks.Fraction($"{name}.fill", Fill)
            ?? DataChecks.Fraction($"{name}.ringStrengthAtStart", RingStrengthAtStart)
            ?? DataChecks.Fraction($"{name}.ringStrengthAtBurst", RingStrengthAtBurst)
            ?? DataChecks.Positive($"{name}.ringWidthAtStart", RingWidthAtStart)
            ?? DataChecks.Positive($"{name}.ringWidthAtBurst", RingWidthAtBurst)
            ?? DataChecks.Fraction($"{name}.growingFill", GrowingFill)
            ?? DataChecks.Fraction($"{name}.growingRingStrength", GrowingRingStrength)
            ?? DataChecks.Positive($"{name}.growingRingWidth", GrowingRingWidth);
    }
}
