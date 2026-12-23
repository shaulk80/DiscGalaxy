using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a target's mine looks, from game/data/art/hostile-mine.json (decisions 0049 and 0056); its red is the hostile
/// shots' in colors.json. Strengths are opacities from 0 to 1, sizes and widths are pixels.
/// </summary>
/// <param name="Radius">From the mine's center to the rim of its body.</param>
/// <param name="SpikeLength">How far its spikes stand out past the rim.</param>
/// <param name="Body">The color of the dark body, as red, green and blue.</param>
/// <param name="GlowReach">How far the glow of a blink reaches, as a multiple of the body's radius.</param>
/// <param name="GlowStrength">The glow at the height of a blink.</param>
/// <param name="Fill">How strong the red is within the trigger ring of an armed mine.</param>
/// <param name="RingWidth">The trigger ring.</param>
/// <param name="RingStrengthArming">The trigger ring while the mine arms.</param>
/// <param name="RingStrengthArmed">The trigger ring of an armed mine between two blinks.</param>
/// <param name="RingStrengthBlink">The trigger ring at the height of a blink.</param>
public sealed record HostileMineLook(
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("spikeLength"), JsonRequired] double SpikeLength,
    [property: JsonPropertyName("body"), JsonRequired] IReadOnlyList<double> Body,
    [property: JsonPropertyName("glowReach"), JsonRequired] double GlowReach,
    [property: JsonPropertyName("glowStrength"), JsonRequired] double GlowStrength,
    [property: JsonPropertyName("fill"), JsonRequired] double Fill,
    [property: JsonPropertyName("ringWidth"), JsonRequired] double RingWidth,
    [property: JsonPropertyName("ringStrengthArming"), JsonRequired] double RingStrengthArming,
    [property: JsonPropertyName("ringStrengthArmed"), JsonRequired] double RingStrengthArmed,
    [property: JsonPropertyName("ringStrengthBlink"), JsonRequired] double RingStrengthBlink)
{
    internal string? Error()
    {
        return DataChecks.Positive("radius", Radius)
            ?? DataChecks.NonNegative("spikeLength", SpikeLength)
            ?? DataChecks.Color("body", Body)
            ?? DataChecks.Positive("glowReach", GlowReach)
            ?? DataChecks.Fraction("glowStrength", GlowStrength)
            ?? DataChecks.Fraction("fill", Fill)
            ?? DataChecks.Positive("ringWidth", RingWidth)
            ?? DataChecks.Fraction("ringStrengthArming", RingStrengthArming)
            ?? DataChecks.Fraction("ringStrengthArmed", RingStrengthArmed)
            ?? DataChecks.Fraction("ringStrengthBlink", RingStrengthBlink);
    }
}
