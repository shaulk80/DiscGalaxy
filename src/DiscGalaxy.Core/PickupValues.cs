using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>How much one kind of pickup gives and how soon it comes back: the "energy" and "repair" objects of the "pickups" object of an arena file (game/data/arenas).</summary>
/// <param name="Amount">Energy or hull points it gives, at most what the bar or the hull has room for.</param>
/// <param name="Respawn">Seconds from being taken until it is back at its spot.</param>
public sealed record PickupValues(
    [property: JsonPropertyName("amount"), JsonRequired] double Amount,
    [property: JsonPropertyName("respawn"), JsonRequired] double Respawn)
{
    /// <param name="name">How error messages name this object, such as "pickups.energy".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.amount", Amount)
            ?? DataChecks.Positive($"{name}.respawn", Respawn);
    }
}
