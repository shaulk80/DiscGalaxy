using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A kind of debris, such as a torn hull plate, an entry of game/data/debris.json (decision 0068). The outline is what is
/// seen: its sprite is cut to it. The circles are what the rules use, so debris is an obstacle like an asteroid: a compact
/// piece has one, a long one a row of them.
/// </summary>
/// <param name="Id">Its own id, such as "debris-plate"; its sprite is named by it.</param>
/// <param name="Outline">Its corners at scale 1, pixels around its middle.</param>
/// <param name="Circles">What it is bumped by, at scale 1; at least one.</param>
public sealed record DebrisKind(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("outline"), JsonRequired] IReadOnlyList<HullPoint> Outline,
    [property: JsonPropertyName("circles"), JsonRequired] IReadOnlyList<DebrisCircle> Circles)
{
    /// <summary>The outline as a polygon.</summary>
    [JsonIgnore]
    public Polygon Shape { get; } = HullPoint.Outline(Outline ?? []);

    internal string? Error()
    {
        return DataChecks.Text("id", Id)
            ?? HullPoint.OutlineError("outline", Outline)
            ?? CirclesError();
    }

    private string? CirclesError()
    {
        // "circles": null passes JsonRequired, so it can be null here despite its type.
        if (Circles is null || Circles.Count == 0)
        {
            return "'circles' must be a list of at least one circle.";
        }

        return DataChecks.Entries("circles", Circles, (circle, name) => circle.Error(name));
    }
}
