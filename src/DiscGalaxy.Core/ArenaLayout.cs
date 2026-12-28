using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One arena, a file of game/data/arenas (decisions 0004 and 0067; <see cref="ArenaCatalog"/>): a round field centered on the origin, where
/// the ship starts, with a wall at its edge, asteroids as obstacles, practice drones as targets, pickups and the exit portal. Wall and
/// asteroids bounce the ship and do not damage it (<see cref="ArenaCollisions"/>); they also stop rounds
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
    [property: JsonPropertyName("portal")] PortalRules? Portal = null)
{
    /// <summary>The middle of something round, pushed straight out of the asteroids it would lie on; so what flies at one slides round it.</summary>
    /// <param name="radius">Pixels from the middle to its rim.</param>
    public Vec2 Outside(Vec2 point, double radius)
    {
        var free = point;
        foreach (var asteroid in Asteroids)
        {
            var offset = free - asteroid.Shape.Center;
            var room = asteroid.Radius + radius;
            if (offset.Length > 0 && offset.Length < room)
            {
                free = asteroid.Shape.Center + (offset * (room / offset.Length));
            }
        }

        return free;
    }

    /// <summary>True when an asteroid lies on the straight line between the points, so a round from one to the other would stop there.</summary>
    public bool Blocks(Vec2 from, Vec2 to)
    {
        var line = new Segment(from, to);
        return Asteroids.Any(asteroid => line.EntersAt(asteroid.Shape) is not null);
    }

    /// <summary>The checks of the whole file: an error message, or null when the values are usable.</summary>
    internal string? Error()
    {
        return DataChecks.Text("id", Id)
            ?? DataChecks.Text("name", Name)
            ?? DataChecks.Positive("radius", Radius)
            ?? DataChecks.Fraction("bounce", Bounce)
            ?? AsteroidsError()
            ?? DronesError()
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
