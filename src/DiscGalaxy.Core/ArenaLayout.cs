using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One arena, a file of game/data/arenas (decisions 0004 and 0067; <see cref="ArenaCatalog"/>): a round field centered on the origin, where
/// the ship starts, with a wall at its edge, asteroids and debris as obstacles, practice drones as targets, pickups and the exit portal. Wall and
/// obstacles bounce the ship and do not damage it (<see cref="ArenaCollisions"/>); they also stop rounds
/// (<see cref="RoundFlight"/>).
/// </summary>
/// <param name="Id">Its own id, such as "asteroid-field"; its file is named by it.</param>
/// <param name="Name">How the session screen shows it.</param>
/// <param name="Radius">Pixels from the center to the wall.</param>
/// <param name="Bounce">
/// Share of the speed toward the wall or an asteroid that comes back as speed away from it: 0 stops the ship
/// dead against it, 1 bounces it off at full speed. Speed along the surface is kept.
/// </param>
/// <param name="Asteroids">The asteroids; may be empty.</param>
/// <param name="Drones">The practice drones; may be empty.</param>
/// <param name="DroneKnock">How the drones take a bump from the ship.</param>
/// <param name="Pickups">The energy and repair pickups (<see cref="PickupField"/>); left out or null, the arena has none.</param>
/// <param name="Debris">The pieces of debris (decision 0068), whose kinds are in game/data/debris.json; left out or null, the arena has none.</param>
/// <param name="Portal">The exit portal (<see cref="PortalGate"/>); left out or null, the arena has none and a fight is left only by giving up.</param>
public sealed record ArenaLayout(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("bounce"), JsonRequired] double Bounce,
    [property: JsonPropertyName("asteroids"), JsonRequired] IReadOnlyList<Asteroid> Asteroids,
    [property: JsonPropertyName("drones"), JsonRequired] IReadOnlyList<DronePlacement> Drones,
    [property: JsonPropertyName("droneKnock"), JsonRequired] DroneKnockParameters DroneKnock,
    [property: JsonPropertyName("pickups")] PickupRules? Pickups = null,
    [property: JsonPropertyName("portal")] PortalRules? Portal = null,
    [property: JsonPropertyName("debris")] IReadOnlyList<DebrisPlacement>? Debris = null)
{
    /// <summary>The pieces of <see cref="Debris"/>, put together with their kinds as the arena is read (<see cref="WithPieces"/>).</summary>
    [JsonIgnore]
    public IReadOnlyList<DebrisPiece> Pieces { get; init; } = [];

    /// <summary>
    /// Every circle that stops ships and shots: the asteroids, then the circles of the debris. The rules of the fight ask
    /// for these and do not know one from the other.
    /// </summary>
    [JsonIgnore]
    public IEnumerable<Circle> Obstacles
    {
        get
        {
            foreach (var asteroid in Asteroids)
            {
                yield return asteroid.Shape;
            }

            foreach (var piece in Pieces)
            {
                foreach (var circle in piece.Circles)
                {
                    yield return circle;
                }
            }
        }
    }

    /// <summary>What enemies fly around: one circle per asteroid and per piece of debris (<see cref="DebrisPiece.Around"/>).</summary>
    [JsonIgnore]
    public IEnumerable<Circle> Detours => Asteroids.Select(asteroid => asteroid.Shape).Concat(Pieces.Select(piece => piece.Around));

    /// <summary>The arena with its pieces of debris; one of an unknown kind is left out, which <see cref="Error"/> reports.</summary>
    internal ArenaLayout WithPieces(DebrisCatalog kinds)
    {
        return this with { Pieces = [.. (Debris ?? []).Select(placement => placement?.Piece(kinds)).OfType<DebrisPiece>()] };
    }

    /// <summary>The middle of something round, pushed straight out of the obstacles it would lie on; so what flies at one slides round it.</summary>
    /// <param name="radius">Pixels from the middle to its rim.</param>
    public Vec2 Outside(Vec2 point, double radius)
    {
        var free = point;
        foreach (var obstacle in Obstacles)
        {
            var offset = free - obstacle.Center;
            var room = obstacle.Radius + radius;
            if (offset.Length > 0 && offset.Length < room)
            {
                free = obstacle.Center + (offset * (room / offset.Length));
            }
        }

        return free;
    }

    /// <summary>True when an obstacle lies on the straight line between the points, so a round from one to the other would stop there.</summary>
    public bool Blocks(Vec2 from, Vec2 to)
    {
        var line = new Segment(from, to);
        return Obstacles.Any(obstacle => line.EntersAt(obstacle) is not null);
    }

    /// <summary>The checks of the whole file: an error message, or null when the values are usable.</summary>
    /// <param name="kinds">The kinds of debris the arena's pieces may be of.</param>
    internal string? Error(DebrisCatalog kinds)
    {
        return FieldError(kinds) ?? WithPieces(kinds).ContentError();
    }

    /// <summary>The checks of the field itself; what lies in it is checked against its obstacles after that (<see cref="ContentError"/>).</summary>
    private string? FieldError(DebrisCatalog kinds)
    {
        return DataChecks.Text("id", Id)
            ?? DataChecks.Text("name", Name)
            ?? DataChecks.Positive("radius", Radius)
            ?? DataChecks.Fraction("bounce", Bounce)
            ?? AsteroidsError()
            ?? DataChecks.Entries("debris", Debris ?? [], (placement, name) => placement.Error(name, kinds, Radius));
    }

    private string? ContentError()
    {
        return DronesError()
            ?? (DroneKnock is null ? DataChecks.Missing("droneKnock") : DroneKnock.Error())
            ?? Pickups?.Error(this)
            ?? Portal?.Error(this);
    }

    private string? AsteroidsError()
    {
        // "asteroids": null passes JsonRequired, so it can be null here despite its type.
        if (Asteroids is null)
        {
            return "'asteroids' must be a list.";
        }

        return DataChecks.Entries("asteroids", Asteroids, (asteroid, name) => asteroid.Error(name, Radius));
    }

    private string? DronesError()
    {
        // "drones": null passes JsonRequired, so it can be null here despite its type.
        if (Drones is null)
        {
            return "'drones' must be a list.";
        }

        return DataChecks.Entries("drones", Drones, (drone, name) => drone.Error(name, this));
    }
}
