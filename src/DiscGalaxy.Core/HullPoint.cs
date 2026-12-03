using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One corner of the ship's hull outline, an entry of the "hull" list of game/data/ship.json. Ship coordinates:
/// pixels from the ship's center, nose along +X, +Y to the ship's right.
/// </summary>
public sealed record HullPoint(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y)
{
    [JsonIgnore]
    public Vec2 Point => new(X, Y);

    /// <param name="name">How error messages name this entry, such as "hull[2]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y);
    }
}
