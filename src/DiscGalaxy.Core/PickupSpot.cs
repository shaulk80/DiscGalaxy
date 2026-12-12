using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Where one pickup lies and what it gives: an entry of the "spots" list of the "pickups" object of
/// game/data/arena.json. It must lie wholly inside the arena, clear of the asteroids, of the practice drones' lanes and
/// of the arena center, where the ship starts.
/// </summary>
/// <param name="Kind">"energy" or "repair".</param>
/// <param name="X">Center, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Center, pixels from the arena center, positive down (south).</param>
public sealed record PickupSpot(
    [property: JsonPropertyName("kind"), JsonRequired, JsonConverter(typeof(JsonStringEnumConverter<PickupKind>))] PickupKind Kind,
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y)
{
    [JsonIgnore]
    public Vec2 Center => new(X, Y);

    /// <param name="name">How error messages name this entry, such as "pickups.spots[1]".</param>
    /// <param name="radius">The pickups' radius (<see cref="PickupRules.Radius"/>).</param>
    internal string? Error(string name, double radius, ArenaLayout arena)
    {
        // The enum converter also accepts numbers, so a value outside the enum can arrive here.
        if (!Enum.IsDefined(Kind))
        {
            return $"'{name}.kind' must be \"energy\" or \"repair\".";
        }

        return DataChecks.Finite($"{name}.x", X)
            ?? DataChecks.Finite($"{name}.y", Y)
            ?? PlacementError(name, radius, arena);
    }

    private string? PlacementError(string name, double radius, ArenaLayout arena)
    {
        var distance = Center.Length;
        if (distance + radius > arena.Radius)
        {
            return $"'{name}' must lie wholly inside the arena ('radius').";
        }

        if (distance <= radius)
        {
            return $"'{name}' must not cover the arena center, where the ship starts.";
        }

        var blocking = arena.Asteroids.FirstOrDefault(asteroid => (asteroid.Shape.Center - Center).Length <= asteroid.Radius + radius);
        if (blocking is not null)
        {
            return $"'{name}' must keep clear of the asteroid at ({blocking.X}, {blocking.Y}).";
        }

        var drone = arena.Drones.FirstOrDefault(placement => (placement.Lane.NearestPoint(Center) - Center).Length <= placement.Radius + radius);
        return drone is null ? null : $"'{name}' must keep clear of the lane of the drone at ({drone.X}, {drone.Y}).";
    }
}
