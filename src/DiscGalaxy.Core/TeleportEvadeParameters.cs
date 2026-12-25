using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How an enemy uses its teleport to get away from missiles (decision 0060): the "evade" object of a "teleport" part in
/// game/data/enemies. When it notices a missile locked on it (<see cref="MissileWatch"/>) while it recharges, it marks its
/// next spot at once. It cannot while it warns of an attack, so that is the moment for a missile.
/// </summary>
/// <param name="MissileReaction">Seconds after its launch a missile is noticed.</param>
/// <param name="MarkSeconds">Seconds the mark of such a jump shows; a missile that arrives sooner hits.</param>
/// <param name="Cooldown">Seconds after such a jump began before it can do so again.</param>
public sealed record TeleportEvadeParameters(
    [property: JsonPropertyName("missileReaction"), JsonRequired] double MissileReaction,
    [property: JsonPropertyName("markSeconds"), JsonRequired] double MarkSeconds,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown)
{
    /// <param name="name">How error messages name this object, such as "phases[0].teleport.evade".</param>
    internal string? Error(string name)
    {
        return DataChecks.NonNegative($"{name}.missileReaction", MissileReaction)
            ?? DataChecks.Positive($"{name}.markSeconds", MarkSeconds)
            ?? DataChecks.Positive($"{name}.cooldown", Cooldown);
    }
}
