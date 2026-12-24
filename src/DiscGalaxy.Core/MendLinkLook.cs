using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>How a mender's link looks, from game/data/art/mend-link.json (decisions 0048 and 0049); its green is "repair" in colors.json.</summary>
/// <param name="Line">The line between the two hulls.</param>
/// <param name="Beads">The beads that run along it from the mender to its patient.</param>
/// <param name="Source">The mark on the mender's hull, which tells the pilot whom to hit.</param>
public sealed record MendLinkLook(
    [property: JsonPropertyName("line"), JsonRequired] GlowLineLook Line,
    [property: JsonPropertyName("beads"), JsonRequired] MendBeadsLook Beads,
    [property: JsonPropertyName("source"), JsonRequired] MendSourceLook Source)
{
    internal string? Error()
    {
        // "line": null passes JsonRequired, so each can be null here despite its type.
        return (Line is null ? DataChecks.Missing("line") : Line.Error("line"))
            ?? (Beads is null ? DataChecks.Missing("beads") : Beads.Error("beads"))
            ?? (Source is null ? DataChecks.Missing("source") : Source.Error("source"));
    }
}
