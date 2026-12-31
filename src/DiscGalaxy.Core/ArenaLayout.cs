using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One arena, a file of game/data/arenas (decisions 0004 and 0067; <see cref="ArenaCatalog"/>): a round field centered on the origin, where
/// the ship starts, with a wall at its edge, asteroids, debris and a planet as obstacles, practice drones as targets, pickups and the exit portal. Wall and
/// obstacles bounce the ship and, but for the planet, do not damage it (<see cref="ArenaCollisions"/>); they also stop rounds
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
/// <param name="Loose">Which of that debris moves when it is bumped, and how (decision 0069); left out or null, all of it is fixed.</param>
/// <param name="Portal">The exit portal (<see cref="PortalGate"/>); left out or null, the arena has none and a fight is left only by giving up.</param>
/// <param name="Planet">The planet (decision 0070), which pulls the ship and hurts it when it flies in fast; left out or null, the arena has none.</param>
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
    [property: JsonPropertyName("debris")] IReadOnlyList<DebrisPlacement>? Debris = null,
    [property: JsonPropertyName("loose")] LooseRules? Loose = null,
    [property: JsonPropertyName("planet")] Planet? Planet = null)
{
    /// <summary>The fixed pieces of <see cref="Debris"/>, put together with their kinds as the arena is read (<see cref="WithPieces"/>).</summary>
    [JsonIgnore]
    public IReadOnlyList<DebrisPiece> Pieces { get; init; } = [];

    /// <summary>The loose pieces of <see cref="Debris"/> as a fight starts with them (<see cref="Fight.Loose"/>).</summary>
    [JsonIgnore]
    public IReadOnlyList<LoosePiece> LoosePieces { get; init; } = [];

    /// <summary>The loose pieces where they are in the step the fight is in, which the fight puts in; before it, where they start.</summary>
    [JsonIgnore]
    public IReadOnlyList<LoosePiece> Adrift
    {
        get;
        init
        {
            field = value;
            HeavyCircles = [.. value.Where(piece => piece.IsHeavy).SelectMany(piece => Enumerable.Range(0, piece.CircleCount).Select(piece.CircleAt))];
        }
    } = [];

    /// <summary>The circles of the heavy ones among <see cref="Adrift"/>, kept because every enemy asks for them many times a step.</summary>
    private IReadOnlyList<Circle> HeavyCircles { get; init; } = [];

    /// <summary>
    /// Every circle that never gives way: the asteroids, the circles of the fixed debris, then the planet. Ships, drones and loose
    /// debris are put back outside them.
    /// </summary>
    [JsonIgnore]
    public IEnumerable<Circle> Fixed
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

            if (Planet is not null)
            {
                yield return Planet.Shape;
            }
        }
    }

    /// <summary>
    /// Every circle that is in the way: the fixed ones, then the heavy loose debris as it lies now. Enemies, their branches
    /// and mines and the start of a fight ask for these and do not know one from the other; light debris does not count.
    /// </summary>
    [JsonIgnore]
    public IEnumerable<Circle> Obstacles => Fixed.Concat(HeavyCircles);

    /// <summary>Every circle that stops a shot: the obstacles, then the light loose debris as it lies now.</summary>
    [JsonIgnore]
    public IEnumerable<Circle> Cover => Obstacles.Concat(Adrift.Where(piece => !piece.IsHeavy).Select(piece => piece.Shape));

    /// <summary>One circle per asteroid and per piece of debris that is fixed or heavy (<see cref="DebrisPiece.Around"/>): what is small enough to dodge.</summary>
    [JsonIgnore]
    public IEnumerable<Circle> Rocks => Asteroids.Select(asteroid => asteroid.Shape)
        .Concat(Pieces.Select(piece => piece.Around))
        .Concat(Adrift.Where(piece => piece.IsHeavy).Select(piece => piece.Shape));

    /// <summary>What enemies fly around: the <see cref="Rocks"/>, then the planet.</summary>
    [JsonIgnore]
    public IEnumerable<Circle> Detours => Planet is null ? Rocks : Rocks.Append(Planet.Shape);

    /// <summary>The arena with its pieces of debris; one of an unknown kind is left out, which <see cref="Error"/> reports.</summary>
    internal ArenaLayout WithPieces(DebrisCatalog kinds)
    {
        var pieces = (Debris ?? []).Select(placement => placement?.Piece(kinds)).OfType<DebrisPiece>().ToLookup(IsLoose);
        IReadOnlyList<LoosePiece> loose = Loose is { } rules ? [.. pieces[true].Select((piece, index) => LoosePiece.Start(piece, index, rules))] : [];
        return this with { Pieces = [.. pieces[false]], LoosePieces = loose, Adrift = loose };
    }

    private bool IsLoose(DebrisPiece piece)
    {
        return Loose is { } rules && rules.IsLoose(piece.Around.Radius);
    }

    /// <summary>What gravity does to a ship at the point: the planet's pull, or none.</summary>
    public Pull PullAt(Vec2 point)
    {
        return Planet?.PullAt(point) ?? default;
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
            ?? Planet?.Error(Radius)
            ?? Loose?.Error()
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
