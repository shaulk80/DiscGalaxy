using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The pickups of the arena: the "pickups" object of an arena file (game/data/arenas). Each lies at a fixed spot; touching one
/// takes it, and it comes back after its kind's respawn time (<see cref="PickupField"/>).
/// </summary>
/// <param name="Radius">Pixels; the ship's hull takes a pickup when it reaches this circle.</param>
/// <param name="Energy">What an energy pickup gives and how soon it is back.</param>
/// <param name="Repair">What a repair pickup gives and how soon it is back.</param>
/// <param name="Spots">Where the pickups lie; may be empty.</param>
public sealed record PickupRules(
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("energy"), JsonRequired] PickupValues Energy,
    [property: JsonPropertyName("repair"), JsonRequired] PickupValues Repair,
    [property: JsonPropertyName("spots"), JsonRequired] IReadOnlyList<PickupSpot> Spots)
{
    public PickupValues ValuesOf(PickupKind kind)
    {
        return kind == PickupKind.Repair ? Repair : Energy;
    }

    internal string? Error(ArenaLayout arena)
    {
        return DataChecks.Positive("pickups.radius", Radius)
            ?? (Energy is null ? DataChecks.Missing("pickups.energy") : Energy.Error("pickups.energy"))
            ?? (Repair is null ? DataChecks.Missing("pickups.repair") : Repair.Error("pickups.repair"))
            ?? SpotsError(arena);
    }

    private string? SpotsError(ArenaLayout arena)
    {
        // "spots": null passes JsonRequired, so it can be null here despite its type.
        if (Spots is null)
        {
            return "'pickups.spots' must be a list.";
        }

        return DataChecks.Entries("pickups.spots", Spots, (spot, name) => spot.Error(name, Radius, arena));
    }
}
