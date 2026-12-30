using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>One of the circles a kind of debris is bumped, shot and flown around by, an entry of the "circles" list of <see cref="DebrisKind"/>.</summary>
/// <param name="X">Center, in the coordinates of the kind's outline.</param>
/// <param name="Y">Center, in the coordinates of the kind's outline.</param>
/// <param name="Radius">Pixels.</param>
public sealed record DebrisCircle(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius)
{
    [JsonIgnore]
    public Circle Shape => new(new Vec2(X, Y), Radius);

    /// <summary>The circle of a piece that lies there, turned and scaled.</summary>
    /// <param name="heading">Radians, clockwise on the screen.</param>
    public Circle Placed(Vec2 position, double heading, double scale)
    {
        return new Circle(position + (Shape.Center.Rotated(heading) * scale), Radius * scale);
    }

    /// <param name="name">How error messages name this entry, such as "circles[1]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y)
            ?? DataChecks.Positive($"{name}.radius", Radius);
    }
}
