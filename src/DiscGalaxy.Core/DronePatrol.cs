using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a practice drone drifts: back and forth along a straight lane from its start to the far end and back, at a
/// steady speed, so the player has to lead it. The "patrol" object of a drone in an arena file (game/data/arenas).
/// </summary>
/// <param name="X">Far end of the lane, pixels from the drone's start, positive to the right (east).</param>
/// <param name="Y">Far end of the lane, pixels from the drone's start, positive down (south).</param>
/// <param name="Speed">Pixels per second along the lane.</param>
public sealed record DronePatrol(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("speed"), JsonRequired] double Speed)
{
    [JsonIgnore]
    public Vec2 Reach => new(X, Y);

    /// <summary>Where the drone is relative to its start after the given time: it turns at each end of the lane.</summary>
    public Vec2 OffsetAt(double seconds)
    {
        var length = Reach.Length;
        var travelled = (seconds * Speed) % (2 * length);
        var along = travelled <= length ? travelled : (2 * length) - travelled;
        return Reach * (along / length);
    }

    /// <summary>Its velocity at that time: <see cref="Speed"/> toward the far end, or back toward the start.</summary>
    public Vec2 VelocityAt(double seconds)
    {
        var length = Reach.Length;
        var outward = (seconds * Speed) % (2 * length) < length;
        return Reach * ((outward ? Speed : -Speed) / length);
    }

    /// <param name="name">How error messages name this object, such as "drones[1].patrol".</param>
    internal string? Error(string name)
    {
        var error = DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y)
            ?? DataChecks.Positive($"{name}.speed", Speed);
        if (error is null && Reach.Length == 0)
        {
            return $"'{name}' must lead somewhere ('x' or 'y' not 0); leave 'patrol' out for a drone that holds still.";
        }

        return error;
    }
}
