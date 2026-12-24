using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a beam between two enemies looks, from game/data/art/crossbeam.json (decisions 0049 and 0057); its red is the hostile
/// shots' in colors.json.
/// </summary>
/// <param name="Warning">The thin line before the beam burns, and while an asteroid puts it out.</param>
/// <param name="Beam">The beam while it burns.</param>
/// <param name="Flicker">How much the width of the burning beam's glow changes from frame to frame, 0 to 1.</param>
/// <param name="EmitterRadius">Pixels of the bright disc at each end of the burning beam.</param>
public sealed record CrossbeamLook(
    [property: JsonPropertyName("warning"), JsonRequired] CrossbeamWarningLook Warning,
    [property: JsonPropertyName("beam"), JsonRequired] GlowLineLook Beam,
    [property: JsonPropertyName("flicker"), JsonRequired] double Flicker,
    [property: JsonPropertyName("emitterRadius"), JsonRequired] double EmitterRadius)
{
    internal string? Error()
    {
        return (Warning is null ? DataChecks.Missing("warning") : Warning.Error("warning"))
            ?? (Beam is null ? DataChecks.Missing("beam") : Beam.Error("beam"))
            ?? DataChecks.Fraction("flicker", Flicker)
            ?? DataChecks.Positive("emitterRadius", EmitterRadius);
    }
}
