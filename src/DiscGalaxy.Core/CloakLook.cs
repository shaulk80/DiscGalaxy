using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a cloaked enemy looks, from game/data/art/cloak.json (decisions 0049 and 0062): what lies behind its hull, blurred
/// and bent, without an outline; only as the cloak comes on or goes off its outline flashes. Strengths are from 0 to 1,
/// lengths are pixels of the arena.
/// </summary>
/// <param name="Color">The flash, and the tint of what lies behind the hull.</param>
/// <param name="Tint">How strong the color is over what lies behind; it is all that shows over empty black sky.</param>
/// <param name="Blur">How far what lies behind is blurred; 0 for not at all.</param>
/// <param name="Bend">How far what lies behind is shifted to and fro; 0 for not at all.</param>
/// <param name="BendLength">From one wave of the shifting to the next.</param>
/// <param name="BendSpeed">Waves that pass a point in a second.</param>
/// <param name="Edge">How far the effect fades out toward the hull's edge, so that no outline shows.</param>
/// <param name="FlashStrength">The outline's flash as the cloak comes on or goes off; it fades while a new cloak settles (<see cref="CloakParameters.Settle"/>).</param>
/// <param name="FlashWidth">The width of the outline in the flash.</param>
/// <param name="FlashSeconds">How long the flash of a cloak that went off lasts.</param>
public sealed record CloakLook(
    [property: JsonPropertyName("color"), JsonRequired] IReadOnlyList<double> Color,
    [property: JsonPropertyName("tint"), JsonRequired] double Tint,
    [property: JsonPropertyName("blur"), JsonRequired] double Blur,
    [property: JsonPropertyName("bend"), JsonRequired] double Bend,
    [property: JsonPropertyName("bendLength"), JsonRequired] double BendLength,
    [property: JsonPropertyName("bendSpeed"), JsonRequired] double BendSpeed,
    [property: JsonPropertyName("edge"), JsonRequired] double Edge,
    [property: JsonPropertyName("flashStrength"), JsonRequired] double FlashStrength,
    [property: JsonPropertyName("flashWidth"), JsonRequired] double FlashWidth,
    [property: JsonPropertyName("flashSeconds"), JsonRequired] double FlashSeconds)
{
    internal string? Error()
    {
        return DataChecks.Color("color", Color)
            ?? DataChecks.Fraction("tint", Tint)
            ?? DataChecks.NonNegative("blur", Blur)
            ?? DataChecks.NonNegative("bend", Bend)
            ?? DataChecks.Positive("bendLength", BendLength)
            ?? DataChecks.NonNegative("bendSpeed", BendSpeed)
            ?? DataChecks.NonNegative("edge", Edge)
            ?? DataChecks.Fraction("flashStrength", FlashStrength)
            ?? DataChecks.Positive("flashWidth", FlashWidth)
            ?? DataChecks.Positive("flashSeconds", FlashSeconds);
    }
}
