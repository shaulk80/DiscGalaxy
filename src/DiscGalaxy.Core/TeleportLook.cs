using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a teleport looks, from game/data/art/teleport.json (decisions 0049 and 0060): the marked spot, a ring as wide as the
/// enemy with a second ring that closes in on it and meets it at the landing, and the flash where the enemy left and
/// where it lands. Strengths are opacities from 0 to 1, widths are pixels, reaches are multiples of the enemy's radius.
/// </summary>
/// <param name="Color">The mark, the flashes and the pointer to a mark out of view.</param>
/// <param name="Fill">How strong the color is within the spot.</param>
/// <param name="RingWidth">The spot's ring.</param>
/// <param name="RingStrengthAtStart">The spot's ring as the mark appears.</param>
/// <param name="RingStrengthAtLanding">The spot's ring as the enemy lands.</param>
/// <param name="ClosingReach">Where the closing ring starts, at least 1.</param>
/// <param name="ClosingWidth">The closing ring.</param>
/// <param name="ClosingStrength">The closing ring.</param>
/// <param name="FlashReach">How far a flash spreads.</param>
/// <param name="FlashStrength">A flash at its start.</param>
/// <param name="FlashSeconds">How long a flash lasts.</param>
public sealed record TeleportLook(
    [property: JsonPropertyName("color"), JsonRequired] IReadOnlyList<double> Color,
    [property: JsonPropertyName("fill"), JsonRequired] double Fill,
    [property: JsonPropertyName("ringWidth"), JsonRequired] double RingWidth,
    [property: JsonPropertyName("ringStrengthAtStart"), JsonRequired] double RingStrengthAtStart,
    [property: JsonPropertyName("ringStrengthAtLanding"), JsonRequired] double RingStrengthAtLanding,
    [property: JsonPropertyName("closingReach"), JsonRequired] double ClosingReach,
    [property: JsonPropertyName("closingWidth"), JsonRequired] double ClosingWidth,
    [property: JsonPropertyName("closingStrength"), JsonRequired] double ClosingStrength,
    [property: JsonPropertyName("flashReach"), JsonRequired] double FlashReach,
    [property: JsonPropertyName("flashStrength"), JsonRequired] double FlashStrength,
    [property: JsonPropertyName("flashSeconds"), JsonRequired] double FlashSeconds)
{
    internal string? Error()
    {
        return DataChecks.Color("color", Color)
            ?? DataChecks.Fraction("fill", Fill)
            ?? DataChecks.Positive("ringWidth", RingWidth)
            ?? DataChecks.Fraction("ringStrengthAtStart", RingStrengthAtStart)
            ?? DataChecks.Fraction("ringStrengthAtLanding", RingStrengthAtLanding)
            ?? DataChecks.AtLeast("closingReach", ClosingReach, 1)
            ?? DataChecks.Positive("closingWidth", ClosingWidth)
            ?? DataChecks.Fraction("closingStrength", ClosingStrength)
            ?? DataChecks.Positive("flashReach", FlashReach)
            ?? DataChecks.Fraction("flashStrength", FlashStrength)
            ?? DataChecks.Positive("flashSeconds", FlashSeconds);
    }
}
