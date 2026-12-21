using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>How a hostile mortar's shells look, from game/data/art/mortar.json (decisions 0046 and 0049); their red is the hostile shots' in colors.json.</summary>
/// <param name="Mark">The marked spot on the ground.</param>
/// <param name="Shell">The shell in the air.</param>
public sealed record MortarLook(
    [property: JsonPropertyName("mark"), JsonRequired] MortarMarkLook Mark,
    [property: JsonPropertyName("shell"), JsonRequired] MortarShellLook Shell)
{
    internal string? Error()
    {
        // "mark": null passes JsonRequired, so both can be null here despite their types.
        if (Mark is null)
        {
            return DataChecks.Missing("mark");
        }

        return Mark.Error("mark") ?? (Shell is null ? DataChecks.Missing("shell") : Shell.Error("shell"));
    }
}
