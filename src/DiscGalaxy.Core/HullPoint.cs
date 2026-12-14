using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A point in ship coordinates: one corner of a hull outline, an entry of the "hull" list of a hull in
/// game/data/hulls.json or of an enemy in game/data/enemies.json, a gun pod (<see cref="HullSlot.Pod"/>) or another
/// mount of the ship (<see cref="ShipMounts"/>). Ship coordinates: pixels from the ship's center, nose along +X, +Y to the ship's right.
/// </summary>
public sealed record HullPoint(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y)
{
    private const int MinCorners = 3;

    [JsonIgnore]
    public Vec2 Point => new(X, Y);

    /// <summary>The outline the corners make, in ship coordinates.</summary>
    public static Polygon Outline(IReadOnlyList<HullPoint> corners)
    {
        return new Polygon(corners.Select(corner => corner.Point).ToList());
    }

    /// <summary>An error when the list is not an outline of at least three corners that encloses an area, or null.</summary>
    /// <param name="name">How error messages name the list, such as "hull".</param>
    internal static string? OutlineError(string name, IReadOnlyList<HullPoint>? corners)
    {
        // "hull": null and null entries pass JsonRequired, so they can be null here despite the types.
        if (corners is null || corners.Count < MinCorners)
        {
            return $"'{name}' must be a list of at least {MinCorners} corners.";
        }

        var error = DataChecks.Entries(name, corners, (corner, entry) => corner.Error(entry));
        if (error is not null)
        {
            return error;
        }

        return Outline(corners).Area > 0 ? null : $"'{name}' must enclose an area (its corners must not lie on one line).";
    }

    /// <param name="name">How error messages name this entry, such as "hull[2]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y);
    }
}
